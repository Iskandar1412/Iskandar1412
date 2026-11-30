namespace IskandarGraphic.Sample
{
    using IskandarGraphic.Models;

    public static class DemoData
    {
        public static ChronicleStats Create(string username, int year)
        {
            // Datos FICTICIOS: solo para examinar diseño sin token.
            var s = new ChronicleStats
            {
                Username = username + " (DEMO)",
                Year = year,
                GeneratedAt = DateTimeOffset.UtcNow,
                OwnedRepositories = 31,
                CollaborativeRepositories = 12,
                Stars = 87,
                PullRequestsAllTime = 143,
                PullRequestsThisYear = 38,
                IssuesAllTime = 98,
                IssuesThisYear = 19,
                BotCommitsAllTime = 520,
                BotCommitsThisYear = 168
            };

            var counts = new[] { 94, 180, 260, 410, 680, 927 };
            
            for (int i = 0; i < counts.Length; i++)
            {
                var y = year - counts.Length + i + 1;
                s.PersonalCommitsByYear[y] = counts[i];
                s.BotCommitsByYear[y] = new[] { 13, 31, 50, 80, 178, 168 }[i];
                s.PrsByYear[y] = new[] { 4, 11, 16, 27, 47, 38 }[i];
            }
            
            s.PersonalCommitsAllTime = s.PersonalCommitsByYear.Values.Sum();
            s.PersonalCommitsThisYear = s.PersonalCommitsByYear.GetValueOrDefault(year);
            s.PersonalCommitsByMonth = [44, 77, 83, 62, 91, 118, 69, 84, 75, 96, 64, 64];
            s.BotCommitsByMonth = [6, 9, 11, 17, 16, 13, 8, 12, 21, 15, 22, 18];
            s.PrsByMonth = [1, 4, 3, 2, 3, 5, 2, 4, 5, 3, 4, 2];
            var languages = new (string Name, long Bytes)[]
            {
                ("C#", 890000), ("TypeScript", 715000), ("Python", 420000), ("JavaScript", 377000),
                ("HTML", 241000), ("CSS", 210000), ("Java", 185000), ("Go", 125000),
                ("PowerShell", 102000), ("Shell", 72000), ("C++", 41000), ("Dockerfile", 18000),
                ("Rust", 11000), ("Kotlin", 8500), ("Lua", 4400)
            };

            var total = languages.Sum(x => x.Bytes);
            s.LanguagesAllTime = languages.Select(x => new LanguageMetric(x.Name, x.Bytes, x.Bytes * 100.0 / total)).ToList();
            var recent = languages.Take(10).Select((x, i) => (x.Name, Bytes: x.Bytes / (i + 1))).ToArray();
            var annualTotal = recent.Sum(x => x.Bytes);
            s.LanguagesThisYear = recent.Select(x => new LanguageMetric(x.Name, x.Bytes, x.Bytes * 100.0 / annualTotal)).ToList();
            var random = new Random(1402);

            for (var day = new DateOnly(year, 1, 1); day <= new DateOnly(year, 12, 31); day = day.AddDays(1))
            {
                var count = random.Next(0, 11);
                if (random.NextDouble() < .37) count = 0;
                if (count > 0) s.PersonalCommitsByDay[day.ToString("yyyy-MM-dd")] = count;
            }

            for (int i = 0; i < 10; i++)
            {
                s.RecentOwnRepositories.Add(
                    new RepositoryMetric(
                        $"{username}/{new[] { "Kanan.Security", "Gundyr.Orchestrator", "GraphTree", "ApiGateway", "IdentityWeb", "QueueWorker", "Telemetry", "DataPipeline", "Portal", "Portfolio" }[i]}",
                        new[] { "Autenticación, cifrado y autorización", "Orquestación de compilaciones en paralelo", "Visualizador de ramas y merges", "Enrutamiento y seguridad de APIs", "Interfaz de identidad para aplicaciones", "Workers y colas de procesamiento", "Observabilidad y diagnósticos", "ETL, análisis y procesamiento", "Panel de control web", "Portafolio personal" }[i],
                        languages[i].Name, random.Next(0, 30), random.Next(0, 7), DateTimeOffset.UtcNow.AddDays(-i * 8), false, true, ""
                    )
                );
            }
            for (int i = 0; i < 6; i++)
            {
                s.RecentCollaborationRepositories.Add(
                    new RepositoryMetric(
                        $"guild-{i + 1}/shared-project-{i + 1}", "Repositorio de organización con trabajo colaborativo",
                        languages[(i + 2) % languages.Length].Name, random.Next(0, 33), random.Next(0, 8), DateTimeOffset.UtcNow.AddDays(-i * 17), false, false, ""
                    )
                );
            }
            return s;
        }
    }
}