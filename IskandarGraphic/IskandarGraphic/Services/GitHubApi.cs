namespace IskandarGraphic.Services
{
    using System.Net.Http.Headers;
    using System.Text.Json;
    using System.Net;

    public sealed class GitHubApi : IDisposable
    {
        private readonly HttpClient _http;
        public GitHubApi(string token)
        {
            _http = new HttpClient { BaseAddress = new Uri("https://api.github.com/"), Timeout = TimeSpan.FromSeconds(60) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("HeroChronicle/1.0");
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<JsonElement> GetAsync(string path, CancellationToken ct = default)
        {
            for (var attempt = 0; ; attempt++)
            {
                using var response = await _http.GetAsync(path, ct);
                
                if (response.IsSuccessStatusCode)
                {
                    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                    return document.RootElement.Clone();
                }
                
                var body = await response.Content.ReadAsStringAsync(ct);
                var retryable = response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable;

                if (!retryable || attempt >= 4) throw new HttpRequestException($"GitHub API {(int)response.StatusCode} en {path}: {body[..Math.Min(240, body.Length)]}");

                var retry = response.Headers.RetryAfter?.Delta ?? TimeSpan.Zero;

                if (retry == TimeSpan.Zero && response.Headers.TryGetValues("X-RateLimit-Reset", out var resetHeaders) && long.TryParse(resetHeaders.FirstOrDefault(), out var resetUnix) && response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining) && remaining.FirstOrDefault() == "0")
                {
                    retry = DateTimeOffset.FromUnixTimeSeconds(resetUnix) - DateTimeOffset.UtcNow;
                }

                if (retry <= TimeSpan.Zero) retry = TimeSpan.FromSeconds(8 * (attempt + 1));
                
                if (retry > TimeSpan.FromMinutes(3)) retry = TimeSpan.FromMinutes(3);
                
                Console.WriteLine($"GitHub limitó una consulta; reintentando tras {retry.TotalSeconds:0}s...");
                await Task.Delay(retry, ct);
            }
        }

        public async Task<List<JsonElement>> GetPagedAsync(string path, int maxPages = 0, CancellationToken ct = default)
        {
            var all = new List<JsonElement>();

            for (var page = 1; maxPages == 0 || page <= maxPages; page++)
            {
                var join = path.Contains('?') ? '&' : '?';
                var response = await GetAsync($"{path}{join}per_page=100&page={page}", ct);
                var values = response.EnumerateArray().Select(e => e.Clone()).ToList();
                all.AddRange(values);
                if (values.Count < 100) break;
            }

            return all;
        }

        public async Task<(int Count, bool Incomplete)> SearchCountAsync(string category, string q, CancellationToken ct = default)
        {
            var data = await GetAsync($"search/{category}?q={Uri.EscapeDataString(q)}&per_page=1", ct);
            return (JsonUtil.Int(data, "total_count"), JsonUtil.Bool(data, "incomplete_results"));
        }

        public void Dispose() => _http.Dispose();
    }

    public static class JsonUtil
    {
        public static JsonElement Property(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var property) ? property : default;
        public static string String(JsonElement e, string key) => Property(e, key).ValueKind == JsonValueKind.String ? Property(e, key).GetString() ?? "" : "";
        public static int Int(JsonElement e, string key) => Property(e, key).ValueKind == JsonValueKind.Number ? Property(e, key).GetInt32() : 0;
        public static bool Bool(JsonElement e, string key) => Property(e, key).ValueKind == JsonValueKind.True;
        public static DateTimeOffset? Date(JsonElement e, string key) => DateTimeOffset.TryParse(String(e, key), out var date) ? date : null;
    }
}