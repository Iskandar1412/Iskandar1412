namespace IskandarGraphic.Rendering
{
    using System.Security.Cryptography;
    using System.Text;

    public static class EmeraldTheme
    {
        public const string Background = "#0A1517";
        public const string Background2 = "#102324";
        public const string Surface = "#132B29";
        public const string Surface2 = "#193B34";
        public const string Emerald = "#3FE0A2";
        public const string Jade = "#15916E";
        public const string Gold = "#E9CA76";
        public const string White = "#F3F7ED";
        public const string Muted = "#94B6AB";
        public const string Bot = "#8EA6E9";
        public const string Pr = "#E4A36E";

        // Colores reconocibles de GitHub Linguist cuando están definidos. Otros:
        // color derivado del SHA-256 del nombre (determinista e independiente del orden).
        private static readonly Dictionary<string, string> Known = new(StringComparer.OrdinalIgnoreCase)
        {
            ["JavaScript"] = "#F1E05A",
            ["TypeScript"] = "#3178C6",
            ["C#"] = "#178600",
            ["C++"] = "#F34B7D",
            ["C"] = "#555555",
            ["Java"] = "#B07219",
            ["Python"] = "#3572A5",
            ["Go"] = "#00ADD8",
            ["Rust"] = "#DEA584",
            ["Ruby"] = "#701516",
            ["PHP"] = "#4F5D95",
            ["Kotlin"] = "#A97BFF",
            ["Swift"] = "#F05138",
            ["Dart"] = "#00B4AB",
            ["HTML"] = "#E34C26",
            ["CSS"] = "#563D7C",
            ["SCSS"] = "#C6538C",
            ["Sass"] = "#A53B70",
            ["Less"] = "#1D365D",
            ["Vue"] = "#41B883",
            ["Svelte"] = "#FF3E00",
            ["Shell"] = "#89E051",
            ["PowerShell"] = "#012456",
            ["Dockerfile"] = "#384D54",
            ["Lua"] = "#000080",
            ["Perl"] = "#0298C3",
            ["Haskell"] = "#5E5086",
            ["Elixir"] = "#6E4A7E",
            ["Erlang"] = "#B83998",
            ["Scala"] = "#C22D40",
            ["R"] = "#198CE7",
            ["Julia"] = "#A270BA",
            ["MATLAB"] = "#E16737",
            ["Objective-C"] = "#438EFF",
            ["Objective-C++"] = "#6866FB",
            ["F#"] = "#B845FC",
            ["Visual Basic .NET"] = "#945DB7",
            ["Assembly"] = "#6E4C13",
            ["SQL"] = "#E38C00",
            ["PLpgSQL"] = "#336790",
            ["TSQL"] = "#E38C00",
            ["PLSQL"] = "#DAD8D8",
            ["GraphQL"] = "#E10098",
            ["JSON"] = "#292929",
            ["XML"] = "#0060AC",
            ["YAML"] = "#CB171E",
            ["TOML"] = "#9C4221",
            ["Markdown"] = "#083FA1",
            ["MDX"] = "#F8F8F8",
            ["Jupyter Notebook"] = "#DA5B0B",
            ["TeX"] = "#3D6117",
            ["Nix"] = "#7E7EFF",
            ["HCL"] = "#844FBA",
            ["Vim Script"] = "#199F4B",
            ["Emacs Lisp"] = "#C065DB",
            ["Makefile"] = "#427819",
            ["CMake"] = "#DA3434",
            ["Batchfile"] = "#C1F12E",
            ["Groovy"] = "#4298B8",
            ["Clojure"] = "#DB5855",
            ["CoffeeScript"] = "#244776",
            ["Elm"] = "#60B5CC",
            ["OCaml"] = "#EF7A08",
            ["Solidity"] = "#AA6746",
            ["Zig"] = "#EC915C",
            ["Fortran"] = "#4D41B1",
            ["Prolog"] = "#74283C",
            ["Pascal"] = "#E3F171",
            ["Delphi"] = "#EE1F35",
            ["Ada"] = "#02F88C",
            ["Crystal"] = "#000100",
            ["Bash"] = "#89E051",
            ["GDScript"] = "#355570",
            ["QML"] = "#44A51C",
            ["Blade"] = "#F7523F",
            ["Razor"] = "#512BE4",
            ["Astro"] = "#FF5A03",
            ["WebAssembly"] = "#04133B",
            ["WGSL"] = "#1A5E9A",
            ["Nim"] = "#FFC200"
        };

        public static string LanguageColor(string language)
        {
            if (Known.TryGetValue(language, out var color)) return color;
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(language.ToLowerInvariant()));
            var hue = ((bytes[0] << 8) + bytes[1]) % 360;
            var saturation = 56 + bytes[2] % 27;
            var lightness = 53 + bytes[3] % 15;
            return $"hsl({hue},{saturation}%,{lightness}%)";
        }
    }
}