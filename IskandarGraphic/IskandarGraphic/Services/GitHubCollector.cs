namespace IskandarGraphic.Services
{
    using IskandarGraphic.Models;
    using System.Text.Json;

    public sealed class GitHubCollector(GitHubApi api, ChronicleOptions options)
    {
        private DateTimeOffset _previousSearch = DateTimeOffset.MinValue;
        private readonly HashSet<string> _touchedOwnedRepos = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _seenCommitKeys = new(StringComparer.OrdinalIgnoreCase);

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
            s.RecentOwnRepositories = own.Where(r => options.IncludePrivate || !JsonUtil.Bool(r, "private")).Select(r => ConvertRepository(r, true)).OrderByDescending(r => r.LastPush).Take(10).ToList();
            s.RecentCollaborationRepositories = collaborations.Where(r => options.IncludePrivate || !JsonUtil.Bool(r, "private")).Select(r => ConvertRepository(r, false)).OrderByDescending(r => r.LastPush).Take(8).ToList();

            // Los counts anuales evitan el límite de lectura de 1000 resultados globales.
            for (var year = createdYear; year < s.Year; year++)
            {
                var from = new DateOnly(year, 1, 1);
                var to = new DateOnly(year, 12, 31);
                s.PrsByYear[year] = await PrCountAsync(from, to, s, ct);
            }

            Console.WriteLine("Recopilando los 12 períodos del año actual (incluye los días)...");

            for (var month = 1; month <= 12; month++)
            {
                var start = new DateOnly(s.Year, month, 1);
                var end = start.AddMonths(1).AddDays(-1);
                if (start > DateOnly.FromDateTime(DateTime.UtcNow)) continue;
                s.PrsByMonth[month - 1] = await PrCountAsync(start, end, s, ct);
            }

            foreach (var repo in own.Concat(collaborations))
                await ScanRepositoryAsync(repo, s, ct);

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

        private Task<int> PrCountAsync(DateOnly from, DateOnly to, ChronicleStats s, CancellationToken ct) => SearchCountAsync("issues", $"is:pr author:{s.Username} created:{from:yyyy-MM-dd}..{to:yyyy-MM-dd}", s, ct);

        private async Task ScanRepositoryAsync(JsonElement repo, ChronicleStats s, CancellationToken ct)
        {
            var fullName = JsonUtil.String(repo, "full_name");
            var own = string.Equals(JsonUtil.String(JsonUtil.Property(repo, "owner"), "login"), s.Username, StringComparison.OrdinalIgnoreCase);
            var localSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var personal = 0;
            var bots = 0;
            try
            {
                var branches = await api.GetPagedAsync($"repos/{fullName}/branches", ct: ct);
                var heads = branches.Select(b => JsonUtil.String(JsonUtil.Property(b, "commit"), "sha"))
                    .Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);
                foreach (var head in heads)
                {
                    for (var page = 1; ; page++)
                    {
                        if (options.MaxBotPagesPerRepository > 0 && page > options.MaxBotPagesPerRepository)
                        {
                            MarkPartial(s, fullName);
                            break;
                        }
                        var data = await api.GetAsync($"repos/{fullName}/commits?sha={Uri.EscapeDataString(head)}&per_page=100&page={page}", ct);
                        var items = data.EnumerateArray().ToArray();
                        foreach (var item in items)
                        {
                            var sha = JsonUtil.String(item, "sha");
                            if (sha.Length == 0 || !localSeen.Add(sha)) continue;
                            var raw = JsonUtil.Property(JsonUtil.Property(item, "commit"), "author");
                            var date = JsonUtil.Date(raw, "date")?.UtcDateTime;
                            if (date is null || date.Value.Year > s.Year) continue;
                            var bot = IsBotAuthor(item);
                            var mine = !bot && IsPersonalAuthor(item, s.Username);
                            if (!bot && !mine) continue;
                            if (mine && own && date.Value.Year == s.Year) _touchedOwnedRepos.Add(fullName);
                            if (!_seenCommitKeys.Add(sha)) continue;
                            var d = date.Value;
                            var years = bot ? s.BotCommitsByYear : s.PersonalCommitsByYear;
                            years[d.Year] = years.GetValueOrDefault(d.Year) + 1;
                            if (bot) bots++; else personal++;
                            if (d.Year != s.Year) continue;
                            var months = bot ? s.BotCommitsByMonth : s.PersonalCommitsByMonth;
                            var days = bot ? s.BotCommitsByDay : s.PersonalCommitsByDay;
                            months[d.Month - 1]++;
                            var key = d.ToString("yyyy-MM-dd");
                            days[key] = days.GetValueOrDefault(key) + 1;
                        }
                        if (items.Length < 100) break;
                    }
                }
                Console.WriteLine($"Repositorio inspeccionado: {personal} personales, {bots} bots (SHA nuevos).");
            }
            catch (HttpRequestException)
            {
                MarkPartial(s, fullName);
            }
        }

        private static void MarkPartial(ChronicleStats s, string repo)
        {
            s.BotHistoryPartial = true;
            s.BotYearPartial = true;
            s.Warnings.Add("Historial personal y bot incompleto en un repositorio (límite o error de API).");
        }

        private static bool HasMarker(string value) =>
            new[] { "actions", "bot", "github" }.Any(x => value.Contains(x, StringComparison.OrdinalIgnoreCase));

        private static bool IsBotAuthor(JsonElement item)
        {
            var commit = JsonUtil.Property(item, "commit");
            var actor = JsonUtil.Property(item, "author");
            var raw = JsonUtil.Property(commit, "author");
            if (JsonUtil.String(actor, "type").Equals("Bot", StringComparison.OrdinalIgnoreCase)
                || HasMarker(JsonUtil.String(actor, "login"))
                || HasMarker(JsonUtil.String(raw, "name"))
                || HasMarker(JsonUtil.String(raw, "email").Split('@')[0])) return true;
            // GitHub/web-flow firma commits humanos: no clasificar por ese firmante.
            var committer = JsonUtil.Property(item, "committer");
            var rawCommitter = JsonUtil.Property(commit, "committer");
            var login = JsonUtil.String(committer, "login");
            var name = JsonUtil.String(rawCommitter, "name");
            var local = JsonUtil.String(rawCommitter, "email").Split('@')[0];
            return JsonUtil.String(committer, "type").Equals("Bot", StringComparison.OrdinalIgnoreCase)
                || new[] { login, name, local }.Any(x => x.Contains("actions", StringComparison.OrdinalIgnoreCase) || x.Contains("bot", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsPersonalAuthor(JsonElement item, string username)
        {
            var actor = JsonUtil.Property(item, "author");
            var raw = JsonUtil.Property(JsonUtil.Property(item, "commit"), "author");
            var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { username };
            foreach (var alias in (Environment.GetEnvironmentVariable("GITHUB_PERSONAL_ALIASES") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                aliases.Add(alias);
            var login = JsonUtil.String(actor, "login");
            if (login.Length > 0) return aliases.Contains(login);
            var local = JsonUtil.String(raw, "email").Split('@')[0];
            return aliases.Contains(JsonUtil.String(raw, "name")) || aliases.Contains(local) || aliases.Contains(local.Split('+').Last());
        }
    }
}