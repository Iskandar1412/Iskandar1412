namespace IskandarGraphic.Services
{
    using System.Text;
    using System.Net;

    public static class ReadmeWriter
    {
        private const string Start = "<!-- HERO-CHRONICLE-START -->";
        private const string End = "<!-- HERO-CHRONICLE-END -->";
        private const string OldStart = "<!-- LANGUAGES-START -->";
        private const string OldEnd = "<!-- LANGUAGES-END -->";

        public static void Update(string readmePath, string assetDirectory)
        {
            var absoluteReadme = Path.GetFullPath(readmePath);
            var basedir = Path.GetDirectoryName(absoluteReadme) ?? Directory.GetCurrentDirectory();
            var relative = Path.GetRelativePath(basedir, Path.GetFullPath(assetDirectory)).Replace('\\', '/');
            var prefix = string.Join("/", relative.Split('/').Select(Uri.EscapeDataString));
            string Asset(string name) => $"{prefix}/{name}";
            static string Img(string path, string alt, int width) => $"<img src=\"{WebUtility.HtmlEncode(path)}\" alt=\"{WebUtility.HtmlEncode(alt)}\" width=\"{width}\" />";

            var section = new StringBuilder();
            //section.AppendLine("## Hero's Chronicle · Emerald Edition");
            section.AppendLine();
            section.AppendLine("<!-- Gráficos SVG generados automáticamente con .NET; no editar a mano. -->");
            section.AppendLine("<div align=\"center\">");
            section.AppendLine(Img(Asset("stats_overview.svg"), "GitHub: estadísticas históricas", 940));
            section.AppendLine(Img(Asset("stats_year.svg"), "GitHub: estadísticas del año", 940));
            section.AppendLine(Img(Asset("languages_top.svg"), "Lenguajes principales", 940));
            section.AppendLine(Img(Asset("languages_year.svg"), "Lenguajes de repositorios activos este año", 940));
            section.AppendLine(Img(Asset("activity_timeline.svg"), "Evolución mensual de commits y PR", 940));
            section.AppendLine(Img(Asset("activity_heatmap.svg"), "Mapa de calor de commits diarios", 940));
            section.AppendLine(Img(Asset("commits_by_year.svg"), "Commits y PR por año", 940));
            section.AppendLine(Img(Asset("languages_all.svg"), "Todos los lenguajes", 940));
            section.AppendLine(Img(Asset("recent_repos.svg"), "Repositorios propios recientes", 940));
            section.AppendLine(Img(Asset("collaboration_repos.svg"), "Repositorios de equipos", 940));
            section.AppendLine("</div>");
            section.AppendLine("<!-- Gráficos SVG generados automáticamente con .NET; no editar a mano. -->");
            section.AppendLine();
            section.AppendLine("<sub></sub>");
            section.AppendLine();

            var newContent = section.ToString().TrimEnd();
            var current = File.Exists(absoluteReadme) ? File.ReadAllText(absoluteReadme, Encoding.UTF8) : "# Perfil\n";
            var useOld = !current.Contains(Start, StringComparison.Ordinal) && current.Contains(OldStart, StringComparison.Ordinal) && current.Contains(OldEnd, StringComparison.Ordinal);
            var start = useOld ? OldStart : Start;
            var end = useOld ? OldEnd : End;
            var i = current.IndexOf(start, StringComparison.Ordinal);
            var j = current.IndexOf(end, StringComparison.Ordinal);
            string updated;

            if (i >= 0 && j > i) updated = current[..(i + start.Length)] + "\n" + newContent + "\n" + current[j..];
            else updated = current.TrimEnd() + "\n\n" + Start + "\n" + newContent + "\n" + End + "\n";
            File.WriteAllText(absoluteReadme, updated, new UTF8Encoding(false));
        }
    }
}