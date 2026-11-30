namespace IskandarGraphic.Services
{
    using IskandarGraphic.Models;
    using System.Text.Json;

    public sealed class GitHubCollector(GitHubApi api, ChronicleOptions options)
    {
        private DateTimeOffset _previousSearch = DateTimeOffset.MinValue;
        private readonly HashSet<string> _touchedOwnedRepos = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _seenCommitKeys = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _seenBotKeys = new(StringComparer.OrdinalIgnoreCase);
        private const int SearchIntervalMs = 2200; // search/commits tiene límites secundarios y por minuto

        public async Task<ChronicleStats> CollectAsync(CancellationToken ct = default)
        {
            var s = new ChronicleStats { Username = options.Username, Year = options.Year };
            Console.WriteLine($"Consultando @{s.Username}, año {s.Year}...");
            var user = await api.GetAsync($"users/{Uri.EscapeDataString(s.Username)}", ct);
            var createdYear = JsonUtil.Date(user, "created_at")?.Year ?? s.Year;
            var own = await GetRepositoriesAsync(true, ct);
            var collaborations = await GetRepositoriesAsync(false, ct);
            s.OwnedRepositories = own.Count;
            s.CollaborativeRepositories = collaborations.Count;
            s.Stars = own.Sum(r => JsonUtil.Int(r, "stargazers_count"));
            s.RecentOwnRepositories = own.Select(r => ConvertRepository(r, true)).OrderByDescending(r => r.LastPush).Take(10).ToList();
            s.RecentCollaborationRepositories = collaborations.Select(r => ConvertRepository(r, false)).OrderByDescending(r => r.LastPush).Take(8).ToList();

            // Los counts anuales evitan el límite de lectura de 1000 resultados globales.
            for (var year = createdYear; year < s.Year; year++)
            {
                var from = new DateOnly(year, 1, 1);
                var to = new DateOnly(year, 12, 31);
                s.PersonalCommitsByYear[year] = await CommitCountAsync(from, to, s, ct);
                s.PrsByYear[year] = await PrCountAsync(from, to, s, ct);
            }

            Console.WriteLine("Recopilando los 12 períodos del año actual (incluye los días)...");

            for (var month = 1; month <= 12; month++)
            {
                var start = new DateOnly(s.Year, month, 1);
                var end = start.AddMonths(1).AddDays(-1);
                if (start > DateOnly.FromDateTime(DateTime.UtcNow)) continue;
                var result = await FetchCommitPeriodAsync(start, end, s, ct);
                s.PersonalCommitsByMonth[month - 1] = result;
                s.PrsByMonth[month - 1] = await PrCountAsync(start, end, s, ct);
            }

            s.PersonalCommitsThisYear = s.PersonalCommitsByMonth.Sum();
            s.PullRequestsThisYear = s.PrsByMonth.Sum();
            s.PersonalCommitsByYear[s.Year] = s.PersonalCommitsThisYear;
            s.PrsByYear[s.Year] = s.PullRequestsThisYear;

            s.PersonalCommitsAllTime = s.PersonalCommitsByYear.Values.Sum();
            s.PullRequestsAllTime = await SearchCountAsync("issues", $"is:pr author:{s.Username}", s, ct);
            s.IssuesAllTime = await SearchCountAsync("issues", $"is:issue author:{s.Username}", s, ct);
            s.IssuesThisYear = await SearchCountAsync("issues", $"is:issue author:{s.Username} created:{s.Year}-01-01..{s.Year}-12-31", s, ct);

            Console.WriteLine("Recopilando lenguajes actuales de repositorios propios...");
            var allLanguages = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            var yearlyLanguages = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

            foreach (var repo in own)
            {
                var fullName = JsonUtil.String(repo, "full_name");

                try
                {
                    var json = await api.GetAsync($"repos/{fullName}/languages", ct);

                    foreach (var entry in json.EnumerateObject())
                    {
                        var bytes = entry.Value.GetInt64();
                        allLanguages[entry.Name] = allLanguages.GetValueOrDefault(entry.Name) + bytes;
                        if (_touchedOwnedRepos.Contains(fullName)) yearlyLanguages[entry.Name] = yearlyLanguages.GetValueOrDefault(entry.Name) + bytes;
                    }
                }
                catch (HttpRequestException ex)
                {
                    s.Warnings.Add($"Lenguajes no disponibles para {fullName}: {ex.Message}");
                }
            }

            s.LanguagesAllTime = ToLanguages(allLanguages);
            s.LanguagesThisYear = ToLanguages(yearlyLanguages);

            Console.WriteLine("Identificando commits de cuentas bot en las ramas principales visibles...");
            foreach (var repo in own.Concat(collaborations))
            {
                if (JsonUtil.Int(repo, "size") == 0) continue; // Repositorio vacío; no hay commits.
                var fullName = JsonUtil.String(repo, "full_name");
                await ScanBotsAsync(fullName, s, ct);
            }
            s.PersonalCommitsAllTime = s.PersonalCommitsByYear.Values.Sum();
            s.BotCommitsAllTime = s.BotCommitsByYear.Values.Sum();
            s.BotCommitsThisYear = s.BotCommitsByYear.GetValueOrDefault(s.Year);
            s.GeneratedAt = DateTimeOffset.UtcNow;
            return s;
        }

        private async Task<List<JsonElement>> GetRepositoriesAsync(bool own, CancellationToken ct)
        {
            var authenticated = await api.GetAsync("user", ct);
            bool isSelf = string.Equals(JsonUtil.String(authenticated, "login"), options.Username, StringComparison.OrdinalIgnoreCase);
            if (!isSelf && !own) return [];
            var path = isSelf ? own ? "user/repos?affiliation=owner&visibility=all" : "user/repos?affiliation=collaborator,organization_member&visibility=all" : $"users/{Uri.EscapeDataString(options.Username)}/repos";

            var rows = await api.GetPagedAsync(path, ct: ct);
            return rows
                .Where(r => !own || !JsonUtil.Bool(r, "fork"))
                .Where(r => options.IncludePrivate || !JsonUtil.Bool(r, "private"))
                .Where(r => own
                    ? string.Equals(JsonUtil.String(JsonUtil.Property(r, "owner"), "login"), options.Username, StringComparison.OrdinalIgnoreCase)
                    : !string.Equals(JsonUtil.String(JsonUtil.Property(r, "owner"), "login"), options.Username, StringComparison.OrdinalIgnoreCase))
                .GroupBy(r => JsonUtil.String(r, "full_name"), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList()
            ;
        }

        private static RepositoryMetric ConvertRepository(JsonElement row, bool own) => new(
            JsonUtil.String(row, "full_name"),
            JsonUtil.String(row, "description"),
            JsonUtil.String(row, "language"),
            JsonUtil.Int(row, "stargazers_count"),
            JsonUtil.Int(row, "forks_count"),
            JsonUtil.Date(row, "pushed_at"),
            JsonUtil.Bool(row, "private"), own,
            JsonUtil.String(row, "html_url")
        );

        private static List<LanguageMetric> ToLanguages(Dictionary<string, long> values)
        {
            var sum = values.Values.Sum();
            return values.Where(p => p.Value > 0).OrderByDescending(p => p.Value)
                .Select(p => new LanguageMetric(p.Key, p.Value, sum <= 0 ? 0 : 100.0 * p.Value / sum))
                .ToList()
            ;
        }

        private async Task ThrottleSearchAsync(CancellationToken ct)
        {
            var elapsed = DateTimeOffset.UtcNow - _previousSearch;
            if (elapsed.TotalMilliseconds < SearchIntervalMs) await Task.Delay(TimeSpan.FromMilliseconds(SearchIntervalMs - elapsed.TotalMilliseconds), ct);
            _previousSearch = DateTimeOffset.UtcNow;
        }

        private async Task<int> SearchCountAsync(string category, string query, ChronicleStats s, CancellationToken ct)
        {
            await ThrottleSearchAsync(ct);
            var result = await api.SearchCountAsync(category, query, ct);
            if (result.Incomplete) s.Warnings.Add($"GitHub indicó resultados incompletos para: {query}");
            return result.Count;
        }

        private Task<int> CommitCountAsync(DateOnly from, DateOnly to, ChronicleStats s, CancellationToken ct) => SearchCountAsync("commits", $"author:{s.Username} author-date:{from:yyyy-MM-dd}..{to:yyyy-MM-dd}", s, ct);

        private Task<int> PrCountAsync(DateOnly from, DateOnly to, ChronicleStats s, CancellationToken ct) => SearchCountAsync("issues", $"is:pr author:{s.Username} created:{from:yyyy-MM-dd}..{to:yyyy-MM-dd}", s, ct);

        private async Task<int> FetchCommitPeriodAsync(DateOnly from, DateOnly to, ChronicleStats s, CancellationToken ct)
        {
            var query = $"author:{s.Username} author-date:{from:yyyy-MM-dd}..{to:yyyy-MM-dd}";
            await ThrottleSearchAsync(ct);
            var pageOne = await api.GetAsync($"search/commits?q={Uri.EscapeDataString(query)}&per_page=100&page=1&sort=author-date&order=desc", ct);
            var total = JsonUtil.Int(pageOne, "total_count");
            if (JsonUtil.Bool(pageOne, "incomplete_results")) s.Warnings.Add($"Búsqueda incompleta: {query}");

            if (total > 1000 && from < to)
            {
                var mid = from.AddDays((to.DayNumber - from.DayNumber) / 2);
                var first = await FetchCommitPeriodAsync(from, mid, s, ct);
                var second = await FetchCommitPeriodAsync(mid.AddDays(1), to, s, ct);
                return first + second;
            }

            if (total > 1000) s.Warnings.Add($"Día con más de 1000 commits; el mapa diario de {from} está truncado (conteo {total}).");

            var excluded = ProcessCommitPage(pageOne, s);

            for (var page = 2; page <= Math.Min(10, (total + 99) / 100); page++)
            {
                await ThrottleSearchAsync(ct);
                var data = await api.GetAsync($"search/commits?q={Uri.EscapeDataString(query)}&per_page=100&page={page}&sort=author-date&order=desc", ct);
                excluded += ProcessCommitPage(data, s);
            }

            return Math.Max(0, total - excluded);
        }

        private int ProcessCommitPage(JsonElement page, ChronicleStats s)
        {
            var items = JsonUtil.Property(page, "items");
            if (items.ValueKind != JsonValueKind.Array) return 0;
            var excluded = 0;

            foreach (var item in items.EnumerateArray())
            {
                var repo = JsonUtil.String(JsonUtil.Property(item, "repository"), "full_name");
                var sha = JsonUtil.String(item, "sha");

                if (!_seenCommitKeys.Add(repo + ":" + sha)) continue;

                if (IsBotAuthor(item)) { excluded++; continue; }
                var author = JsonUtil.Property(JsonUtil.Property(item, "commit"), "author");
                var date = JsonUtil.Date(author, "date");

                if (date is { } dateValue && dateValue.UtcDateTime.Year == s.Year)
                {
                    var key = dateValue.UtcDateTime.ToString("yyyy-MM-dd");
                    s.PersonalCommitsByDay[key] = s.PersonalCommitsByDay.GetValueOrDefault(key) + 1;
                }
                if (repo.StartsWith(s.Username + "/", StringComparison.OrdinalIgnoreCase)) _touchedOwnedRepos.Add(repo);
            }
            return excluded;
        }

        private async Task ScanBotsAsync(string fullName, ChronicleStats s, CancellationToken ct)
        {
            var perRepoSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ended = false;
            var scannedOldestYear = int.MaxValue;

            for (var page = 1; options.MaxBotPagesPerRepository == 0 || page <= options.MaxBotPagesPerRepository; page++)
            {
                List<JsonElement> items;
                try
                {
                    var json = await api.GetAsync($"repos/{fullName}/commits?per_page=100&page={page}", ct);
                    items = json.EnumerateArray().Select(x => x.Clone()).ToList();
                }
                catch (HttpRequestException ex)
                {
                    s.Warnings.Add($"No se pudo completar historial bot de {fullName}: {ex.Message}");
                    s.BotHistoryPartial = true;
                    s.BotYearPartial = true;
                    return;
                }

                foreach (var item in items)
                {
                    var sha = JsonUtil.String(item, "sha");
                    if (!perRepoSeen.Add(sha)) continue;
                    var commit = JsonUtil.Property(item, "commit");
                    var authorDate = JsonUtil.Date(JsonUtil.Property(commit, "author"), "date");
                    if (authorDate == null) continue;
                    var date = authorDate.Value.UtcDateTime;
                    scannedOldestYear = Math.Min(scannedOldestYear, date.Year);
                    if (!IsBotAuthor(item)) continue;
                    if (!_seenBotKeys.Add(fullName + ":" + sha)) continue;
                    if (date.Year > s.Year) continue;
                    
                    if (date.Year < s.Year && string.Equals(JsonUtil.String(JsonUtil.Property(item, "author"), "login"), s.Username, StringComparison.OrdinalIgnoreCase) && s.PersonalCommitsByYear.TryGetValue(date.Year, out var personal))
                    {
                        s.PersonalCommitsByYear[date.Year] = Math.Max(0, personal - 1);
                    }

                    s.BotCommitsByYear[date.Year] = s.BotCommitsByYear.GetValueOrDefault(date.Year) + 1;
                    if (date.Year == s.Year)
                    {
                        s.BotCommitsByMonth[date.Month - 1]++;
                        var key = date.ToString("yyyy-MM-dd");
                        s.BotCommitsByDay[key] = s.BotCommitsByDay.GetValueOrDefault(key) + 1;
                    }
                }

                if (items.Count < 100) { ended = true; break; }
            }
            if (!ended)
            {
                s.BotHistoryPartial = true;
                if (scannedOldestYear >= s.Year) s.BotYearPartial = true;
            }
        }

        private static bool IsBotAuthor(JsonElement item)
        {
            var commit = JsonUtil.Property(item, "commit");

            static bool IsBotIdentity(JsonElement actor, JsonElement raw)
            {
                var login = JsonUtil.String(actor, "login");
                var type = JsonUtil.String(actor, "type");
                var name = JsonUtil.String(raw, "name");
                var email = JsonUtil.String(raw, "email");
                var emailLocal = email.Split('@')[0];

                static bool HasMarker(string value) =>
                    value.Contains("actions", StringComparison.OrdinalIgnoreCase) ||
                    value.Contains("bot", StringComparison.OrdinalIgnoreCase) ||
                    value.Contains("github", StringComparison.OrdinalIgnoreCase)
                ;

                return type.Equals("Bot", StringComparison.OrdinalIgnoreCase)
                    || HasMarker(login)
                    || HasMarker(name)
                    || HasMarker(emailLocal)
                ;
            }

            return IsBotIdentity(
                JsonUtil.Property(item, "author"),
                JsonUtil.Property(commit, "author")
            );
        }
    }
}