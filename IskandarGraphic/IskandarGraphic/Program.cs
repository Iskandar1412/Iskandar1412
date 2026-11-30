namespace IskandarGraphic
{
    using IskandarGraphic.Rendering;
    using IskandarGraphic.Services;
    using IskandarGraphic.Models;
    using IskandarGraphic.Sample;
    using System.Text.Json;
    using System.Text;
    using System.Xml;

    internal class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                var options = ChronicleOptions.Parse(args);
                if (options.IncludePrivate) Console.WriteLine("AVISO: --include-private permite publicar nombres/metadatos privados en los SVG generados.");

                ChronicleStats stats;

                if (options.Demo)
                {
                    Console.WriteLine("MODO DEMO: datos ficticios, no corresponden a ninguna cuenta de GitHub.");
                    stats = DemoData.Create(options.Username, options.Year);
                }
                else if (options.FromJson is not null)
                {
                    stats = JsonSerializer.Deserialize<ChronicleStats>(await File.ReadAllTextAsync(options.FromJson)) ?? throw new InvalidDataException("El archivo JSON no contiene datos válidos.");
                }
                else
                {
                    var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN") ?? Environment.GetEnvironmentVariable("PAT_GITHUB_PRIVATE");
                    if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("Debes definir GITHUB_TOKEN o PAT_GITHUB_PRIVATE; para previsualizar, usa --demo.");
                    using var api = new GitHubApi(token);
                    stats = await new GitHubCollector(api, options).CollectAsync();
                }

                var directory = Path.GetFullPath(options.OutputDirectory);
                Directory.CreateDirectory(directory);
                foreach (var (name, xml) in ChronicleRenderer.RenderAll(stats))
                {
                    // Validar siempre que el archivo SVG tenga sintaxis XML válida.
                    using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
                    while (reader.Read()) { }
                    var target = Path.Combine(directory, name);
                    await File.WriteAllTextAsync(target, xml, new UTF8Encoding(false));
                    Console.WriteLine($"SVG: {target}");
                }

                var json = JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(Path.Combine(directory, "stats.json"), json, new UTF8Encoding(false));

                if (!string.IsNullOrWhiteSpace(options.ReadmePath))
                {
                    ReadmeWriter.Update(options.ReadmePath, directory);
                    Console.WriteLine($"README actualizado: {options.ReadmePath}");
                }
                foreach (var warning in stats.Warnings.Distinct().Take(20)) Console.Error.WriteLine("ADVERTENCIA: " + warning);
                if (stats.Warnings.Count > 20) Console.Error.WriteLine($"... y {stats.Warnings.Count - 20} advertencias adicionales en stats.json.");

                Console.WriteLine($"Listo: {stats.Username}, {stats.Year}; rango {stats.Grade()} ({stats.GradeScore():0.0}/100).");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ERROR: " + ex.Message);
                Environment.ExitCode = 1;
            }
        }
    }
}