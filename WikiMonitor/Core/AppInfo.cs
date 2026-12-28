namespace WikiMonitor.Core;

/// <summary>Application-wide constants.</summary>
public static class AppInfo
{
    public const string Name = "WikiMonitor";
    public const string Version = "1.0.0";

    /// <summary>Sent on every HTTP request, as required by the Wikimedia User-Agent policy.</summary>
    public const string UserAgent = "WikiMonitor/1.0 (https://veydunet.com; contact@veydunet.com)";

    public const string StreamUrl = "https://stream.wikimedia.org/v2/stream/recentchange";

    /// <summary>Virtual origin of the embedded dashboard. It is never resolved on the network.</summary>
    public const string UiOrigin = "https://wikimonitor.example";
}
