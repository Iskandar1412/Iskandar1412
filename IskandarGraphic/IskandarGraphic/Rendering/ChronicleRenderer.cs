namespace IskandarGraphic.Rendering
{
    using IskandarGraphic.Models;
    using System.Globalization;

    public static class ChronicleRenderer
    {
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-GT");
        private static readonly string[] MonthNames = ["ENE", "FEB", "MAR", "ABR", "MAY", "JUN", "JUL", "AGO", "SEP", "OCT", "NOV", "DIC"];

        public static Dictionary<string, string> RenderAll(ChronicleStats s) => new()
        {
            ["stats_overview.svg"] = Overview(s),
            ["stats_year.svg"] = Annual(s),
            ["languages_top.svg"] = LanguagesTop(s),
            ["languages_all.svg"] = LanguagesAll(s),
            ["languages_year.svg"] = LanguagesYear(s),
            ["commits_by_year.svg"] = CommitsYears(s),
            ["activity_timeline.svg"] = Timeline(s),
            ["activity_heatmap.svg"] = Heatmap(s),
            ["recent_repos.svg"] = Repositories(s.RecentOwnRepositories, "Mis repositorios recientes", "ARCHIVO · PROYECTOS", s),
            ["collaboration_repos.svg"] = Repositories(s.RecentCollaborationRepositories, "Repositorios de equipos", "ARCHIVO · COLABORACIONES", s)
        };

        private static string Overview(ChronicleStats s)
        {
            var c = new SvgCanvas(1040, 361, $"Crónica de {s.Username}", "ESTADISTICAS", "Estadísticas personales históricas y nivel editorial");
            c.Text(31, 117, $"@{s.Username}  ·  actividad en GitHub  ·  actualizado {s.GeneratedAt:yyyy-MM-dd} UTC", "sub");
            //c.Text(1008, 119, "", "kicker", 9, "text-anchor=\"end\" style=\"letter-spacing:1.1px\"");
            c.Text(1008, 119, "RANGO DEL HÉROE", "kicker", 11, "text-anchor=\"middle\" style=\"letter-spacing:1.3px\"");

            var values = new (string Label, string Value, string Note)[]
            {
                ("COMMITS PROPIOS", SvgCanvas.Count(s.PersonalCommitsAllTime), "Autoría personal"),
                ("PULL REQUESTS", SvgCanvas.Count(s.PullRequestsAllTime), "PRs creados"),
                ("ESTRELLAS", SvgCanvas.Count(s.Stars), "En repositorios propios"),
                ("REPOSITORIOS", SvgCanvas.Count(s.OwnedRepositories), "Propios visibles")
            };

            for (var i = 0; i < values.Length; i++)
            {
                var x = 31 + i * 186;
                c.Panel(x, 153, 172, 151);
                c.Text(x + 15, 182, values[i].Label, "kicker", 10, $"style=\"letter-spacing:1px;animation-delay:{i * 130}ms\"");
                c.Text(x + 14, 232, values[i].Value, "metric fade", 31, $"style=\"animation-delay:{250 + i * 135}ms\"");
                c.Text(x + 15, 273, values[i].Note, "label", 11);
            }

            var gradeScore = s.GradeScore();
            c.Circle(888, 229, 86, "#102D28", "stroke=\"#31584B\" stroke-width=\"12\"");
            c.Add($"<circle cx=\"888\" cy=\"229\" r=\"86\" fill=\"none\" stroke=\"url(#em)\" stroke-width=\"12\" stroke-linecap=\"round\" transform=\"rotate(-90 888 229)\" class=\"ring\" style=\"--offset:{SvgCanvas.N(540.35 * (1 - gradeScore / 100))}\" stroke-dasharray=\"540.35\" stroke-dashoffset=\"{SvgCanvas.N(540.35 * (1 - gradeScore / 100))}\"/>");
            c.Text(888, 226, s.Grade(), "title fade", 56, "text-anchor=\"middle\"");
            c.Text(888, 249, $"{gradeScore:0.0} / 100", "label", 12, "text-anchor=\"middle\"");
            c.Text(888, 333, "", "kicker", 11, "text-anchor=\"middle\" style=\"letter-spacing:1.3px\"");
            c.Text(31, 337, "Escala editorial configurable · los bots no incrementan la calificación", "sub", 11);
            return c.End();
        }

        private static string Annual(ChronicleStats s)
        {
            var c = new SvgCanvas(1040, 318, $"El año {s.Year}", "CRÓNICA ANUAL · ESTADÍSTICAS", "Comparación de commits personales, automatizados y PRs del año");
            c.Text(31, 117, "Año calendario actual · cambio automático al iniciar un nuevo año", "sub");

            var items = new (string Label, string Value, string Detail, string Color)[]
            {
                ("AUTORÍA PERSONAL", SvgCanvas.Count(s.PersonalCommitsThisYear), "Commits identificados por autor", EmeraldTheme.Emerald),
                ("CUENTAS BOT", (s.BotYearPartial ? "≥ " : "") + SvgCanvas.Count(s.BotCommitsThisYear), "Ramas principales inspeccionadas", EmeraldTheme.Bot),
                ("PULL REQUESTS", SvgCanvas.Count(s.PullRequestsThisYear), "Creados por tu cuenta", EmeraldTheme.Pr),
                ("ISSUES", SvgCanvas.Count(s.IssuesThisYear), "Abiertos por tu cuenta", EmeraldTheme.Gold)
            };

            for (int i = 0; i < items.Length; i++)
            {
                var x = 31 + i * 254;
                c.Panel(x, 150, 241, 127);
                c.Rect(x + 13, 164, 4, 96, items[i].Color, 2);
                c.Text(x + 28, 181, items[i].Label, "kicker", 10, $"style=\"letter-spacing:1.2px\" fill=\"{items[i].Color}\"");
                c.Text(x + 27, 228, items[i].Value, "metric fade", 34, $"style=\"animation-delay:{i * 130}ms\"");
                c.Text(x + 28, 255, items[i].Detail, "label", 10);
            }

            c.Text(32, 302, "Bots: solo cuentas detectadas como bot; el historial puede ser parcial según el límite de escaneo.", "sub", 11);
            return c.End();
        }

        private static string LanguagesTop(ChronicleStats s) => LanguageRanking(s.LanguagesAllTime.Take(9).ToList(), $"Top 9 · Lenguajes dominantes", "ARSENAL · LENGUAJES", "Por bytes actuales en repositorios propios (no por cantidad de commits)", true);

        private static string LanguagesYear(ChronicleStats s) => LanguageRanking(s.LanguagesThisYear.Take(9).ToList(), $"Lenguajes activos · {s.Year}", "ARSENAL ANUAL · LENGUAJES", $"Snapshot actual de repositorios propios con commits tuyos en {s.Year}; no son bytes escritos durante el año", true);

        private static string LanguagesAll(ChronicleStats s) => LanguageRanking(s.LanguagesAllTime, "Catálogo de lenguajes", "ARSENAL · TODOS LOS LENGUAJES", "Cada lenguaje mantiene su color; porcentajes sobre bytes actuales de repositorios propios", false);

        private static string LanguageRanking(List<LanguageMetric> langs, string title, string kicker, string subtitle, bool compact)
        {
            var totalRows = (langs.Count + 1) / 2;
            var rowHeight = compact ? 60 : 57;
            var height = Math.Max(compact ? 470 : 225, 190 + totalRows * rowHeight);
            var c = new SvgCanvas(1040, height, title, kicker, subtitle);

            c.Text(31, 115, SvgCanvas.Shorten(subtitle, 130), "sub", 12);

            if (langs.Count == 0)
            {
                c.Text(31, 202, "Sin datos de lenguajes para el período seleccionado", "sub", 17);
                return c.End();
            }

            // Mosaico superior: proporción de los primeros N sobre el total real de la categoría.
            c.Rect(31, 140, 978, 16, "#294940", 8);
            var remaining = 978.0;
            var offset = 31.0;
            for (var i = 0; i < langs.Count; i++)
            {
                var width = Math.Max(0, 978 * langs[i].Percent / 100.0);
                width = Math.Min(width, remaining);
                if (width <= 0) continue;
                c.Rect(offset, 140, width, 16, EmeraldTheme.LanguageColor(langs[i].Name), 2, $"class=\"grow\" style=\"animation-delay:{90 + i * 75}ms\"");
                remaining -= width;
                offset += width;
            }

            var maximumBytes = Math.Max(1, langs.Max(l => l.Bytes));
            
            for (var i = 0; i < langs.Count; i++)
            {
                var column = i % 2;
                var row = i / 2;
                var x = 31 + column * 502;
                var y = 194 + row * rowHeight;
                c.Circle(x + 7, y + 4, 6, EmeraldTheme.LanguageColor(langs[i].Name));
                c.Text(x + 22, y + 9, SvgCanvas.Shorten(langs[i].Name, 32), "title", 14);
                c.Text(x + 471, y + 9, langs[i].Percent.ToString("0.00", CultureInfo.InvariantCulture) + "%", "label", 13, "text-anchor=\"end\"");
                c.Rect(x, y + 22, 471, 9, "#26453D", 5);
                var normalized = 471.0 * langs[i].Bytes / maximumBytes;
                c.Rect(x, y + 22, Math.Max(2, normalized), 9, EmeraldTheme.LanguageColor(langs[i].Name), 5, $"class=\"grow\" style=\"animation-delay:{150 + row * 80 + column * 40}ms\"");
            }
            
            return c.End();
        }

        private static string CommitsYears(ChronicleStats s)
        {
            var years = s.PersonalCommitsByYear
                .Keys
                .Union(s.PrsByYear.Keys)
                .Union(s.BotCommitsByYear.Keys)
                .Where(y => y <= s.Year)
                .OrderBy(y => y)
                .ToList()
            ;
            
            if (years.Count == 0) years.Add(s.Year);
            var width = Math.Max(1040, 155 + years.Count * 75);
            var c = new SvgCanvas(
                width,
                407,
                "Historia de contribuciones",
                "TRAVESÍA · EVOLUCIÓN HISTÓRICA",
                "Barras verdes: commits de autoría personal; azules: cuentas bot visibles; puntos naranjas: PRs creados, eje separado"
            );

            c.Text(31, 117, "Conteos por año calendario; PRs mostrados en escala propia para evitar comparaciones engañosas", "sub", 12);
            Legend(c, 32, 145, EmeraldTheme.Emerald, "Personal");
            Legend(c, 161, 145, EmeraldTheme.Bot, "Bot");
            Legend(c, 258, 145, EmeraldTheme.Pr, "PR (escala propia)");
            var left = 66.0;
            var right = width - 38.0;
            var bottom = 344.0;
            var top = 176.0;
            var chartHeight = bottom - top;
            var maxCommits = Math.Max(1, years.Max(y => Math.Max(s.PersonalCommitsByYear.GetValueOrDefault(y), s.BotCommitsByYear.GetValueOrDefault(y))));
            var maxPrs = Math.Max(1, years.Max(y => s.PrsByYear.GetValueOrDefault(y)));

            for (var i = 0; i <= 4; i++)
            {
                var y = bottom - chartHeight * i / 4;
                c.Line(left, y, right, y, "#325248", 1, "stroke-dasharray=\"4 7\" opacity=\".6\"");
                c.Text(left - 9, y + 4, SvgCanvas.Count((long)Math.Round(maxCommits * i / 4.0)), "label", 10, "text-anchor=\"end\"");
                c.Text(right + 6, y + 4, SvgCanvas.Count((long)Math.Round(maxPrs * i / 4.0)), "label", 10);
            }

            var step = (right - left) / years.Count;
            var path = new System.Text.StringBuilder();
            
            for (var index = 0; index < years.Count; index++)
            {
                var year = years[index];
                var center = left + step * (index + .5);
                var personal = s.PersonalCommitsByYear.GetValueOrDefault(year);
                var bots = s.BotCommitsByYear.GetValueOrDefault(year);
                var prs = s.PrsByYear.GetValueOrDefault(year);
                var heightPersonal = chartHeight * personal / maxCommits;
                var heightBot = chartHeight * bots / maxCommits;
                var bw = Math.Min(20, step * .25);
                c.Rect(center - bw - 2, bottom - heightPersonal, bw, Math.Max(0.5, heightPersonal), EmeraldTheme.Emerald, 3, $"class=\"growY\" style=\"animation-delay:{index * 62}ms\"");
                
                if (bots > 0)
                {
                    c.Rect(center + 2, bottom - heightBot, bw, heightBot, EmeraldTheme.Bot, 3, $"class=\"growY\" style=\"animation-delay:{index * 62 + 140}ms\"");
                }
                
                c.Text(center, 366, year.ToString(), "label", 11, "text-anchor=\"middle\"");

                if (personal > 0)
                {
                    c.Text(center - bw / 2 - 2, bottom - heightPersonal - 9, SvgCanvas.Count(personal), "sub", 10, "text-anchor=\"middle\"");
                }

                var pointY = bottom - chartHeight * prs / maxPrs;
                path.Append(index == 0 ? "M" : "L").Append(SvgCanvas.N(center)).Append(' ').Append(SvgCanvas.N(pointY)).Append(' ');
            }

            c.Add($"<path d=\"{path}\" stroke=\"{EmeraldTheme.Pr}\" stroke-width=\"2.7\" fill=\"none\" stroke-linecap=\"round\" class=\"trace\"/>");

            foreach (var year in years.Select((y, i) => (y, i)))
            {
                var x = left + step * (year.i + .5);
                var pr = s.PrsByYear.GetValueOrDefault(year.y);
                var y = bottom - chartHeight * pr / maxPrs;
                c.Circle(x, y, 4, EmeraldTheme.Pr, $"class=\"fade\" style=\"animation-delay:{year.i * 60 + 550}ms\"");
            }

            c.Text(31, 390, s.BotHistoryPartial ? "Nota: la serie bot es parcial; aumentar --bot-pages para ampliar la cobertura." : "Serie bot: cuentas bot detectadas en las ramas principales de repositorios visibles.", "sub", 11);
            return c.End();
        }

        private static string Timeline(ChronicleStats s)
        {
            var c = new SvgCanvas(1040, 393, $"Ritmo de actividad · {s.Year}", "TRAVESÍA ANUAL · CRONOLOGÍA", "Tendencia mensual: commits propios, automatizados y PRs");
            c.Text(31, 116, "Doce meses del año calendario · actividad atribuida por fecha del commit / creación del PR", "sub", 12);
            Legend(c, 31, 145, EmeraldTheme.Emerald, "Commits propios");
            Legend(c, 216, 145, EmeraldTheme.Bot, "Bots");
            Legend(c, 317, 145, EmeraldTheme.Pr, "PRs (eje derecho)");
            var left = 54.0;
            var right = 964.0;
            var top = 181.0;
            var bottom = 329.0;
            var maxCommits = Math.Max(1, s.PersonalCommitsByMonth.Concat(s.BotCommitsByMonth).Max());
            var maxPrs = Math.Max(1, s.PrsByMonth.Max());

            for (var i = 0; i < 5; i++)
            {
                var y = bottom - (bottom - top) * i / 4;
                c.Line(left, y, right, y, "#325248", 1, "stroke-dasharray=\"4 6\" opacity=\".6\"");
                c.Text(left - 9, y + 4, ((int)Math.Round(maxCommits * i / 4.0)).ToString(), "label", 10, "text-anchor=\"end\"");
                c.Text(right + 10, y + 4, ((int)Math.Round(maxPrs * i / 4.0)).ToString(), "label", 10);
            }

            for (int m = 0; m < 12; m++)
            {
                var x = left + (right - left) * m / 11.0;
                c.Text(x, 356, MonthNames[m], "label", 10, "text-anchor=\"middle\"");
            }
            
            DrawSeries(c, s.PersonalCommitsByMonth, EmeraldTheme.Emerald, maxCommits, left, right, top, bottom, 100);
            DrawSeries(c, s.BotCommitsByMonth, EmeraldTheme.Bot, maxCommits, left, right, top, bottom, 250);
            DrawSeries(c, s.PrsByMonth, EmeraldTheme.Pr, maxPrs, left, right, top, bottom, 390);
            c.Text(31, 382, s.BotYearPartial ? "La serie bot del año es un mínimo observado (escaneo incompleto)." : "Las series bot y personales se separan por la identidad del autor del commit.", "sub", 11);
            return c.End();
        }

        private static void DrawSeries(SvgCanvas c, int[] data, string color, int max, double left, double right, double top, double bottom, int delay)
        {
            var path = new System.Text.StringBuilder();
            var area = new System.Text.StringBuilder();

            for (var i = 0; i < data.Length; i++)
            {
                var x = left + (right - left) * i / 11;
                var y = bottom - (bottom - top) * data[i] / (double)max;
                path.Append(i == 0 ? 'M' : 'L').Append(SvgCanvas.N(x)).Append(' ').Append(SvgCanvas.N(y)).Append(' ');
                if (i == 0) area.Append($"M{SvgCanvas.N(x)} {SvgCanvas.N(bottom)} ");
                area.Append($"L{SvgCanvas.N(x)} {SvgCanvas.N(y)} ");
            }

            area.Append($"L{SvgCanvas.N(right)} {SvgCanvas.N(bottom)} Z");
            c.Add($"<path d=\"{area}\" fill=\"{color}\" opacity=\".07\" class=\"fade\" style=\"animation-delay:{delay + 450}ms\"/>");
            c.Add($"<path d=\"{path}\" stroke=\"{color}\" stroke-width=\"3\" stroke-linejoin=\"round\" stroke-linecap=\"round\" fill=\"none\" class=\"trace\" style=\"animation-delay:{delay}ms\"/>");

            for (int i = 0; i < data.Length; i++)
            {
                var x = left + (right - left) * i / 11;
                var y = bottom - (bottom - top) * data[i] / (double)max;
                c.Circle(x, y, 3.3, color, $"class=\"fade\" style=\"animation-delay:{delay + 550 + i * 45}ms\"");
            }
        }

        private static string Heatmap(ChronicleStats s)
        {
            var c = new SvgCanvas(1040, 312, $"Mapa de actividad · {s.Year}", "ACTIVIDAD · RASTRO DIARIO", "Matriz diaria de commits personales; la intensidad se basa en la actividad diaria del año");
            c.Text(31, 117, "Cada celda representa un día; intensidad basada en commits de tu autoría", "sub", 12);
            var firstDay = new DateOnly(s.Year, 1, 1);
            var lastDay = new DateOnly(s.Year, 12, 31);
            var start = firstDay.AddDays(-((int)firstDay.DayOfWeek + 6) % 7);
            var max = Math.Max(1, s.PersonalCommitsByDay.Values.DefaultIfEmpty(0).Max());
            var days = lastDay.DayNumber - start.DayNumber + 1;
            var columns = (days + 6) / 7;
            var cell = Math.Min(12.5, 790.0 / columns - 2.5);
            var gap = 3.0;
            var x0 = 145.0;
            var y0 = 158.0;
            var shades = new[] { "#18322B", "#246F51", "#299B69", "#34C987", "#68F4B6" };

            for (var dow = 0; dow < 7; dow++)
            {
                c.Text(122, y0 + dow * (cell + gap) + cell - 1, new[] { "L", "M", "M", "J", "V", "S", "D" }[dow], "label", 9, "text-anchor=\"middle\"");
            }

            for (var day = start; day <= lastDay; day = day.AddDays(1))
            {
                var index = day.DayNumber - start.DayNumber;
                var col = index / 7;
                var row = index % 7;
                if (day < firstDay) continue;
                var count = s.PersonalCommitsByDay.GetValueOrDefault(day.ToString("yyyy-MM-dd"));
                var level = count == 0 ? 0 : Math.Clamp(1 + (int)Math.Round(3.0 * count / max), 1, 4);
                c.Rect(x0 + col * (cell + gap), y0 + row * (cell + gap), cell, cell, shades[level], 2, $"class=\"fade\" style=\"animation-delay:{Math.Min(1200, col * 22 + row * 11)}ms\"");
            }

            for (var month = 1; month <= 12; month++)
            {
                var day = new DateOnly(s.Year, month, 1);
                var col = (day.DayNumber - start.DayNumber) / 7;
                c.Text(x0 + col * (cell + gap), 150, MonthNames[month - 1], "label", 9);
            }
            
            c.Text(143, 287, "MENOS", "label", 10);
            for (var i = 0; i < shades.Length; i++) c.Rect(200 + i * 18, 277, 13, 13, shades[i], 2);
            c.Text(295, 287, "MÁS", "label", 10);
            c.Text(605, 287, "Las fechas provienen de la zona horaria UTC registrada por GitHub", "sub", 10);
            return c.End();
        }

        private static string Repositories(List<RepositoryMetric> repos, string title, string kicker, ChronicleStats s)
        {
            var rows = repos.Count;
            var h = Math.Max(242, 159 + rows * 73 + 17);
            var c = new SvgCanvas(1040, h, title, kicker, "Repositorios ordenados según el último push");
            c.Text(31, 116, "Ordenados por último push (incluye colaboradores) · no implica commits propios", "sub", 12);
            if (rows == 0) c.Text(31, 203, "No hay repositorios visibles en esta categoría", "sub", 16);

            for (var i = 0; i < rows; i++)
            {
                var repo = repos[i];
                var y = 146 + i * 73;
                c.Panel(31, y, 978, 64);
                c.Rect(31, y, 5, 64, EmeraldTheme.LanguageColor(repo.Language.Length == 0 ? "Other" : repo.Language), 2);
                c.Text(52, y + 22, SvgCanvas.Shorten(repo.FullName, 52), "title fade", 16, $"style=\"animation-delay:{i * 80}ms\"");
                c.Text(52, y + 45, SvgCanvas.Shorten(repo.Description.Length == 0 ? "Sin descripción" : repo.Description, 88), "label", 11);
                c.Circle(708, y + 24, 5, EmeraldTheme.LanguageColor(repo.Language.Length == 0 ? "Other" : repo.Language));
                c.Text(721, y + 28, SvgCanvas.Shorten(repo.Language.Length == 0 ? "Sin detectar" : repo.Language, 15), "label", 11);
                c.Text(864, y + 28, $"★ {repo.Stars}", "label", 12);
                c.Text(989, y + 49, repo.LastPush?.ToString("dd MMM yyyy", Es) ?? "Sin fecha", "label", 10, "text-anchor=\"end\"");
                if (repo.IsPrivate) c.Text(988, y + 15, "PRIVADO", "kicker", 9, "text-anchor=\"end\"");
            }

            return c.End();
        }

        private static void Legend(SvgCanvas c, double x, double y, string color, string label)
        {
            c.Circle(x + 5, y - 4, 5, color);
            c.Text(x + 17, y, label, "label", 12);
        }
    }
}