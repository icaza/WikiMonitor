using System.Text.Json;
using System.Text.Json.Serialization;

namespace WikiMonitor.Core;

public enum NamespaceScope { All, Articles, Talk, User, ProjectPages, Files, Templates, Categories }

/// <summary>User preferences, persisted as JSON under %LOCALAPPDATA%\WikiMonitor.</summary>
public sealed class MonitorSettings
{
    public List<ProjectKind> Projects { get; set; } = [ProjectKind.Wikipedia];
    public string Languages { get; set; } = "";
    public bool IncludeEdits { get; set; } = true;
    public bool IncludeNewPages { get; set; } = true;
    public bool IncludeLogActions { get; set; } = true;
    public bool IncludeCategorize { get; set; }
    public bool IncludeHumans { get; set; } = true;
    public bool IncludeUnregistered { get; set; } = true;
    public bool IncludeBots { get; set; } = true;
    public bool ExcludeMinor { get; set; }
    public NamespaceScope Namespace { get; set; } = NamespaceScope.All;
    public int MinDelta { get; set; }
    public string Keyword { get; set; } = "";
    public bool KeywordIsRegex { get; set; }

    public List<string> WatchPages { get; set; } = [];
    public List<string> WatchUsers { get; set; } = [];

    public int LargeRemovalBytes { get; set; } = 3000;
    public int LargeAdditionBytes { get; set; } = 20000;
    public int EditWarReverts { get; set; } = 3;
    public int TrendingEditors { get; set; } = 5;
    public int RapidEditsPerMinute { get; set; } = 20;

    public bool Notifications { get; set; } = true;
    public int AutoReportMinutes { get; set; }
    public int BackfillMinutes { get; set; }
    public bool MinimizeToTray { get; set; }

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static MonitorSettings Load(string path)
    {
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length < 1_000_000)
            {
                var settings = JsonSerializer.Deserialize<MonitorSettings>(File.ReadAllText(path), Json);
                if (settings != null) return settings.Normalize();
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            ErrorLog.Write("Settings could not be loaded", e);
        }
        return new MonitorSettings();
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, Json));
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write("Settings could not be saved", e);
        }
    }

    /// <summary>Clamps values coming from a hand-edited file.</summary>
    public MonitorSettings Normalize()
    {
        Projects ??= [ProjectKind.Wikipedia];
        Languages ??= "";
        Keyword ??= "";
        WatchPages = Clean(WatchPages);
        WatchUsers = Clean(WatchUsers);
        MinDelta = Math.Clamp(MinDelta, 0, 1_000_000);
        LargeRemovalBytes = Math.Clamp(LargeRemovalBytes, 100, 1_000_000);
        LargeAdditionBytes = Math.Clamp(LargeAdditionBytes, 100, 2_000_000);
        EditWarReverts = Math.Clamp(EditWarReverts, 2, 50);
        TrendingEditors = Math.Clamp(TrendingEditors, 2, 100);
        RapidEditsPerMinute = Math.Clamp(RapidEditsPerMinute, 5, 600);
        AutoReportMinutes = Math.Clamp(AutoReportMinutes, 0, 1440);
        BackfillMinutes = Math.Clamp(BackfillMinutes, 0, 60);
        return this;
    }

    private static List<string> Clean(List<string>? items) =>
        items?.Where(s => !string.IsNullOrWhiteSpace(s))
              .Select(s => s.Trim())
              .Distinct(StringComparer.OrdinalIgnoreCase)
              .Take(500)
              .ToList() ?? [];
}
