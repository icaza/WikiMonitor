namespace WikiMonitor.Core;

public sealed class Counters
{
    public long Events { get; set; }
    public long Edits { get; set; }
    public long NewPages { get; set; }
    public long LogActions { get; set; }
    public long Categorizations { get; set; }
    public long BytesAdded { get; set; }
    public long BytesRemoved { get; set; }
    public long Humans { get; set; }
    public long Bots { get; set; }
    public long Temporary { get; set; }
    public long Anonymous { get; set; }
    public long Minor { get; set; }
    public long Reverts { get; set; }

    public Counters Clone() => (Counters)MemberwiseClone();
}

/// <summary>One time slot of the activity series.</summary>
public struct Bucket
{
    public long Key;
    public int Edit, New, Log, Categorize;
    public long Added, Removed;
}

public sealed record SeriesPoint(long Time, int Edit, int New, int Log, int Categorize, long Added, long Removed);

/// <summary>Fixed-size ring of time buckets: constant memory whatever the session length.</summary>
public sealed class TimeSeries(int resolutionSeconds, int capacity)
{
    private readonly Bucket[] _buckets = new Bucket[capacity];

    public int Resolution => resolutionSeconds;
    public long Latest { get; private set; }

    public void Add(ChangeEvent c)
    {
        long key = c.Timestamp / resolutionSeconds;
        if (key <= 0) return;
        ref Bucket b = ref _buckets[key % capacity];
        if (b.Key != key)
        {
            if (b.Key > key) return; // older than the window
            b = new Bucket { Key = key };
        }

        switch (c.Type)
        {
            case ChangeType.Edit: b.Edit++; break;
            case ChangeType.New: b.New++; break;
            case ChangeType.Log: b.Log++; break;
            case ChangeType.Categorize: b.Categorize++; break;
        }

        int delta = c.Delta;
        if (delta > 0) b.Added += delta; else b.Removed += -(long)delta;
        if (key > Latest) Latest = key;
    }

    /// <summary>
    /// Returns <paramref name="points"/> aggregated slots of <paramref name="group"/> buckets each,
    /// ending at <paramref name="endKey"/>.
    /// </summary>
    public List<SeriesPoint> Read(long endKey, int points, int group)
    {
        var result = new List<SeriesPoint>(points);
        long end = endKey / group * group + group - 1;
        long start = end - (long)points * group + 1;

        for (long first = start; first <= end; first += group)
        {
            int edit = 0, created = 0, log = 0, cat = 0;
            long added = 0, removed = 0;
            for (long key = first; key < first + group; key++)
            {
                if (key <= 0) continue;
                Bucket b = _buckets[key % capacity];
                if (b.Key != key) continue;
                edit += b.Edit; created += b.New; log += b.Log; cat += b.Categorize;
                added += b.Added; removed += b.Removed;
            }
            result.Add(new SeriesPoint(first * resolutionSeconds, edit, created, log, cat, added, removed));
        }
        return result;
    }
}

public sealed class PageStat
{
    public required string Wiki { get; init; }
    public required string Domain { get; init; }
    public required string Title { get; init; }
    public int Namespace { get; init; }
    public int Changes;
    public int Reverts;
    public long Net;
    public long Churn;
    public long LastTime;
    public long LastSeq;
    public readonly HashSet<string> Editors = new(StringComparer.Ordinal);
}

public sealed class UserStat
{
    public required string Name { get; init; }
    public ActorKind Actor { get; set; }
    public int Changes;
    public long Net;
    public long LastTime;
    public long LastSeq;
}

public sealed record NamedCount(string Name, long Value);

