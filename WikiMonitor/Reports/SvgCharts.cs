using System.Globalization;
using System.Text;
using WikiMonitor.Core;

namespace WikiMonitor.Reports;

/// <summary>Self-contained SVG diagrams, with no charting library. All text is XML-escaped.</summary>
public static class SvgCharts
{
    // Validated dark-surface categorical palette, assigned in a fixed order.
    public const string Blue = "#338ced", Orange = "#e76624", Aqua = "#00a888", Yellow = "#d28e05", Red = "#eb6263";
    private const string Surface = "#141a22", Ink = "#eef2f7", Muted = "#9aa7b8", Grid = "#2a3442";

    public static readonly string[] Series = [Blue, Orange, Aqua, Yellow];

    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var b = new StringBuilder(text.Length);
        foreach (Rune rune in text.EnumerateRunes())
        {
            switch (rune.Value)
            {
                case '&': b.Append("&amp;"); break;
                case '<': b.Append("&lt;"); break;
                case '>': b.Append("&gt;"); break;
                case '"': b.Append("&quot;"); break;
                case '\'': b.Append("&#39;"); break;
                default:
                    bool control = rune.Value < 0x20 && rune.Value is not (9 or 10 or 13);
                    if (!control && rune.Value is not (0xFFFE or 0xFFFF)) b.Append(rune.ToString());
                    else b.Append(' ');
                    break;
            }
        }
        return b.ToString();
    }

    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    public static string Compact(long v)
    {
        double a = Math.Abs((double)v);
        string s = a >= 1_000_000 ? (a / 1_000_000).ToString("0.#", CultureInfo.InvariantCulture) + "M"
                 : a >= 10_000 ? (a / 1_000).ToString("0.#", CultureInfo.InvariantCulture) + "k"
                 : a.ToString("#,0", CultureInfo.InvariantCulture);
        return v < 0 ? "-" + s : s;
    }

    private static StringBuilder Begin(int width, int height, string title)
    {
        var b = new StringBuilder();
        b.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\" width=\"{width}\" height=\"{height}\" role=\"img\" aria-label=\"{Escape(title)}\" font-family=\"Segoe UI, system-ui, sans-serif\" font-size=\"12\">");
        b.Append($"<rect width=\"{width}\" height=\"{height}\" rx=\"8\" fill=\"{Surface}\"/>");
        Text(b, 16, 24, title, Ink, size: 14, weight: 600);
        return b;
    }

    private static void Text(StringBuilder b, double x, double y, string text, string fill,
        string anchor = "start", int size = 12, int weight = 400) =>
        b.Append($"<text x=\"{N(x)}\" y=\"{N(y)}\" fill=\"{fill}\" text-anchor=\"{anchor}\" font-size=\"{size}\" font-weight=\"{weight}\">{Escape(text)}</text>");

    private static void Rect(StringBuilder b, double x, double y, double w, double h, string fill, string? tip = null, double radius = 0)
    {
        if (w <= 0 || h <= 0) return;
        b.Append($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\" rx=\"{N(Math.Min(radius, w / 2))}\" fill=\"{fill}\"");
        if (tip == null) b.Append("/>");
        else b.Append($"><title>{Escape(tip)}</title></rect>");
    }

    private static void Legend(StringBuilder b, double x, double y, IReadOnlyList<(string Name, string Color)> items)
    {
        foreach ((string name, string color) in items)
        {
            Rect(b, x, y - 9, 10, 10, color, radius: 2);
            Text(b, x + 15, y, name, Muted);
            x += 30 + name.Length * 7;
        }
    }

    private static long NiceMax(long max)
    {
        if (max <= 4) return 4;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(max)));
        foreach (double step in new[] { 1.0, 2, 4, 5, 10 })
            if (step * magnitude >= max) return (long)(step * magnitude);
        return max;
    }

    private static string Time(long unix) =>
        DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string Activity(string title, IReadOnlyList<SeriesPoint> points)
    {
        const int width = 900, height = 300, left = 56, top = 56, plotW = 824, plotH = 200;
        StringBuilder b = Begin(width, height, title);
        Legend(b, left, 44, [("Edits", Blue), ("New pages", Orange), ("Log actions", Aqua), ("Categorization", Yellow)]);

        long max = NiceMax(points.Count == 0 ? 0 : points.Max(p => (long)p.Edit + p.New + p.Log + p.Categorize));
        for (int i = 0; i <= 4; i++)
        {
            double y = top + plotH - plotH * i / 4.0;
            Rect(b, left, y, plotW, 1, Grid);
            Text(b, left - 8, y + 4, Compact(max * i / 4), Muted, "end", 11);
        }

        double slot = (double)plotW / Math.Max(1, points.Count);
        double bar = Math.Max(1, Math.Min(24, slot - 2));
        int labelEvery = Math.Max(1, points.Count / 8);
        for (int i = 0; i < points.Count; i++)
        {
            SeriesPoint p = points[i];
            double x = left + i * slot + (slot - bar) / 2, y = top + plotH;
            int[] values = [p.Edit, p.New, p.Log, p.Categorize];
            string tip = $"{Time(p.Time)} UTC — edits {p.Edit}, new {p.New}, log {p.Log}, categorization {p.Categorize}";
            for (int s = 0; s < values.Length; s++)
            {
                double h = (double)values[s] / max * plotH;
                if (h <= 0) continue;
                y -= h;
                Rect(b, x, y, bar, Math.Max(0.5, h - 1), Series[s], tip);
            }
            if (i % labelEvery == 0) Text(b, x + bar / 2, top + plotH + 18, Time(p.Time), Muted, "middle", 11);
        }
        return b.Append("</svg>").ToString();
    }

    public static string Bytes(string title, IReadOnlyList<SeriesPoint> points)
    {
        const int width = 900, height = 300, left = 64, top = 56, plotW = 816, plotH = 200;
        StringBuilder b = Begin(width, height, title);
        Legend(b, left, 44, [("Bytes added", Blue), ("Bytes removed", Red)]);

        long max = NiceMax(points.Count == 0 ? 0 : points.Max(p => Math.Max(p.Added, p.Removed)));
        double mid = top + plotH / 2.0, half = plotH / 2.0;
        foreach (double f in new[] { -1.0, -0.5, 0, 0.5, 1 })
        {
            double y = mid - half * f;
            Rect(b, left, y, plotW, 1, Grid);
            Text(b, left - 8, y + 4, Compact((long)(max * f)), Muted, "end", 11);
        }

        double slot = (double)plotW / Math.Max(1, points.Count);
        double bar = Math.Max(1, Math.Min(24, slot - 2));
        int labelEvery = Math.Max(1, points.Count / 8);
        for (int i = 0; i < points.Count; i++)
        {
            SeriesPoint p = points[i];
            double x = left + i * slot + (slot - bar) / 2;
            double up = (double)p.Added / max * half, down = (double)p.Removed / max * half;
            string tip = $"{Time(p.Time)} UTC — +{p.Added:N0} / -{p.Removed:N0} bytes";
            Rect(b, x, mid - up, bar, up - 1, Blue, tip);
            Rect(b, x, mid + 1, bar, down - 1, Red, tip);
            if (i % labelEvery == 0) Text(b, x + bar / 2, top + plotH + 18, Time(p.Time), Muted, "middle", 11);
        }
        return b.Append("</svg>").ToString();
    }

    public static string Bars(string title, IReadOnlyList<NamedCount> items, string color = Blue)
    {
        const int width = 560, row = 24, labelW = 190;
        int height = 48 + Math.Max(1, items.Count) * row;
        StringBuilder b = Begin(width, height, title);
        long max = Math.Max(1, items.Count == 0 ? 1 : items.Max(i => i.Value));
        if (items.Count == 0) Text(b, 16, 56, "No data", Muted);

        for (int i = 0; i < items.Count; i++)
        {
            double y = 40 + i * row;
            string name = items[i].Name.Length > 28 ? items[i].Name[..27] + "…" : items[i].Name;
            Text(b, labelW, y + 13, name, Muted, "end");
            double w = Math.Max(2, (double)items[i].Value / max * (width - labelW - 80));
            Rect(b, labelW + 10, y + 3, w, 14, color, $"{items[i].Name}: {items[i].Value:N0}", 3);
            Text(b, labelW + 16 + w, y + 14, Compact(items[i].Value), Ink, size: 11);
        }
        return b.Append("</svg>").ToString();
    }

    public static string Donut(string title, IReadOnlyList<NamedCount> items)
    {
        const int width = 420, height = 220;
        StringBuilder b = Begin(width, height, title);
        long total = items.Sum(i => i.Value);
        const double cx = 110, cy = 128, r = 66, circumference = 2 * Math.PI * r;

        if (total == 0)
        {
            Text(b, 16, 56, "No data", Muted);
            return b.Append("</svg>").ToString();
        }

        double offset = 0;
        for (int i = 0; i < items.Count; i++)
        {
            double length = circumference * items[i].Value / total;
            double visible = Math.Max(0, length - (length > 4 ? 2 : 0));
            if (items[i].Value > 0)
            {
                b.Append($"<circle cx=\"{N(cx)}\" cy=\"{N(cy)}\" r=\"{N(r)}\" fill=\"none\" stroke=\"{Series[i % 4]}\" stroke-width=\"24\" stroke-dasharray=\"{N(visible)} {N(circumference - visible)}\" stroke-dashoffset=\"{N(-offset)}\" transform=\"rotate(-90 {N(cx)} {N(cy)})\"><title>{Escape($"{items[i].Name}: {items[i].Value:N0}")}</title></circle>");
            }
            offset += length;

            double y = 80 + i * 28;
            Rect(b, 216, y - 10, 10, 10, Series[i % 4], radius: 2);
            Text(b, 234, y, items[i].Name, Ink);
            Text(b, width - 16, y, $"{100.0 * items[i].Value / total:0.0}%", Muted, "end");
        }
        Text(b, cx, cy + 5, Compact(total), Ink, "middle", 18, 700);
        return b.Append("</svg>").ToString();
    }

    public static string Heatmap(string title, IReadOnlyList<string> wikis, long first, IReadOnlyList<int[]> cells)
    {
        const int width = 900, row = 22, left = 210, cell = 22;
        int columns = cells.Count > 0 ? cells[0].Length : 30;
        int height = 70 + Math.Max(1, wikis.Count) * row;
        StringBuilder b = Begin(width, height, title);
        if (wikis.Count == 0) Text(b, 16, 56, "No data", Muted);

        int max = 1;
        foreach (int[] line in cells)
            foreach (int v in line) max = Math.Max(max, v);

        for (int r = 0; r < wikis.Count; r++)
        {
            double y = 40 + r * row;
            Text(b, left - 10, y + 14, wikis[r], Muted, "end", 11);
            for (int c = 0; c < columns; c++)
            {
                int v = cells[r][c];
                Rect(b, left + c * cell, y, cell - 2, row - 2, HeatColor(v, max),
                    $"{wikis[r]} at {Time(first + c * 60)} UTC: {v}", 3);
            }
        }
        for (int c = 0; c < columns; c += 5)
            Text(b, left + c * cell, 40 + wikis.Count * row + 16, Time(first + c * 60), Muted, size: 11);
        return b.Append("</svg>").ToString();
    }

    /// <summary>One-hue sequential ramp; zero recedes into the surface.</summary>
    private static string HeatColor(int value, int max)
    {
        if (value == 0) return "#1b2330";
        string[] ramp = ["#0e3d7e", "#1757ac", "#2370cd", "#338ced", "#6aabf1", "#9dc8f7"];
        int i = (int)Math.Round(Math.Sqrt((double)value / max) * (ramp.Length - 1));
        return ramp[Math.Clamp(i, 0, ramp.Length - 1)];
    }

    /// <summary>Three-level flow diagram: project, then change type, then actor.</summary>
    public static string Flow(string title, IReadOnlyList<(ProjectKind Project, ChangeType Type, ActorKind Actor, long Value)> flows)
    {
        const int width = 900, height = 420, top = 56, plotH = 344, nodeW = 14, gap = 10;
        StringBuilder b = Begin(width, height, title);
        long total = flows.Sum(f => f.Value);
        if (total == 0)
        {
            Text(b, 16, 56, "No data", Muted);
            return b.Append("</svg>").ToString();
        }

        // Keep the five largest projects and fold the rest.
        var main = flows.GroupBy(f => f.Project).OrderByDescending(g => g.Sum(f => f.Value)).Take(5).Select(g => g.Key).ToHashSet();
        var data = flows.Select(f => (A: main.Contains(f.Project) ? f.Project.ToString() : "Other projects",
                                      B: f.Type.ToString(), C: f.Actor.ToString(), f.Value)).ToList();

        double[] x = [130, 443, 756];
        var levels = new[]
        {
            data.GroupBy(d => d.A).Select(g => (g.Key, V: g.Sum(d => d.Value))).OrderByDescending(n => n.V).ToList(),
            data.GroupBy(d => d.B).Select(g => (g.Key, V: g.Sum(d => d.Value))).OrderByDescending(n => n.V).ToList(),
            data.GroupBy(d => d.C).Select(g => (g.Key, V: g.Sum(d => d.Value))).OrderByDescending(n => n.V).ToList()
        };

        int maxNodes = levels.Max(l => l.Count);
        double scale = (plotH - gap * (maxNodes - 1)) / (double)total;
        var position = new Dictionary<(int, string), double>();
        for (int level = 0; level < 3; level++)
        {
            double y = top;
            foreach ((string key, long v) in levels[level])
            {
                position[(level, key)] = y;
                y += v * scale + gap;
            }
        }

        for (int level = 0; level < 2; level++)
        {
            var links = data.GroupBy(d => level == 0 ? (From: d.A, To: d.B) : (From: d.B, To: d.C))
                            .Select(g => (g.Key.From, g.Key.To, V: g.Sum(d => d.Value)))
                            .OrderBy(l => position[(level, l.From)]).ThenBy(l => position[(level + 1, l.To)]).ToList();
            var usedFrom = new Dictionary<string, double>();
            var usedTo = new Dictionary<string, double>();
            foreach ((string from, string to, long v) in links)
            {
                double h = v * scale;
                double y0 = position[(level, from)] + usedFrom.GetValueOrDefault(from);
                double y1 = position[(level + 1, to)] + usedTo.GetValueOrDefault(to);
                usedFrom[from] = usedFrom.GetValueOrDefault(from) + h;
                usedTo[to] = usedTo.GetValueOrDefault(to) + h;
                double x0 = x[level] + nodeW, x1 = x[level + 1], mx = (x0 + x1) / 2;
                b.Append($"<path d=\"M{N(x0)},{N(y0)} C{N(mx)},{N(y0)} {N(mx)},{N(y1)} {N(x1)},{N(y1)} L{N(x1)},{N(y1 + h)} C{N(mx)},{N(y1 + h)} {N(mx)},{N(y0 + h)} {N(x0)},{N(y0 + h)} Z\" fill=\"{Blue}\" fill-opacity=\"0.22\"><title>{Escape($"{from} → {to}: {v:N0}")}</title></path>");
            }
        }

        for (int level = 0; level < 3; level++)
        {
            foreach ((string key, long v) in levels[level])
            {
                double y = position[(level, key)], h = Math.Max(1, v * scale);
                Rect(b, x[level], y, nodeW, h, Blue, $"{key}: {v:N0}", 2);
                bool before = level == 0;
                if (h >= 9)
                    Text(b, before ? x[level] - 8 : x[level] + nodeW + 8, y + h / 2 + 4,
                        $"{key} {Compact(v)}", Ink, before ? "end" : "start", 11);
            }
        }
        return b.Append("</svg>").ToString();
    }

    /// <summary>Every diagram of a report, keyed by file name.</summary>
    public static Dictionary<string, string> All(ReportData r)
    {
        Counters t = r.Totals;
        string unit = r.SeriesMinutes == 1 ? "per minute" : $"per {r.SeriesMinutes} minutes";
        return new Dictionary<string, string>
        {
            ["activity"] = Activity($"Changes {unit} (UTC)", r.Series),
            ["bytes"] = Bytes($"Bytes added and removed {unit} (UTC)", r.Series),
            ["actors"] = Donut("Who makes the changes",
                [new("Registered", t.Humans), new("Bots", t.Bots), new("Temporary", t.Temporary), new("Anonymous IP", t.Anonymous)]),
            ["types"] = Donut("Change types",
                [new("Edits", t.Edits), new("New pages", t.NewPages), new("Log actions", t.LogActions), new("Categorization", t.Categorizations)]),
            ["wikis"] = Bars("Most active wikis", r.TopWikis.Take(12).ToList()),
            ["languages"] = Bars("Most active language editions", r.TopLanguages),
            ["namespaces"] = Bars("Namespaces", r.Namespaces),
            ["size-distribution"] = Bars("Size of changes (bytes)", r.Histogram),
            ["heatmap"] = Heatmap("Activity by wiki, last 30 minutes (UTC)", r.HeatWikis, r.HeatFirst, r.HeatCells),
            ["flow"] = Flow("Flow: project → change type → actor", r.Flows)
        };
    }
}
