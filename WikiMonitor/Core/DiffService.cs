using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WikiMonitor.Core;

public sealed record DiffSegment(string Text, bool Changed);

public sealed record DiffLine(string Kind, IReadOnlyList<DiffSegment> Segments);

public sealed record DiffResult(IReadOnlyList<DiffLine> Lines, string? Error);

/// <summary>
/// Fetches a revision diff on demand through the MediaWiki "compare" API and converts it to plain text,
/// so no remote HTML ever reaches the dashboard. Requests are serialized and spaced out.
/// </summary>
public sealed partial class DiffService : IDisposable
{
    private const int MaxLines = 400;

    private readonly HttpClient _http;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private long _lastRequest;

    public DiffService()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(10)
        };
        _http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(20),
            MaxResponseContentBufferSize = 4 * 1024 * 1024
        };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", AppInfo.UserAgent);
    }

    public async Task<DiffResult> GetAsync(ChangeEvent change, CancellationToken token = default)
    {
        if (!WikimediaHosts.IsAllowed(change.Domain)) return Fail("This wiki is not on the allow-list.");
        if (change.NewRevision is not long to || change.OldRevision is not long from)
            return Fail("No previous revision to compare (new page or log action). Use “Open page”.");

        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            long wait = 1000 - (Environment.TickCount64 - _lastRequest);
            if (wait > 0) await Task.Delay((int)wait, token).ConfigureAwait(false);
            _lastRequest = Environment.TickCount64;

            string url = $"https://{change.Domain}/w/api.php?action=compare&fromrev={from}&torev={to}&prop=diff&format=json&formatversion=2";
            using HttpResponseMessage response = await _http.GetAsync(url, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return Fail($"The wiki answered {(int)response.StatusCode}. Try again later.");

            string json = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("compare", out JsonElement compare)
                && compare.TryGetProperty("body", out JsonElement body))
            {
                return new DiffResult(Parse(body.GetString() ?? ""), null);
            }
            return Fail("The revision is no longer available (deleted or hidden).");
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or TaskCanceledException or RegexMatchTimeoutException)
        {
            return Fail("Could not load the diff: " + e.Message);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static DiffResult Fail(string message) => new([], message);

    public static List<DiffLine> Parse(string html)
    {
        var lines = new List<DiffLine>();
        foreach (Match row in Row().Matches(html))
        {
            bool contextAdded = false;
            foreach (Match cell in Cell().Matches(row.Groups[1].Value))
            {
                string attributes = cell.Groups[1].Value;
                string? kind =
                    attributes.Contains("diff-lineno", StringComparison.Ordinal) ? "line" :
                    attributes.Contains("diff-deletedline", StringComparison.Ordinal) ? "del" :
                    attributes.Contains("diff-addedline", StringComparison.Ordinal) ? "add" :
                    attributes.Contains("diff-context", StringComparison.Ordinal) ? "ctx" : null;
                if (kind == null) continue;

                // Context and line-number cells are duplicated (old and new side).
                if (kind is "ctx" or "line")
                {
                    if (contextAdded) continue;
                    contextAdded = true;
                }

                lines.Add(new DiffLine(kind, Segments(cell.Groups[2].Value)));
                if (lines.Count >= MaxLines) return lines;
            }
        }
        return lines;
    }

    private static List<DiffSegment> Segments(string inner)
    {
        var segments = new List<DiffSegment>();
        int position = 0;
        foreach (Match change in Inline().Matches(inner))
        {
            Add(segments, inner[position..change.Index], false);
            Add(segments, change.Groups[2].Value, true);
            position = change.Index + change.Length;
        }
        Add(segments, inner[position..], false);
        return segments;
    }

    private static void Add(List<DiffSegment> segments, string fragment, bool changed)
    {
        string text = WebUtility.HtmlDecode(Tags().Replace(fragment, ""));
        if (text.Length > 4000) text = text[..4000] + "…";
        if (text.Length > 0) segments.Add(new DiffSegment(text, changed));
    }

    [GeneratedRegex("<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline, 500)]
    private static partial Regex Row();

    [GeneratedRegex("<td([^>]*)>(.*?)</td>", RegexOptions.Singleline, 500)]
    private static partial Regex Cell();

    [GeneratedRegex(@"<(ins|del)\b[^>]*>(.*?)</\1>", RegexOptions.Singleline, 500)]
    private static partial Regex Inline();

    [GeneratedRegex("<!--.*?-->|<[^>]*>", RegexOptions.Singleline, 500)]
    private static partial Regex Tags();

    public void Dispose()
    {
        _http.Dispose();
        _gate.Dispose();
    }
}
