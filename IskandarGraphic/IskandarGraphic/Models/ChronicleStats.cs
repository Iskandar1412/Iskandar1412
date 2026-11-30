namespace IskandarGraphic.Models
{
    public sealed record LanguageMetric(string Name, long Bytes, double Percent);
    public sealed record RepositoryMetric(string FullName, string Description, string Language, int Stars, int Forks, DateTimeOffset? LastPush, bool IsPrivate, bool IsOwn, string Url);

    public sealed class ChronicleStats
    {
        public string Username { get; set; } = "";
        public int Year { get; set; }
        public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
        public int OwnedRepositories { get; set; }
        public int CollaborativeRepositories { get; set; }
        public int Stars { get; set; }
        public int PersonalCommitsAllTime { get; set; }
        public int PersonalCommitsThisYear { get; set; }
        public int BotCommitsAllTime { get; set; }
        public int BotCommitsThisYear { get; set; }
        public bool BotHistoryPartial { get; set; }
        public bool BotYearPartial { get; set; }
        public int PullRequestsAllTime { get; set; }
        public int PullRequestsThisYear { get; set; }
        public int IssuesAllTime { get; set; }
        public int IssuesThisYear { get; set; }
        public SortedDictionary<int, int> PersonalCommitsByYear { get; set; } = [];
        public SortedDictionary<int, int> BotCommitsByYear { get; set; } = [];
        public SortedDictionary<int, int> PrsByYear { get; set; } = [];
        public int[] PersonalCommitsByMonth { get; set; } = new int[12];
        public int[] BotCommitsByMonth { get; set; } = new int[12];
        public int[] PrsByMonth { get; set; } = new int[12];
        public SortedDictionary<string, int> PersonalCommitsByDay { get; set; } = [];
        public SortedDictionary<string, int> BotCommitsByDay { get; set; } = [];
        public List<LanguageMetric> LanguagesAllTime { get; set; } = [];
        public List<LanguageMetric> LanguagesThisYear { get; set; } = [];
        public List<RepositoryMetric> RecentOwnRepositories { get; set; } = [];
        public List<RepositoryMetric> RecentCollaborationRepositories { get; set; } = [];
        public List<string> Warnings { get; set; } = [];

        public double GradeScore()
        {
            static double Saturation(double value, double scale) => 1 - Math.Exp(-Math.Max(0, value) / scale);
            var activeMonths = PersonalCommitsByMonth.Count(x => x > 0);
            return 28 * Saturation(PersonalCommitsThisYear, 120)
                 + 18 * Saturation(PullRequestsThisYear, 24)
                 + 14 * Saturation(PersonalCommitsAllTime, 800)
                 + 12 * Saturation(PullRequestsAllTime, 80)
                 + 12 * Saturation(Stars, 50)
                 + 8 * Saturation(OwnedRepositories, 20)
                 + 8 * Saturation(activeMonths, 8)
            ;
        }

        public string Grade()
        {
            var score = GradeScore();
            return score switch
            {
                >= 95 => "S+",
                >= 88 => "S",
                >= 72 => "A",
                >= 56 => "B",
                >= 40 => "C",
                >= 25 => "D",
                _ => "E"
            };
        }
    }

    public sealed class ChronicleOptions
    {
        public string Username { get; set; } = "Iskandar1412";
        public string OutputDirectory { get; set; } = "chronicle";
        public string? ReadmePath { get; set; }
        public bool Demo { get; set; }
        public string? FromJson { get; set; }
        public bool IncludePrivate { get; set; }
        public int MaxBotPagesPerRepository { get; set; } = 20;
        public int? OverrideYear { get; set; }
        public int Year => OverrideYear ?? GetLocalYear();

        private static int GetLocalYear()
        {
            try
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala");
                return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).Year;
            }
            catch (TimeZoneNotFoundException) { return DateTimeOffset.UtcNow.Year; }
        }

        public static ChronicleOptions Parse(string[] args)
        {
            var result = new ChronicleOptions();
            for (var i = 0; i < args.Length; i++)
            {
                string Value() => ++i < args.Length
                    ? args[i] : throw new ArgumentException($"Falta valor para {args[i - 1]}");
                switch (args[i])
                {
                    case "--user": result.Username = Value(); break;
                    case "--out": result.OutputDirectory = Value(); break;
                    case "--readme": result.ReadmePath = Value(); break;
                    case "--year": result.OverrideYear = int.Parse(Value()); break;
                    case "--from-json": result.FromJson = Value(); break;
                    case "--bot-pages": result.MaxBotPagesPerRepository = int.Parse(Value()); break;
                    case "--demo": result.Demo = true; break;
                    case "--include-private": result.IncludePrivate = true; break;
                    case "--help": case "-h": PrintHelp(); Environment.Exit(0); break;
                    default: throw new ArgumentException($"Opción desconocida: {args[i]}");
                }
            }

            if (string.IsNullOrWhiteSpace(result.Username) || !result.Username.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
            {
                throw new ArgumentException("El nombre de usuario contiene caracteres no válidos.");
            }

            if (result.MaxBotPagesPerRepository < 0)
            {
                throw new ArgumentException("--bot-pages debe ser >= 0; 0 significa sin límite.");
            }

            if (result.Year is < 2008 or > 2100)
            {
                throw new ArgumentException("Año fuera de rango.");
            }
            return result;
        }

        private static void PrintHelp()
        {
            Console.WriteLine("""
        HeroChronicle — Emerald Edition
        dotnet run -- [--user Iskandar1412] [--out chronicle] [--readme README.md]
                      [--demo] [--from-json stats.json] [--include-private] [--bot-pages 20] [--year 2026]
        Variables: GITHUB_TOKEN o PAT_GITHUB_PRIVATE
        --bot-pages 0 escanea el historial completo de la rama principal (puede ser costoso).
        --readme actualiza SOLO el bloque HERO-CHRONICLE en el README indicado.
        --demo crea gráficos de muestra sin consumir la API.
        """);
        }
    }
}