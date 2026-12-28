namespace WikiMonitor.Core;

/// <summary>Minimal local error log, capped in size.</summary>
public static class ErrorLog
{
    private static readonly Lock Gate = new();
    private const long MaxBytes = 2 * 1024 * 1024;

    public static string Directory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name);

    public static void Write(string context, Exception? error = null)
    {
        try
        {
            lock (Gate)
            {
                System.IO.Directory.CreateDirectory(Directory);
                string path = Path.Combine(Directory, "errors.log");
                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                    File.Move(path, path + ".old", overwrite: true);
                File.AppendAllText(path, $"{DateTimeOffset.UtcNow:O} {context} {error}{Environment.NewLine}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Logging must never crash the application.
        }
    }
}
