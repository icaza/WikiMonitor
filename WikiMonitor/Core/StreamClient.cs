using System.Buffers;
using System.Globalization;
using System.Net;
using System.Text;

namespace WikiMonitor.Core;

public enum StreamState { Stopped, Connecting, Live, Reconnecting }

/// <summary>
/// Server-Sent Events client for Wikimedia EventStreams: automatic reconnection with exponential
/// backoff, resumption with Last-Event-ID, idle watchdog and bounded line length.
/// </summary>
public sealed class StreamClient : IDisposable
{
    private const int MaxLineBytes = 1024 * 1024;
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan ResumeWindow = TimeSpan.FromMinutes(15);

    private readonly HttpClient _http;
    private string? _lastEventId;
    private DateTime _lastEventAt;

    public event Action<StreamState, string>? StateChanged;

    public StreamClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(15),
            PooledConnectionLifetime = TimeSpan.FromMinutes(20)
        };
        _http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", AppInfo.UserAgent);
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/event-stream");
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Cache-Control", "no-cache");
    }

    /// <summary>Forgets the resume position, so that the next run starts from "now" (or from "since").</summary>
    public void ResetPosition() => _lastEventId = null;

    public async Task RunAsync(DateTimeOffset? since, Action<string> onData, CancellationToken token)
    {
        int failures = 0;
        try
        {
            while (!token.IsCancellationRequested)
            {
                TimeSpan delay;
                StateChanged?.Invoke(failures == 0 ? StreamState.Connecting : StreamState.Reconnecting, "Connecting to Wikimedia…");
                long started = Environment.TickCount64;
                try
                {
                    TimeSpan? retryAfter = await ReadOnceAsync(since, onData, token).ConfigureAwait(false);
                    if (Environment.TickCount64 - started > 30_000) failures = 0;
                    delay = retryAfter ?? Backoff(++failures);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    delay = Backoff(++failures);
                    StateChanged?.Invoke(StreamState.Reconnecting, "No data received, reconnecting");
                }
                catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException)
                {
                    delay = Backoff(++failures);
                    StateChanged?.Invoke(StreamState.Reconnecting, "Network error: " + e.Message);
                }

                StateChanged?.Invoke(StreamState.Reconnecting,
                    string.Create(CultureInfo.InvariantCulture, $"Reconnecting in {delay.TotalSeconds:0} s"));
                await Task.Delay(delay, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal stop.
        }
        finally
        {
            StateChanged?.Invoke(StreamState.Stopped, "Stream stopped");
        }
    }

    private static TimeSpan Backoff(int failures)
    {
        double seconds = Math.Min(60, Math.Pow(2, Math.Min(failures, 6) - 1));
        return TimeSpan.FromSeconds(seconds + Random.Shared.NextDouble());
    }

    private async Task<TimeSpan?> ReadOnceAsync(DateTimeOffset? since, Action<string> onData, CancellationToken token)
    {
        bool resume = _lastEventId != null && DateTime.UtcNow - _lastEventAt < ResumeWindow;
        string url = AppInfo.StreamUrl;
        if (!resume && since is DateTimeOffset start && _lastEventId == null)
            url += "?since=" + Uri.EscapeDataString(start.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));

        using var request = new HttpRequestMessage(HttpMethod.Get, url)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionOrLower
        };
        if (resume) request.Headers.TryAddWithoutValidation("Last-Event-ID", _lastEventId);

        using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
        idle.CancelAfter(IdleTimeout);

        using HttpResponseMessage response = await _http
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, idle.Token).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            StateChanged?.Invoke(StreamState.Reconnecting, $"Server answered {(int)response.StatusCode} {response.ReasonPhrase}");
            TimeSpan? wait = response.Headers.RetryAfter?.Delta;
            if (wait == null && response.StatusCode == HttpStatusCode.TooManyRequests) wait = TimeSpan.FromSeconds(60);
            return wait is TimeSpan w ? TimeSpan.FromSeconds(Math.Clamp(w.TotalSeconds, 1, 600)) : null;
        }

        StateChanged?.Invoke(StreamState.Live, "Live");
        await using Stream stream = await response.Content.ReadAsStreamAsync(idle.Token).ConfigureAwait(false);
        await ReadEventsAsync(stream, onData, idle, token).ConfigureAwait(false);

        // The server closes long connections periodically: reconnect quickly.
        return null;
    }

    private async Task ReadEventsAsync(Stream stream, Action<string> onData, CancellationTokenSource idle, CancellationToken token)
    {
        byte[] chunk = ArrayPool<byte>.Shared.Rent(32 * 1024);
        var line = new ArrayBufferWriter<byte>(8 * 1024);
        var data = new StringBuilder();
        string? id = null;
        bool oversized = false;
        try
        {
            while (true)
            {
                idle.CancelAfter(IdleTimeout);
                int read = await stream.ReadAsync(chunk, idle.Token).ConfigureAwait(false);
                if (read == 0) return;

                int offset = 0;
                while (offset < read)
                {
                    token.ThrowIfCancellationRequested();
                    int newline = Array.IndexOf(chunk, (byte)'\n', offset, read - offset);
                    int length = (newline < 0 ? read : newline) - offset;

                    if (!oversized && line.WrittenCount + length > MaxLineBytes) oversized = true;
                    if (!oversized) line.Write(chunk.AsSpan(offset, length));
                    offset += length;
                    if (newline < 0) break;
                    offset++;

                    if (oversized)
                    {
                        // Drop the whole event rather than parsing a truncated one.
                        oversized = false;
                        line.Clear();
                        data.Clear();
                        continue;
                    }

                    ReadOnlySpan<byte> span = line.WrittenSpan;
                    if (span.Length > 0 && span[^1] == (byte)'\r') span = span[..^1];

                    if (span.IsEmpty)
                    {
                        if (data.Length > 0)
                        {
                            onData(data.ToString());
                            data.Clear();
                            if (id != null)
                            {
                                _lastEventId = id;
                                _lastEventAt = DateTime.UtcNow;
                            }
                        }
                    }
                    else if (span.StartsWith("data:"u8))
                    {
                        if (data.Length > MaxLineBytes) throw new InvalidDataException("Event too large");
                        if (data.Length > 0) data.Append('\n');
                        data.Append(Encoding.UTF8.GetString(Value(span, 5)));
                    }
                    else if (span.StartsWith("id:"u8))
                    {
                        string value = Encoding.UTF8.GetString(Value(span, 3));
                        if (value.Length < 4096 && !value.AsSpan().ContainsAny('\r', '\0')) id = value;
                    }

                    line.Clear();
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }
    }

    private static ReadOnlySpan<byte> Value(ReadOnlySpan<byte> line, int prefix)
    {
        ReadOnlySpan<byte> value = line[prefix..];
        return value.Length > 0 && value[0] == (byte)' ' ? value[1..] : value;
    }

    public void Dispose() => _http.Dispose();
}
