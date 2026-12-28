using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WikiMonitor.Core;

namespace WikiMonitor.Reports;

/// <summary>Writes HTML, Markdown, CSV, JSON and SVG outputs. Every value from the stream is escaped.</summary>
public static class ReportWriter
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly UTF8Encoding Utf8Bom = new(encoderShouldEmitUTF8Identifier: true);

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string Utc(DateTimeOffset t) => t.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC";
    private static string Utc(long unix) => Utc(DateTimeOffset.FromUnixTimeSeconds(unix));
    private static string Num(long v) => v.ToString("N0", CultureInfo.InvariantCulture);
    private static string Signed(long v) => v > 0 ? "+" + Num(v) : Num(v);
    private static string H(string? s) => SvgCharts.Escape(s);

    /// <summary>Complete report folder with a SHA-256 manifest. Returns the folder path.</summary>
    public static string WriteBundle(string root, ReportData r)
    {
        string stamp = r.GeneratedAt.UtcDateTime.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        string folder = Path.Combine(root, $"report_{stamp}Z");
        for (int i = 2; Directory.Exists(folder); i++) folder = Path.Combine(root, $"report_{stamp}Z_{i}");
        Directory.CreateDirectory(folder);

        WriteDiagrams(Path.Combine(folder, "diagrams"), r);
        File.WriteAllText(Path.Combine(folder, "report.html"), Html(r), Utf8);
        File.WriteAllText(Path.Combine(folder, "report.md"), Markdown(r, "diagrams/"), Utf8);
        File.WriteAllText(Path.Combine(folder, "events.csv"), EventsCsv(r), Utf8Bom);
        File.WriteAllText(Path.Combine(folder, "alerts.csv"), AlertsCsv(r), Utf8Bom);
        File.WriteAllText(Path.Combine(folder, "summary.json"), Summary(r), Utf8);
        return folder;
    }

    /// <summary>Lists the SHA-256 of every file of a folder, in "sha256sum" format.</summary>
    public static void WriteManifest(string folder)
    {
        var manifest = new StringBuilder();
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(file) == "SHA256SUMS.txt") continue;
            using FileStream stream = File.OpenRead(file);
            manifest.Append(Convert.ToHexStringLower(SHA256.HashData(stream)))
                    .Append("  ")
                    .Append(Path.GetRelativePath(folder, file).Replace('\\', '/'))
                    .Append('\n');
        }
        File.WriteAllText(Path.Combine(folder, "SHA256SUMS.txt"), manifest.ToString(), Utf8);
    }

    public static void WriteDiagrams(string folder, ReportData r)
    {
        Directory.CreateDirectory(folder);
        foreach ((string name, string svg) in SvgCharts.All(r))
            File.WriteAllText(Path.Combine(folder, name + ".svg"), svg, Utf8);
    }

    public static void WriteText(string path, string content, bool bom = false) =>
        File.WriteAllText(path, content, bom ? Utf8Bom : Utf8);

    // ---------------------------------------------------------------- HTML

    public static string Html(ReportData r)
    {
        Counters t = r.Totals;
        Dictionary<string, string> svg = SvgCharts.All(r);
        var b = new StringBuilder(256 * 1024);

        b.Append("""
            <!DOCTYPE html>
            <html lang="en-US">
            <head>
            <meta charset="utf-8">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'">
            <meta name="referrer" content="no-referrer">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>WikiMonitor report</title>
            <style>
            :root{color-scheme:dark}
            body{margin:0;background:#0c1016;color:#eef2f7;font:14px/1.5 "Segoe UI",system-ui,sans-serif}
            main{max-width:1180px;margin:0 auto;padding:24px 16px 64px}
            h1{margin:0 0 4px;font-size:26px}h2{margin:36px 0 12px;font-size:18px;border-bottom:1px solid #2a3442;padding-bottom:6px}
            .muted{color:#9aa7b8}
            .kpis{display:grid;grid-template-columns:repeat(auto-fill,minmax(160px,1fr));gap:10px;margin-top:18px}
            .kpi{background:#141a22;border:1px solid #222b37;border-radius:8px;padding:10px 14px}
            .kpi b{display:block;font-size:22px}
            .charts{display:flex;flex-wrap:wrap;gap:14px}
            .charts svg{max-width:100%;height:auto}
            .scroll{overflow-x:auto}
            table{border-collapse:collapse;width:100%;background:#141a22;border-radius:8px;font-size:13px}
            th,td{text-align:left;padding:6px 10px;border-bottom:1px solid #222b37;vertical-align:top}
            th{color:#9aa7b8;font-weight:600}
            td.n,th.n{text-align:right;font-variant-numeric:tabular-nums;white-space:nowrap}
            a{color:#6aabf1;text-decoration:none}a:hover{text-decoration:underline}
            .High{color:#ff8a8b}.Medium{color:#f18a59}.Low{color:#fbb315}.Info{color:#9aa7b8}
            details summary{cursor:pointer;margin:8px 0}
            @media print{:root{color-scheme:light}body{background:#fff;color:#000}table,.kpi{background:#fff}h2{break-after:avoid}}
            </style>
            </head>
            <body><main>

            """);

        b.Append("<h1>WikiMonitor — real-time analysis report</h1>");
        b.Append($"<div class=\"muted\">Generated {Utc(r.GeneratedAt)} · session started {Utc(r.StartedAt)} · duration {Duration(r)}</div>");
        b.Append($"<p><b>Scope:</b> {H(r.ScopeHistory.LastOrDefault())}</p>");

        b.Append("<div class=\"kpis\">");
        foreach ((string label, string value) in Kpis(r))
            b.Append($"<div class=\"kpi\"><b>{H(value)}</b><span class=\"muted\">{H(label)}</span></div>");
        b.Append("</div>");

        b.Append("<h2>Activity over time</h2><div class=\"charts\">").Append(svg["activity"]).Append(svg["bytes"]).Append("</div>");
        b.Append("<h2>Distribution</h2><div class=\"charts\">");
        foreach (string name in new[] { "actors", "types", "wikis", "languages", "namespaces", "size-distribution" }) b.Append(svg[name]);
        b.Append("</div><h2>Flows and intensity</h2><div class=\"charts\">").Append(svg["flow"]).Append(svg["heatmap"]).Append("</div>");

        Section(b, "Alerts", $"{Num(r.AlertCount)} raised. Alerts are automated heuristics, not verdicts.");
        TableStart(b, "Time (UTC)", "Severity", "Type", "Details", "Page", "Wiki");
        foreach (Alert a in Enumerable.Reverse(r.Alerts).Take(300))
        {
            b.Append($"<tr><td>{Utc(a.Time)}</td><td class=\"{a.Severity}\">● {a.Severity}</td><td>{H(a.Kind)}</td><td>{H(a.Message)}</td><td>{PageLink(a.Domain, a.Title)}</td><td>{H(a.Domain)}</td></tr>");
        }
        TableEnd(b, r.Alerts.Count);

        PageTable(b, "Most changed pages", r.TopPages);
        PageTable(b, "Contested pages (reverts)", r.Contested);
        UserTable(b, "Most active users", r.TopUsers);
        UserTable(b, "Most active bots", r.TopBots);
        ChangeTable(b, "Largest removals", r.LargestRemovals);
        ChangeTable(b, "Largest additions", r.LargestAdditions);

        Section(b, "Log actions", "Deletions, blocks, protections, moves, uploads, account creations…");
        TableStart(b, "Action", "#Count");
        foreach (NamedCount c in r.LogActions) b.Append($"<tr><td>{H(c.Name)}</td><td class=\"n\">{Num(c.Value)}</td></tr>");
        TableEnd(b, r.LogActions.Count);

        Section(b, "Frequent words in edit summaries", "Bots excluded.");
        b.Append("<p>").Append(string.Join(" · ", r.Words.Select(w => $"{H(w.Name)} <span class=\"muted\">{Num(w.Value)}</span>"))).Append("</p>");

        Section(b, "Methodology and limits", "");
        b.Append("<ul>");
        foreach (string line in Methodology(r)) b.Append($"<li>{H(line)}</li>");
        b.Append("</ul>");

        if (r.ScopeHistory.Count > 1)
        {
            b.Append("<p>The scope changed during the session:</p><ol>");
            foreach (string s in r.ScopeHistory) b.Append($"<li>{H(s)}</li>");
            b.Append("</ol>");
        }

        b.Append("<details><summary>Connection log</summary>");
        TableStart(b, "Time (UTC)", "State", "Message");
        foreach (ConnectionEntry c in r.Connection)
            b.Append($"<tr><td>{Utc(c.Time)}</td><td>{c.State}</td><td>{H(c.Message)}</td></tr>");
        TableEnd(b, r.Connection.Count);
        b.Append("</details></main></body></html>\n");
        return b.ToString();
    }

    private static void Section(StringBuilder b, string title, string note)
    {
        b.Append($"<h2>{H(title)}</h2>");
        if (note.Length > 0) b.Append($"<p class=\"muted\">{H(note)}</p>");
    }

    /// <summary>Headers starting with '#' are numeric columns.</summary>
    private static void TableStart(StringBuilder b, params string[] headers)
    {
        b.Append("<div class=\"scroll\"><table><thead><tr>");
        foreach (string h in headers)
            b.Append(h.StartsWith('#') ? $"<th class=\"n\">{H(h[1..])}</th>" : $"<th>{H(h)}</th>");
        b.Append("</tr></thead><tbody>");
    }

    private static void TableEnd(StringBuilder b, int rows)
    {
        b.Append("</tbody></table></div>");
        if (rows == 0) b.Append("<p class=\"muted\">Nothing to report.</p>");
    }

    private static string PageLink(string domain, string title)
    {
        string? url = new ChangeEvent { Domain = domain, Title = title }.PageUrl;
        return url == null ? H(title) : $"<a href=\"{H(url)}\" rel=\"noopener noreferrer\" target=\"_blank\">{H(title)}</a>";
    }

    private static void PageTable(StringBuilder b, string title, List<PageRecord> pages)
    {
        Section(b, title, "");
        TableStart(b, "Page", "Wiki", "#Changes", "#Editors", "#Reverts", "#Net bytes", "#Churn");
        foreach (PageRecord p in pages)
            b.Append($"<tr><td>{PageLink(p.Domain, p.Title)}</td><td>{H(p.Domain)}</td><td class=\"n\">{Num(p.Changes)}</td><td class=\"n\">{Num(p.Editors)}</td><td class=\"n\">{Num(p.Reverts)}</td><td class=\"n\">{Signed(p.Net)}</td><td class=\"n\">{Num(p.Churn)}</td></tr>");
        TableEnd(b, pages.Count);
    }

    private static void UserTable(StringBuilder b, string title, List<UserRecord> users)
    {
        Section(b, title, "");
        TableStart(b, "User", "Kind", "#Changes", "#Net bytes");
        foreach (UserRecord u in users)
            b.Append($"<tr><td>{H(u.Name)}</td><td>{u.Actor}</td><td class=\"n\">{Num(u.Changes)}</td><td class=\"n\">{Signed(u.Net)}</td></tr>");
        TableEnd(b, users.Count);
    }

    private static void ChangeTable(StringBuilder b, string title, List<ChangeEvent> changes)
    {
        Section(b, title, "");
        TableStart(b, "Time (UTC)", "#Bytes", "Page", "User", "Summary", "Diff");
        foreach (ChangeEvent c in changes)
        {
            string diff = c.DiffUrl is string url ? $"<a href=\"{H(url)}\" rel=\"noopener noreferrer\" target=\"_blank\">view</a>" : "";
            b.Append($"<tr><td>{Utc(c.Timestamp)}</td><td class=\"n\">{Signed(c.Delta)}</td><td>{PageLink(c.Domain, c.Title)}<br><span class=\"muted\">{H(c.Domain)}</span></td><td>{H(c.User)}</td><td>{H(c.Comment)}</td><td>{diff}</td></tr>");
        }
        TableEnd(b, changes.Count);
    }

    // ---------------------------------------------------------------- Markdown

    /// <summary>Neutralizes Markdown and HTML syntax in untrusted text.</summary>
    public static string Md(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var b = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            switch (c)
            {
                case '\r' or '\n' or '\t': b.Append(' '); break;
                case '<': b.Append("&lt;"); break;
                case '>': b.Append("&gt;"); break;
                case '&': b.Append("&amp;"); break;
                case '\\' or '`' or '*' or '_' or '[' or ']' or '|' or '#' or '!' or '~' or '$':
                    b.Append('\\').Append(c); break;
                case ':': b.Append("&#58;"); break; // prevents bare-URL auto-linking
                default:
                    if (!char.IsControl(c)) b.Append(c);
                    break;
            }
        }
        return b.ToString().Replace("www.", "www&#46;", StringComparison.OrdinalIgnoreCase);
    }

    private static string MdPage(string domain, string title)
    {
        string? url = new ChangeEvent { Domain = domain, Title = title }.PageUrl;
        if (url == null) return Md(title);
        url = url.Replace("(", "%28", StringComparison.Ordinal).Replace(")", "%29", StringComparison.Ordinal)
                 .Replace("|", "%7C", StringComparison.Ordinal);
        return $"[{Md(title)}]({url})";
    }

    private static string MermaidLabel(string s) =>
        new(s.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '-' or '_').ToArray());

    public static string Markdown(ReportData r, string? diagramPrefix)
    {
        Counters t = r.Totals;
        var b = new StringBuilder(64 * 1024);

        b.AppendLine("# WikiMonitor — real-time analysis report").AppendLine();
        b.AppendLine($"- Generated: {Utc(r.GeneratedAt)}");
        b.AppendLine($"- Session started: {Utc(r.StartedAt)} (duration {Duration(r)})");
        b.AppendLine($"- Scope: {Md(r.ScopeHistory.LastOrDefault())}").AppendLine();

        b.AppendLine("## Key figures").AppendLine();
        b.AppendLine("| Metric | Value |").AppendLine("|---|---:|");
        foreach ((string label, string value) in Kpis(r)) b.AppendLine($"| {label} | {value} |");

        Mermaid(b, "Who makes the changes",
            [new("Registered", t.Humans), new("Bots", t.Bots), new("Temporary", t.Temporary), new("Anonymous IP", t.Anonymous)]);
        Mermaid(b, "Change types",
            [new("Edits", t.Edits), new("New pages", t.NewPages), new("Log actions", t.LogActions), new("Categorization", t.Categorizations)]);

        if (r.TopWikis.Count > 0)
        {
            var wikis = r.TopWikis.Take(8).ToList();
            b.AppendLine().AppendLine("## Most active wikis").AppendLine().AppendLine("```mermaid").AppendLine("xychart-beta horizontal");
            b.AppendLine($"  x-axis [{string.Join(", ", wikis.Select(w => "\"" + MermaidLabel(w.Name) + "\""))}]");
            b.AppendLine("  y-axis \"Changes\"");
            b.AppendLine($"  bar [{string.Join(", ", wikis.Select(w => w.Value.ToString(CultureInfo.InvariantCulture)))}]");
            b.AppendLine("```");
        }

        if (diagramPrefix != null)
        {
            b.AppendLine().AppendLine("## Diagrams").AppendLine();
            foreach (string name in SvgCharts.All(r).Keys) b.AppendLine($"![{name}]({diagramPrefix}{name}.svg)").AppendLine();
        }

        b.AppendLine("## Alerts").AppendLine();
        b.AppendLine($"{Num(r.AlertCount)} raised. Alerts are automated heuristics, not verdicts.").AppendLine();
        if (r.Alerts.Count > 0)
        {
            b.AppendLine("| Time (UTC) | Severity | Type | Details | Page |").AppendLine("|---|---|---|---|---|");
            foreach (Alert a in Enumerable.Reverse(r.Alerts).Take(100))
                b.AppendLine($"| {Utc(a.Time)} | {a.Severity} | {Md(a.Kind)} | {Md(a.Message)} | {MdPage(a.Domain, a.Title)} |");
        }

        MdPages(b, "Most changed pages", r.TopPages);
        MdPages(b, "Contested pages (reverts)", r.Contested);
        MdUsers(b, "Most active users", r.TopUsers);
        MdUsers(b, "Most active bots", r.TopBots);
        MdChanges(b, "Largest removals", r.LargestRemovals);
        MdChanges(b, "Largest additions", r.LargestAdditions);

        if (r.LogActions.Count > 0)
        {
            b.AppendLine().AppendLine("## Log actions").AppendLine().AppendLine("| Action | Count |").AppendLine("|---|---:|");
            foreach (NamedCount c in r.LogActions) b.AppendLine($"| {Md(c.Name)} | {Num(c.Value)} |");
        }

        b.AppendLine().AppendLine("## Methodology and limits").AppendLine();
        foreach (string line in Methodology(r)) b.AppendLine($"- {line}");
        return b.ToString();
    }

    private static void Mermaid(StringBuilder b, string title, NamedCount[] items)
    {
        if (items.All(i => i.Value == 0)) return;
        b.AppendLine().AppendLine($"## {title}").AppendLine().AppendLine("```mermaid").AppendLine($"pie showData title {title}");
        foreach (NamedCount i in items.Where(i => i.Value > 0))
            b.AppendLine($"  \"{MermaidLabel(i.Name)}\" : {i.Value.ToString(CultureInfo.InvariantCulture)}");
        b.AppendLine("```");
    }

    private static void MdPages(StringBuilder b, string title, List<PageRecord> pages)
    {
        if (pages.Count == 0) return;
        b.AppendLine().AppendLine($"## {title}").AppendLine();
        b.AppendLine("| Page | Wiki | Changes | Editors | Reverts | Net bytes |").AppendLine("|---|---|---:|---:|---:|---:|");
        foreach (PageRecord p in pages)
            b.AppendLine($"| {MdPage(p.Domain, p.Title)} | {p.Domain} | {p.Changes} | {p.Editors} | {p.Reverts} | {Signed(p.Net)} |");
    }

    private static void MdUsers(StringBuilder b, string title, List<UserRecord> users)
    {
        if (users.Count == 0) return;
        b.AppendLine().AppendLine($"## {title}").AppendLine();
        b.AppendLine("| User | Kind | Changes | Net bytes |").AppendLine("|---|---|---:|---:|");
        foreach (UserRecord u in users) b.AppendLine($"| {Md(u.Name)} | {u.Actor} | {u.Changes} | {Signed(u.Net)} |");
    }

    private static void MdChanges(StringBuilder b, string title, List<ChangeEvent> changes)
    {
        if (changes.Count == 0) return;
        b.AppendLine().AppendLine($"## {title}").AppendLine();
        b.AppendLine("| Time (UTC) | Bytes | Page | User | Diff |").AppendLine("|---|---:|---|---|---|");
        foreach (ChangeEvent c in changes)
            b.AppendLine($"| {Utc(c.Timestamp)} | {Signed(c.Delta)} | {MdPage(c.Domain, c.Title)} | {Md(c.User)} | {(c.DiffUrl is string u ? $"[view]({u})" : "")} |");
    }

    // ---------------------------------------------------------------- shared

    private static string Duration(ReportData r)
    {
        TimeSpan d = r.GeneratedAt - r.StartedAt;
        return $"{(int)d.TotalHours:00}:{d.Minutes:00}:{d.Seconds:00}";
    }

    private static List<(string, string)> Kpis(ReportData r)
    {
        Counters t = r.Totals;
        string approx = r.Approximate ? "≈ " : "";
        return
        [
            ("Changes in scope", Num(t.Events)),
            ("Events received", Num(r.Received)),
            ("Edits", Num(t.Edits)),
            ("New pages", Num(t.NewPages)),
            ("Log actions", Num(t.LogActions)),
            ("Bytes added", Num(t.BytesAdded)),
            ("Bytes removed", Num(t.BytesRemoved)),
            ("Unique pages", approx + Num(r.UniquePages)),
            ("Unique users", approx + Num(r.UniqueUsers)),
            ("Bot changes", Num(t.Bots)),
            ("Temporary / anonymous", Num(t.Temporary + t.Anonymous)),
            ("Suspected reverts", Num(t.Reverts)),
            ("Alerts", Num(r.AlertCount))
        ];
    }

    private static IEnumerable<string> Methodology(ReportData r)
    {
        yield return $"Source: {AppInfo.StreamUrl} (Wikimedia EventStreams). Collected with {AppInfo.Name} {AppInfo.Version}.";
        yield return $"User-Agent: {AppInfo.UserAgent}";
        yield return "Times are those carried by the events, in UTC. Synthetic “canary” events are discarded.";
        yield return $"Duplicates discarded after reconnections: {Num(r.Duplicates)}.";
        yield return "Interruptions are listed in the connection log of the HTML report: events may be missing for long outages.";
        yield return $"Aggregates cover the whole session. Event exports hold at most the last {Num(MonitorSession.RetainedEvents)} changes; use continuous recording for a full capture.";
        yield return "Revert, edit-war and trending detections are heuristics based on edit summaries and timing.";
        if (r.Approximate) yield return "The session exceeded the memory limits: unique counts and rankings are approximations.";
        yield return "Usernames and IP addresses are public data from the wikis; handle reports according to applicable privacy law.";
    }

    // ---------------------------------------------------------------- CSV / JSON

    /// <summary>Quotes a CSV field and defuses spreadsheet formula injection.</summary>
    public static string Csv(string? value)
    {
        string v = value ?? "";
        if (v.Length > 0 && v[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n' or '＝' or '＋' or '－' or '＠') v = "'" + v;
        return "\"" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    public static string EventsCsv(ReportData r)
    {
        var b = new StringBuilder(r.Events.Count * 200 + 200);
        b.Append("time_utc,domain,type,namespace,title,user,actor,minor,old_length,new_length,delta,old_revision,new_revision,revert,log_type,log_action,comment,diff_url\r\n");
        foreach (ChangeEvent c in r.Events)
        {
            b.Append(string.Join(',',
                DateTimeOffset.FromUnixTimeSeconds(c.Timestamp).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                Csv(c.Domain), c.Type, c.Namespace.ToString(CultureInfo.InvariantCulture),
                Csv(c.Title), Csv(c.User), c.Actor, c.Minor ? "true" : "false",
                c.OldLength?.ToString(CultureInfo.InvariantCulture), c.NewLength?.ToString(CultureInfo.InvariantCulture),
                c.HasSize ? c.Delta.ToString(CultureInfo.InvariantCulture) : "",
                c.OldRevision?.ToString(CultureInfo.InvariantCulture), c.NewRevision?.ToString(CultureInfo.InvariantCulture),
                c.IsRevert ? "true" : "false", Csv(c.LogType), Csv(c.LogAction), Csv(c.Comment), Csv(c.DiffUrl)));
            b.Append("\r\n");
        }
        return b.ToString();
    }

    public static string AlertsCsv(ReportData r)
    {
        var b = new StringBuilder("time_utc,severity,type,message,domain,page,user\r\n");
        foreach (Alert a in r.Alerts)
            b.Append(string.Join(',', Utc(a.Time), a.Severity, Csv(a.Kind), Csv(a.Message), Csv(a.Domain), Csv(a.Title), Csv(a.User))).Append("\r\n");
        return b.ToString();
    }

    public static string Summary(ReportData r) => JsonSerializer.Serialize(new
    {
        tool = $"{AppInfo.Name} {AppInfo.Version}",
        source = AppInfo.StreamUrl,
        r.GeneratedAt,
        r.StartedAt,
        scope = r.ScopeHistory,
        r.Totals,
        r.Received,
        r.Duplicates,
        r.UniquePages,
        r.UniqueUsers,
        r.Approximate,
        seriesMinutes = r.SeriesMinutes,
        r.Series,
        r.TopWikis,
        r.TopLanguages,
        r.Namespaces,
        r.LogActions,
        r.Words,
        sizeHistogram = r.Histogram,
        r.TopPages,
        contested = r.Contested,
        r.TopUsers,
        r.TopBots,
        r.AlertCount,
        r.Alerts,
        r.Connection
    }, Json);
}
