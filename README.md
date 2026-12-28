# WikiMonitor

![WikiMonitor](captures/wikimonitor_0.png)

[All screenshots](https://github.com/icaza/WikiMonitor/tree/master/captures)

Real-time monitoring of Wikipedia and Wikimedia changes for Windows.

Source stream: `https://stream.wikimedia.org/v2/stream/recentchange`
Every request sends `User-Agent: WikiMonitor/1.0 (https://veydunet.com; contact@veydunet.com)`
(defined in `Core/AppInfo.cs`).

## Requirements

- Windows 10 or 11
- .NET 10 SDK to build
- Microsoft Edge WebView2 Runtime (already present on most systems)

The only NuGet package is `Microsoft.Web.WebView2`.

## Build and run

```powershell
dotnet run --project WikiMonitor -c Release
```

Or open `WikiMonitor.slnx` in Visual Studio. To publish:

```powershell
dotnet publish WikiMonitor -c Release -r win-x64 --self-contained false
```

Debug builds keep the WebView2 developer tools enabled; Release builds disable them.

## The dashboard

| Tab | Content |
|---|---|
| Overview | Key figures, throughput, bytes added/removed, who is editing, change types, most active wikis, hot pages, latest alerts |
| Live feed | Searchable, filterable stream; click a row for details and the text diff |
| Visual lab | Live river, editor/page network, heatmap, treemap, flow diagram |
| Rankings | Pages, contested pages, users, bots, languages, namespaces, change sizes, summary words |
| Alerts | Alerts by severity |
| Log actions | Blocks, deletions, new accounts and other log entries |

The **Scope & alerts** panel (Ctrl+B) selects projects, languages, change types, actors,
namespace, minimum size and keyword (plain text or regular expression), and holds the page and
user watchlists, alert thresholds, notifications, tray behavior and automatic reports.
By default the scope is all Wikipedia editions.

**Alerts:** watched page, watched user, large removal or possible blanking, large addition,
possible edit war, trending article, rapid editing. They are heuristics: check before concluding.

## Reports, recordings and captures

Everything is written under `Documents\WikiMonitor\`.

| Output | Content |
|---|---|
| Full report bundle (`reports\`) | `report.html`, `report.md` (with Mermaid), SVG diagrams, `events.csv`, `alerts.csv`, `summary.json`, dashboard capture, `SHA256SUMS.txt` |
| Single exports | HTML, Markdown, CSV, JSON or SVG diagrams |
| Recording (`recordings\`) | Every change in scope as raw NDJSON, rotated at 100 MB, each closed file with its SHA-256 |
| Captures (`captures\`) | PNG of the view, full-page PNG or PDF, each with its SHA-256 |

Statistics cover the whole session. The detailed event list in a report holds the **last 20,000
changes** (memory is bounded on purpose). To keep every change, turn recording on (Ctrl+R)
before you need it.

A SHA-256 file shows that a file has not changed since it was hashed. It is not a timestamp
or a signature.

## Keyboard shortcuts

| Key | Action |
|---|---|
| F5 / Shift+F5 | Start / stop the stream |
| F6 | Freeze the view (collection continues) |
| F11 | Full screen |
| Ctrl+1 … Ctrl+6 | Switch tab |
| Ctrl+S | Full report bundle |
| Ctrl+P | Capture the view |
| Ctrl+R | Recording on / off |
| Ctrl+B | Scope & alerts panel |
| Ctrl+O | Open the output folder |

## Security design

- The dashboard is embedded in the executable and has no network access: every WebView2 request
  is intercepted, only the embedded files are served, and a strict Content-Security-Policy applies.
- No host objects. Navigation, new windows, downloads and permission requests are blocked.
- Text coming from the wikis is inserted as text, never as HTML. The page sends the host a change
  number, not a URL.
- External links and diff requests are limited to Wikimedia hosts.
- Reports escape HTML, Markdown and SVG content, and neutralize CSV formula injection.
- The application itself contacts the event stream, and the wiki's API only when you ask for a diff.

Settings and the error log are in `%LOCALAPPDATA%\WikiMonitor\`.

## Resource use

Bounded collections (events, pages, users, alerts), batched screen updates, throttled feed,
and the dashboard is suspended while the window is minimized.

## Project layout

```
WikiMonitor/
  Core/        stream client, parser, filters, statistics, alerts, recorder, diff
  Reports/     SVG diagrams and report writers
  wwwroot/     dashboard (HTML, CSS, JavaScript, no framework)
  Ui/          dark renderer for menus and toolbars
  MainForm.cs              behavior
  MainForm.Designer.cs     all WinForms controls
```
