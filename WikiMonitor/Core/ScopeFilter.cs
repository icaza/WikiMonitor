using System.Text.RegularExpressions;

namespace WikiMonitor.Core;

/// <summary>Immutable, pre-compiled version of the scope and watchlist settings.</summary>
public sealed class ScopeFilter
{
    private readonly MonitorSettings _s;
    private readonly HashSet<ProjectKind> _projects;
    private readonly HashSet<string> _languages;
    private readonly HashSet<string> _watchPages;
    private readonly HashSet<string> _watchUsers;
    private readonly Regex? _regex;

    /// <summary>Set when the keyword pattern is invalid. The keyword is then matched literally.</summary>
    public string? KeywordError { get; }

    public ScopeFilter(MonitorSettings settings)
    {
        _s = settings;
        _projects = [.. settings.Projects];
        _languages = new HashSet<string>(
            settings.Languages.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);
        _watchPages = new HashSet<string>(settings.WatchPages, StringComparer.OrdinalIgnoreCase);
        _watchUsers = new HashSet<string>(settings.WatchUsers, StringComparer.OrdinalIgnoreCase);

        if (settings.KeywordIsRegex && settings.Keyword.Length > 0)
        {
            try
            {
                // NonBacktracking guarantees linear time, so a user pattern cannot freeze the stream.
                _regex = new Regex(settings.Keyword,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking,
                    TimeSpan.FromMilliseconds(100));
            }
            catch (Exception e) when (e is ArgumentException or NotSupportedException)
            {
                KeywordError = e.Message;
            }
        }
    }

    public bool IsWatchedPage(ChangeEvent c) =>
        _watchPages.Count > 0 && (_watchPages.Contains(c.Title) || _watchPages.Contains(c.PageKey));

    public bool IsWatchedUser(ChangeEvent c) => _watchUsers.Count > 0 && _watchUsers.Contains(c.User);

    public bool Matches(ChangeEvent c)
    {
        if (!_projects.Contains(c.Project)) return false;
        if (_languages.Count > 0 && c.Language.Length > 0 && !_languages.Contains(c.Language)) return false;

        bool typeOk = c.Type switch
        {
            ChangeType.Edit => _s.IncludeEdits,
            ChangeType.New => _s.IncludeNewPages,
            ChangeType.Log => _s.IncludeLogActions,
            ChangeType.Categorize => _s.IncludeCategorize,
            _ => false
        };
        if (!typeOk) return false;

        bool actorOk = c.Actor switch
        {
            ActorKind.Human => _s.IncludeHumans,
            ActorKind.Bot => _s.IncludeBots,
            _ => _s.IncludeUnregistered
        };
        if (!actorOk) return false;

        if (_s.ExcludeMinor && c.Minor) return false;
        if (_s.MinDelta > 0 && Math.Abs((long)c.Delta) < _s.MinDelta) return false;
        if (!NamespaceMatches(c.Namespace)) return false;

        if (_s.Keyword.Length == 0) return true;
        if (_regex != null)
        {
            try { return _regex.IsMatch(c.Title) || _regex.IsMatch(c.User) || _regex.IsMatch(c.Comment); }
            catch (RegexMatchTimeoutException) { return false; }
        }
        return c.Title.Contains(_s.Keyword, StringComparison.OrdinalIgnoreCase)
            || c.User.Contains(_s.Keyword, StringComparison.OrdinalIgnoreCase)
            || c.Comment.Contains(_s.Keyword, StringComparison.OrdinalIgnoreCase);
    }

    private bool NamespaceMatches(int ns) => _s.Namespace switch
    {
        NamespaceScope.Articles => ns == 0,
        NamespaceScope.Talk => ns > 0 && ns % 2 == 1,
        NamespaceScope.User => ns is 2 or 3,
        NamespaceScope.ProjectPages => ns is 4 or 5,
        NamespaceScope.Files => ns is 6 or 7,
        NamespaceScope.Templates => ns is 10 or 11,
        NamespaceScope.Categories => ns is 14 or 15,
        _ => true
    };

    public string Describe()
    {
        var parts = new List<string>
        {
            "projects: " + (_projects.Count == Enum.GetValues<ProjectKind>().Length ? "all" : string.Join(", ", _projects.Order())),
            "languages: " + (_languages.Count == 0 ? "all" : string.Join(", ", _languages.Order()))
        };

        var types = new List<string>();
        if (_s.IncludeEdits) types.Add("edits");
        if (_s.IncludeNewPages) types.Add("new pages");
        if (_s.IncludeLogActions) types.Add("log actions");
        if (_s.IncludeCategorize) types.Add("categorization");
        parts.Add("types: " + string.Join(", ", types));

        var actors = new List<string>();
        if (_s.IncludeHumans) actors.Add("registered users");
        if (_s.IncludeUnregistered) actors.Add("temporary/anonymous");
        if (_s.IncludeBots) actors.Add("bots");
        parts.Add("actors: " + string.Join(", ", actors));

        parts.Add("namespace: " + _s.Namespace);
        if (_s.ExcludeMinor) parts.Add("minor edits excluded");
        if (_s.MinDelta > 0) parts.Add($"minimum size change: {_s.MinDelta} bytes");
        if (_s.Keyword.Length > 0) parts.Add((_regex != null ? "regex: " : "keyword: ") + _s.Keyword);
        return string.Join("; ", parts);
    }
}
