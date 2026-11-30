namespace IskandarGraphic.Rendering
{
    using System.Globalization;
    using System.Text;
    using System.Net;

    public sealed class SvgCanvas
    {
        private readonly StringBuilder _sb = new();
        private readonly int _width;
        private readonly int _height;

        public SvgCanvas(int width, int height, string title, string kicker, string subtitle = "")
        {
            _width = width; _height = height;
            _sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\" width=\"{width}\" height=\"{height}\" role=\"img\" aria-label=\"{E(title)}\">");
            _sb.Append($"<title>{E(title)}</title><desc>{E(subtitle.Length > 0 ? subtitle : title)}</desc>");
            _sb.Append("""
        <defs>
          <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stop-color="#0A1517"/><stop offset="0.55" stop-color="#102925"/><stop offset="1" stop-color="#081314"/>
          </linearGradient>
          <linearGradient id="em" x1="0" y1="0" x2="1" y2="0">
            <stop offset="0" stop-color="#148C69"/><stop offset="0.5" stop-color="#54EFAD"/><stop offset="1" stop-color="#17976E"/>
          </linearGradient>
          <linearGradient id="gold" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0" stop-color="#FFF2B6"/><stop offset="0.48" stop-color="#E6BB5A"/><stop offset="1" stop-color="#9F7B36"/>
          </linearGradient>
          <radialGradient id="aura"><stop offset="0" stop-color="#2DBE87" stop-opacity=".24"/><stop offset="1" stop-color="#2DBE87" stop-opacity="0"/></radialGradient>
          <filter id="glow" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="3" result="blur"/><feMerge><feMergeNode in="blur"/><feMergeNode in="SourceGraphic"/></feMerge></filter>
          <clipPath id="cardclip"><rect width="100%" height="100%" rx="24"/></clipPath>
        </defs>
        <style>
          text {font-family: 'Segoe UI', Inter, Arial, sans-serif;}
          .title {fill:#F3F7ED;font-weight:800;letter-spacing:0.15px;}
          .kicker {fill:#E9CA76;letter-spacing:3px;font-size:12px;font-weight:750;}
          .sub {fill:#94B6AB;font-size:13px;}
          .label {fill:#94B6AB;font-size:13px;}
          .metric {fill:#F3F7ED;font-size:32px;font-weight:790;}
          .intro {animation: enter 750ms cubic-bezier(.18,.85,.24,1) both;}
          .fade {animation: fadeUp 820ms ease both;}
          .grow {transform-box:fill-box;transform-origin:left center;animation: grow 1250ms cubic-bezier(.19,.8,.2,1) both;}
          .growY {transform-box:fill-box;transform-origin:center bottom;animation: growY 1250ms cubic-bezier(.19,.8,.2,1) both;}
          .twinkle {animation: twinkle 3.6s ease-in-out infinite;}
          .pulse {animation: pulse 3.8s ease-in-out infinite;}
          .dash {animation: dash 16s linear infinite;}
          .trace {stroke-dasharray: 1; stroke-dashoffset: 0; animation: trace 2.2s cubic-bezier(.3,.3,.2,1) both;}
          .ring {animation: ring 2.2s ease-out both;}
          @keyframes enter {from {opacity:0;transform:translateY(10px)}to{opacity:1;transform:translateY(0)}}
          @keyframes fadeUp {from {opacity:0;transform:translateY(8px)}to{opacity:1;transform:translateY(0)}}
          @keyframes fadeIn {from{opacity:0}to{opacity:1}}
          @keyframes grow {from {transform:scaleX(0)}to {transform:scaleX(1)}}
          @keyframes growY {from {transform:scaleY(0)}to {transform:scaleY(1)}}
          @keyframes twinkle {0%,100%{opacity:.28}50%{opacity:1}}
          @keyframes pulse {0%,100%{opacity:.58}50%{opacity:1}}
          @keyframes dash {to{stroke-dashoffset:-60}}
          @keyframes trace {from {stroke-dashoffset:1} to {stroke-dashoffset:0}}
          @keyframes ring {from {stroke-dashoffset:540.35}to{stroke-dashoffset:var(--offset,0)}}
          @media (prefers-reduced-motion:reduce) {*,*::before,*::after {animation:none!important;transition:none!important}}
        </style>
        """);
            Rect(0, 0, width, height, "url(#bg)", 24);
            _sb.Append($"<rect x=\"1\" y=\"1\" width=\"{width - 2}\" height=\"{height - 2}\" rx=\"24\" fill=\"none\" stroke=\"#426557\" stroke-opacity=\".72\"/>");
            _sb.Append($"<circle cx=\"{width - 34}\" cy=\"27\" r=\"190\" fill=\"url(#aura)\"/>");
            _sb.Append($"<path d=\"M24 51H{width - 24}\" stroke=\"#E9CA76\" stroke-opacity=\".18\"/>");
            _sb.Append($"<path d=\"M24 {height - 17}H{width - 24}\" stroke=\"#2F6352\" stroke-opacity=\".55\"/>");
            Text(30, 28, kicker.ToUpperInvariant(), "kicker");
            if (!string.IsNullOrWhiteSpace(title)) Text(30, 91, title, "title", 30);
            Triforce(width - 50, 83, 19);
        }

        public static string E(string? value) => WebUtility.HtmlEncode(value ?? "");
        public static string N(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        public static string Count(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
        public static string Shorten(string value, int max) => value.Length <= max ? value : value[..Math.Max(0, max - 1)] + "…";

        public void Add(string xml) => _sb.Append(xml);

        public void Rect(double x, double y, double w, double h, string fill, double r = 0, string extra = "") =>
            _sb.Append($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\" rx=\"{N(r)}\" fill=\"{fill}\" {extra}/>");

        public void Line(double x1, double y1, double x2, double y2, string stroke, double width = 1, string extra = "") =>
            _sb.Append($"<line x1=\"{N(x1)}\" y1=\"{N(y1)}\" x2=\"{N(x2)}\" y2=\"{N(y2)}\" stroke=\"{stroke}\" stroke-width=\"{N(width)}\" {extra}/>");

        public void Text(double x, double y, string value, string cls = "label", double? size = null, string extra = "") =>
            _sb.Append($"<text x=\"{N(x)}\" y=\"{N(y)}\" class=\"{cls}\" {(size is null ? "" : $"font-size=\"{N(size.Value)}\"")} {extra}>{E(value)}</text>");

        public void Circle(double x, double y, double r, string fill, string extra = "") =>
            _sb.Append($"<circle cx=\"{N(x)}\" cy=\"{N(y)}\" r=\"{N(r)}\" fill=\"{fill}\" {extra}/>");

        public void Triforce(double x, double y, double size)
        {
            var h = size * Math.Sqrt(3) / 2;
            _sb.Append($"<g class=\"twinkle\" transform=\"translate({N(x)},{N(y)})\" fill=\"url(#gold)\" filter=\"url(#glow)\">");
            void Triangle(double cx, double top)
            {
                _sb.Append($"<path d=\"M{N(cx)} {N(top)} L{N(cx - size / 2)} {N(top + h)} L{N(cx + size / 2)} {N(top + h)} Z\"/>");
            }
            Triangle(0, -h - 1);
            Triangle(-size / 2 - 1, 1);
            Triangle(size / 2 + 1, 1);
            _sb.Append("</g>");
        }

        public void Panel(double x, double y, double w, double h) => Rect(x, y, w, h, "#112A27", 14, "stroke=\"#316354\" stroke-opacity=\".62\"");

        public string End()
        {
            _sb.Append("</svg>");
            return _sb.ToString();
        }
    }
}