namespace WikiMonitor.Core;

public enum ChangeType : byte { Edit, New, Log, Categorize, Other }

public enum ActorKind : byte { Human, Bot, Temporary, Anonymous }

public enum ProjectKind : byte
{
    Wikipedia, Commons, Wikidata, Wiktionary, Wikisource, Wikiquote,
    Wikivoyage, Wikibooks, Wikinews, Wikiversity, Other
}

/// <summary>One entry of the mediawiki.recentchange stream, reduced to what the application uses.</summary>
public sealed class ChangeEvent
{
    public long Seq { get; set; }
    public long Timestamp { get; init; }
    public string Domain { get; init; } = "";
    public string Wiki { get; init; } = "";
    public ProjectKind Project { get; init; }
    public string Language { get; init; } = "";
    public ChangeType Type { get; init; }
    public int Namespace { get; init; }
    public string Title { get; init; } = "";
    public string User { get; init; } = "";
    public ActorKind Actor { get; init; }
    public bool Minor { get; init; }
    public bool Patrolled { get; init; }
    public int? OldLength { get; init; }
    public int? NewLength { get; init; }
    public long? OldRevision { get; init; }
    public long? NewRevision { get; init; }
    public string Comment { get; init; } = "";
    public string LogType { get; init; } = "";
    public string LogAction { get; init; } = "";
    public bool IsRevert { get; init; }
    public string EventId { get; init; } = "";

    public bool HasSize => Type is ChangeType.Edit or ChangeType.New && NewLength.HasValue;

    /// <summary>Byte difference made by an edit or a page creation; 0 for other event types.</summary>
    public int Delta => HasSize ? NewLength!.Value - (OldLength ?? 0) : 0;

    public string PageKey => Wiki + "|" + Title;

    public string? PageUrl =>
        WikimediaHosts.IsAllowed(Domain) && Title.Length > 0
            ? $"https://{Domain}/wiki/{EscapeTitle(Title)}"
            : null;

    public string? UserUrl =>
        WikimediaHosts.IsAllowed(Domain) && User.Length > 0
            ? $"https://{Domain}/wiki/Special:Contributions/{EscapeTitle(User)}"
            : null;

    public string? DiffUrl
    {
        get
        {
            if (!WikimediaHosts.IsAllowed(Domain) || NewRevision is not long rev) return null;
            return OldRevision is long old
                ? $"https://{Domain}/w/index.php?diff={rev}&oldid={old}"
                : $"https://{Domain}/w/index.php?oldid={rev}";
        }
    }

    private static string EscapeTitle(string title) =>
        Uri.EscapeDataString(title.Replace(' ', '_'))
           .Replace("%2F", "/", StringComparison.Ordinal)
           .Replace("%3A", ":", StringComparison.Ordinal);
}
