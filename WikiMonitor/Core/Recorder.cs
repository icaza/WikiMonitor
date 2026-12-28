using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;

namespace WikiMonitor.Core;

/// <summary>
/// Continuous NDJSON recording of the raw events, written on a background task.
/// Each closed file receives a SHA-256 sidecar so it can be verified later.
/// </summary>
public sealed class Recorder : IAsyncDisposable
{
    private const long RotateBytes = 100L * 1024 * 1024;

    private readonly Channel<string> _queue = Channel.CreateBounded<string>(
        new BoundedChannelOptions(20_000) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly string _folder;
    private readonly Task _worker;
    private long _written;
    private long _dropped;

    public long Written => Interlocked.Read(ref _written);
    public long Dropped => Interlocked.Read(ref _dropped);
    public string? Error { get; private set; }

    public Recorder(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
        _worker = Task.Run(WriteLoopAsync);
    }

    public void Append(string json)
    {
        if (!_queue.Writer.TryWrite(json)) Interlocked.Increment(ref _dropped);
    }

    private async Task WriteLoopAsync()
    {
        FileStream? file = null;
        StreamWriter? writer = null;
        string path = "";
        int part = 0;
        try
        {
            await foreach (string json in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                if (writer == null || file!.Length >= RotateBytes)
                {
                    await CloseAsync(writer, path).ConfigureAwait(false);
                    path = Path.Combine(_folder, $"recentchange_{DateTime.UtcNow:yyyyMMdd_HHmmss}Z_{++part:000}.ndjson");
                    file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 64 * 1024, useAsync: true);
                    writer = new StreamWriter(file, new UTF8Encoding(false));
                }

                // NDJSON: exactly one event per line.
                await writer.WriteAsync(json.Replace('\n', ' ').Replace('\r', ' ')).ConfigureAwait(false);
                await writer.WriteAsync('\n').ConfigureAwait(false);
                Interlocked.Increment(ref _written);
                if (_queue.Reader.Count == 0) await writer.FlushAsync().ConfigureAwait(false);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Error = e.Message;
            ErrorLog.Write("Recording failed", e);
            _queue.Writer.TryComplete();
        }
        finally
        {
            try { await CloseAsync(writer, path).ConfigureAwait(false); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                ErrorLog.Write("Recording could not be closed", e);
            }
        }
    }

    private static async Task CloseAsync(StreamWriter? writer, string path)
    {
        if (writer == null) return;
        await writer.DisposeAsync().ConfigureAwait(false);
        await using FileStream stream = File.OpenRead(path);
        byte[] hash = await SHA256.HashDataAsync(stream).ConfigureAwait(false);
        await File.WriteAllTextAsync(path + ".sha256",
            $"{Convert.ToHexStringLower(hash)}  {Path.GetFileName(path)}\n").ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        _queue.Writer.TryComplete();
        await _worker.ConfigureAwait(false);
    }
}
