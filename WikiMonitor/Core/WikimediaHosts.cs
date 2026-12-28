namespace WikiMonitor.Core;

/// <summary>
/// Allow-list of Wikimedia host names. Every outgoing URL built from stream data goes through it,
/// so a malformed or hostile event can never make the application contact another server.
/// </summary>
public static class WikimediaHosts
{
    private static readonly string[] Roots =
    [
        "wikipedia.org", "wikimedia.org", "wikidata.org", "wiktionary.org", "wikisource.org",
        "wikiquote.org", "wikivoyage.org", "wikibooks.org", "wikinews.org", "wikiversity.org",
        "mediawiki.org", "wikifunctions.org"
    ];

    public static bool IsAllowed(string? host)
    {
        if (string.IsNullOrEmpty(host) || host.Length > 100 || host[0] is '.' or '-') return false;
        foreach (char c in host)
        {
            if (!(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '.' or '-')) return false;
        }

        foreach (string root in Roots)
        {
            if (host == root) return true;
            if (host.Length > root.Length && host.EndsWith(root, StringComparison.Ordinal) && host[^(root.Length + 1)] == '.')
                return true;
        }
        return false;
    }

    /// <summary>True for https URLs that point to a Wikimedia project.</summary>
    public static bool IsAllowedUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && uri.UserInfo.Length == 0
        && IsAllowed(uri.Host);
}