/// <summary>Running aggregates of the session. Not thread-safe: <see cref="MonitorSession"/> owns the lock.</summary>
public sealed class StatsEngine
{
    private const int MaxTracked = 60_000;
    private const int MaxEditorsPerPage = 100;
    private const int HeatmapMinutes = 30;

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "for", "with", "from", "this", "that", "was", "are", "not", "but", "has", "have", "see", "use",
        "les", "des", "une", "pour", "dans", "sur", "avec", "par", "aux", "der", "die", "und", "den", "von", "mit",
        "que", "los", "las", "del", "por", "con", "una", "para", "das", "non", "della", "http", "https", "www", "com",
        "org", "wiki", "wikipedia", "user", "talk", "special", "contributions", "category", "file", "page", "revision"
    };

    private readonly Dictionary<string, PageStat> _pages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, UserStat> _users = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _wikis = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _languages = new(StringComparer.Ordinal);
    private readonly Dictionary<int, long> _namespaces = [];
    private readonly Dictionary<string, long> _logActions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _words = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(ProjectKind, ChangeType, ActorKind), long> _flows = [];
    private readonly SortedDictionary<long, Dictionary<string, int>> _heat = [];

    public Counters Totals { get; } = new();
    public long[] SizeHistogram { get; } = new long[9];

    public static readonly string[] SizeLabels =
        ["< -10k", "-10k to -1k", "-1k to -100", "-100 to -1", "0", "1 to 100", "100 to 1k", "1k to 10k", "> 10k"];

    /// <summary>One-second resolution, last hour (live charts).</summary>
    public TimeSeries Seconds { get; } = new(1, 3600);

    /// <summary>One-minute resolution, last 24 hours (reports).</summary>
    public TimeSeries Minutes { get; } = new(60, 1440);

    public int UniquePages => _pages.Count;
    public int UniqueUsers => _users.Count;

    /// <summary>Time of the oldest change counted (earlier than the session start after a history replay).</summary>
    public long FirstTime { get; private set; } = long.MaxValue;

    /// <summary>True once old entries were discarded: unique counts and tops become approximations.</summary>
    public bool Pruned { get; private set; }

    public void Add(ChangeEvent c)
    {
        Counters t = Totals;
        t.Events++;
        switch (c.Type)
        {
            case ChangeType.Edit: t.Edits++; break;
            case ChangeType.New: t.NewPages++; break;
            case ChangeType.Log: t.LogActions++; break;
            case ChangeType.Categorize: t.Categorizations++; break;
        }
        switch (c.Actor)
        {
            case ActorKind.Human: t.Humans++; break;
            case ActorKind.Bot: t.Bots++; break;
            case ActorKind.Temporary: t.Temporary++; break;
            case ActorKind.Anonymous: t.Anonymous++; break;
        }
        if (c.Minor) t.Minor++;
        if (c.IsRevert) t.Reverts++;

        int delta = c.Delta;
        if (delta > 0) t.BytesAdded += delta; else t.BytesRemoved += -(long)delta;
        if (c.HasSize) SizeHistogram[SizeBucket(delta)]++;

        Seconds.Add(c);
        Minutes.Add(c);
        if (c.Timestamp < FirstTime) FirstTime = c.Timestamp;

        Increment(_wikis, c.Domain);
        if (c.Language.Length > 0) Increment(_languages, c.Language);
        _namespaces[c.Namespace] = _namespaces.GetValueOrDefault(c.Namespace) + 1;
        _flows[(c.Project, c.Type, c.Actor)] = _flows.GetValueOrDefault((c.Project, c.Type, c.Actor)) + 1;
        AddHeat(c);

        if (c.Type == ChangeType.Log)
        {
            Increment(_logActions, c.LogType + "/" + c.LogAction);
        }
        else if (c.Type is ChangeType.Edit or ChangeType.New)
        {
            AddPage(c, delta);
            if (c.Actor != ActorKind.Bot) AddWords(c.Comment);
        }

        if (c.User.Length > 0) AddUser(c, delta);
    }

    private void AddPage(ChangeEvent c, int delta)
    {
        string key = c.PageKey;
        if (!_pages.TryGetValue(key, out PageStat? page))
        {
            if (_pages.Count >= MaxTracked) Prune(_pages, p => p.LastTime);
            page = new PageStat { Wiki = c.Wiki, Domain = c.Domain, Title = c.Title, Namespace = c.Namespace };
            _pages.Add(key, page);
        }
        page.Changes++;
        if (c.IsRevert) page.Reverts++;
        page.Net += delta;
        page.Churn += Math.Abs((long)delta);
        page.LastTime = c.Timestamp;
        page.LastSeq = c.Seq;
        if (page.Editors.Count < MaxEditorsPerPage) page.Editors.Add(c.User);
    }

    private void AddUser(ChangeEvent c, int delta)
    {
        if (!_users.TryGetValue(c.User, out UserStat? user))
        {
            if (_users.Count >= MaxTracked) Prune(_users, u => u.LastTime);
            user = new UserStat { Name = c.User, Actor = c.Actor };
            _users.Add(c.User, user);
        }
        user.Actor = c.Actor;
        user.Changes++;
        user.Net += delta;
        user.LastTime = c.Timestamp;
        user.LastSeq = c.Seq;
    }

    private void Prune<T>(Dictionary<string, T> map, Func<T, long> lastTime)
    {
        foreach (string key in map.OrderBy(p => lastTime(p.Value)).Take(map.Count / 4).Select(p => p.Key).ToList())
            map.Remove(key);
        Pruned = true;
    }

    private void AddWords(string comment)
    {
        if (comment.Length == 0) return;
        ReadOnlySpan<char> text = comment;

        // Skip the automatic "/* Section */" prefix.
        int end = comment.IndexOf("*/", StringComparison.Ordinal);
        if (comment.StartsWith("/*", StringComparison.Ordinal) && end > 0) text = text[(end + 2)..];

        int start = -1;
        for (int i = 0; i <= text.Length; i++)
        {
            bool letter = i < text.Length && char.IsLetter(text[i]);
            if (letter) { if (start < 0) start = i; continue; }
            if (start >= 0)
            {
                int length = i - start;
                if (length is >= 3 and <= 24)
                {
                    string word = text.Slice(start, length).ToString().ToLowerInvariant();
                    if (!StopWords.Contains(word)) Increment(_words, word);
                }
                start = -1;
            }
        }

        if (_words.Count > 30_000)
        {
            foreach (string key in _words.Where(p => p.Value < 3).Select(p => p.Key).ToList()) _words.Remove(key);
        }
    }

    private void AddHeat(ChangeEvent c)
    {
        long minute = c.Timestamp / 60;
        if (_heat.Count > 0 && minute <= _heat.Keys.Last() - HeatmapMinutes) return;
        if (!_heat.TryGetValue(minute, out Dictionary<string, int>? row))
        {
            row = new Dictionary<string, int>(StringComparer.Ordinal);
            _heat.Add(minute, row);
            long oldest = _heat.Keys.Last() - HeatmapMinutes;
            while (_heat.Keys.First() <= oldest) _heat.Remove(_heat.Keys.First());
        }
        row[c.Domain] = row.GetValueOrDefault(c.Domain) + 1;
    }

    public static int SizeBucket(int d) => d switch
    {
        < -10_000 => 0,
        < -1_000 => 1,
        < -100 => 2,
        < 0 => 3,
        0 => 4,
        <= 100 => 5,
        <= 1_000 => 6,
        <= 10_000 => 7,
        _ => 8
    };

    private static void Increment(Dictionary<string, long> map, string key) => map[key] = map.GetValueOrDefault(key) + 1;

    /// <summary>Returns the <paramref name="n"/> highest scoring items without sorting the whole collection.</summary>
    public static List<T> Top<T>(IEnumerable<T> source, int n, Func<T, long> score)
    {
        var heap = new PriorityQueue<T, long>(n + 1);
        foreach (T item in source)
        {
            long s = score(item);
            if (heap.Count < n) heap.Enqueue(item, s);
            else if (heap.TryPeek(out _, out long min) && s > min) heap.EnqueueDequeue(item, s);
        }
        var result = new List<T>(heap.Count);
        while (heap.Count > 0) result.Add(heap.Dequeue());
        result.Reverse();
        return result;
    }

    private static List<NamedCount> TopCounts(Dictionary<string, long> map, int n) =>
        Top(map, n, p => p.Value).Select(p => new NamedCount(p.Key, p.Value)).ToList();

    public List<NamedCount> TopWikis(int n) => TopCounts(_wikis, n);
    public List<NamedCount> TopLanguages(int n) => TopCounts(_languages, n);
    public List<NamedCount> TopLogActions(int n) => TopCounts(_logActions, n);
    public List<NamedCount> TopWords(int n) => TopCounts(_words, n);

    public List<NamedCount> TopNamespaces(int n) =>
        Top(_namespaces, n, p => p.Value).Select(p => new NamedCount(NamespaceName(p.Key), p.Value)).ToList();

    public List<PageStat> TopPages(int n) => Top(_pages.Values, n, p => p.Changes);
    public List<PageStat> TopContested(int n) => Top(_pages.Values.Where(p => p.Reverts > 0), n, p => p.Reverts);
    public List<PageStat> TopByEditors(int n) => Top(_pages.Values.Where(p => p.Editors.Count > 1), n, p => p.Editors.Count);
    public List<PageStat> TopByChurn(int n) => Top(_pages.Values.Where(p => p.Churn > 0), n, p => p.Churn);

    public List<UserStat> TopUsers(int n, bool bots) =>
        Top(_users.Values.Where(u => u.Actor == ActorKind.Bot == bots), n, u => u.Changes);

    public List<(ProjectKind Project, ChangeType Type, ActorKind Actor, long Value)> Flows() =>
        _flows.Select(p => (p.Key.Item1, p.Key.Item2, p.Key.Item3, p.Value)).ToList();

    /// <summary>Activity per wiki (rows) and per minute (columns) over the last half hour.</summary>
    public (List<string> Wikis, long FirstMinute, int Minutes, List<int[]> Cells) Heatmap(int rows)
    {
        if (_heat.Count == 0) return ([], 0, HeatmapMinutes, []);
        long last = _heat.Keys.Last();
        long first = last - HeatmapMinutes + 1;

        var totals = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (Dictionary<string, int> row in _heat.Values)
            foreach ((string wiki, int count) in row)
                totals[wiki] = totals.GetValueOrDefault(wiki) + count;

        List<string> wikis = TopCounts(totals, rows).Select(x => x.Name).ToList();
        var cells = new List<int[]>(wikis.Count);
        foreach (string wiki in wikis)
        {
            var line = new int[HeatmapMinutes];
            foreach ((long minute, Dictionary<string, int> row) in _heat)
                if (minute >= first) line[minute - first] = row.GetValueOrDefault(wiki);
            cells.Add(line);
        }
        return (wikis, first * 60, HeatmapMinutes, cells);
    }

    public static string NamespaceName(int ns) => ns switch
    {
        -2 => "Media",
        -1 => "Special",
        0 => "Article",
        1 => "Talk",
        2 => "User",
        3 => "User talk",
        4 => "Project",
        5 => "Project talk",
        6 => "File",
        7 => "File talk",
        8 => "MediaWiki",
        9 => "MediaWiki talk",
        10 => "Template",
        11 => "Template talk",
        12 => "Help",
        13 => "Help talk",
        14 => "Category",
        15 => "Category talk",
        100 => "Portal",
        118 => "Draft",
        146 => "Lexeme",
        828 => "Module",
        _ => "NS " + ns
    };
}
