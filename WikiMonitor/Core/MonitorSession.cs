namespace WikiMonitor.Core;

public sealed record ConnectionEntry(DateTimeOffset Time, StreamState State, string Message);

public sealed record FeedBatch(List<ChangeEvent> Items, long Skipped);

/// <summary>
/// Owns everything collected during a session. The stream thread calls <see cref="Ingest"/>;
/// the UI thread reads snapshots. All shared state is protected by one lock.
/// </summary>
public sealed class MonitorSession
{
    public const int RetainedEvents = 20_000;
    private const int FeedQueueLimit = 150;
    private const int AlertLogLimit = 2000;
    private const int NotableLimit = 20;
    private const int DedupeLimit = 20_000;

    private readonly Lock _gate = new();
    private readonly ChangeEvent?[] _ring = new ChangeEvent?[RetainedEvents];
    private readonly Queue<ChangeEvent> _feed = new();
    private readonly Queue<Alert> _pendingAlerts = new();
    private readonly List<Alert> _alertLog = [];
    private readonly Queue<ChangeEvent> _logEvents = new();
    private readonly List<ConnectionEntry> _connection = [];
    private readonly List<string> _scopeHistory = [];
    private readonly HashSet<string> _seenIds = new(StringComparer.Ordinal);
    private readonly Queue<string> _seenOrder = new();
    private readonly PriorityQueue<ChangeEvent, int> _removals = new();
    private readonly PriorityQueue<ChangeEvent, int> _additions = new();
    private readonly long[] _rateKeys = new long[11];
    private readonly int[] _rateCounts = new int[11];

    private MonitorSettings _settings;
    private ScopeFilter _filter;
    private StatsEngine _stats = new();
    private AlertEngine _alerts = new();
    private Recorder? _recorder;
    private long _seq;
    private long _feedSkipped;
    private long _received;
    private long _duplicates;
    private long _highAlerts;
    private long _alertCount;
    private DateTimeOffset _startedAt = DateTimeOffset.UtcNow;

    public MonitorSession(MonitorSettings settings)
    {
        _settings = settings;
        _filter = new ScopeFilter(settings);
        _scopeHistory.Add(_filter.Describe());
    }

    public Recorder? Recorder
    {
        get { lock (_gate) return _recorder; }
        set { lock (_gate) _recorder = value; }
    }

    public long Received { get { lock (_gate) return _received; } }

    /// <summary>Figures shown in the status bar.</summary>
    public (double Rate, long InScope) GetStatus()
    {
        lock (_gate) return (Rate(), _stats.Totals.Events);
    }

    /// <returns>A message when the keyword pattern is invalid, otherwise null.</returns>
    public string? Apply(MonitorSettings settings)
    {
        var filter = new ScopeFilter(settings);
        lock (_gate)
        {
            _settings = settings;
            _filter = filter;
            string description = filter.Describe();
            if (_scopeHistory.Count == 0 || _scopeHistory[^1] != description)
            {
                if (_stats.Totals.Events == 0) _scopeHistory.Clear();
                if (_scopeHistory.Count < 100) _scopeHistory.Add(description);
            }
        }
        return filter.KeywordError;
    }

    public void Reset()
    {
        lock (_gate)
        {
            Array.Clear(_ring);
            _feed.Clear();
            _pendingAlerts.Clear();
            _alertLog.Clear();
            _logEvents.Clear();
            _connection.Clear();
            _removals.Clear();
            _additions.Clear();
            _scopeHistory.Clear();
            _scopeHistory.Add(_filter.Describe());
            _stats = new StatsEngine();
            _alerts = new AlertEngine();
            _received = _duplicates = _feedSkipped = _highAlerts = _alertCount = 0;
            _startedAt = DateTimeOffset.UtcNow;
            // _seq keeps growing so that stale references from the dashboard never match a new event.
        }
    }

    public void LogConnection(StreamState state, string message)
    {
        lock (_gate)
        {
            if (_connection.Count >= 500) _connection.RemoveAt(0);
            _connection.Add(new ConnectionEntry(DateTimeOffset.UtcNow, state, message));
        }
    }

    public void Ingest(string json)
    {
        // Parsing happens outside the lock.
        if (!ChangeParser.TryParse(json, out ChangeEvent change)) return;

        lock (_gate)
        {
            if (change.EventId.Length > 0)
            {
                if (!_seenIds.Add(change.EventId))
                {
                    _duplicates++;
                    return;
                }
                _seenOrder.Enqueue(change.EventId);
                if (_seenOrder.Count > DedupeLimit) _seenIds.Remove(_seenOrder.Dequeue());
            }

            _received++;
            CountRate();

            bool inScope = _filter.Matches(change);
            bool watched = _filter.IsWatchedPage(change) || _filter.IsWatchedUser(change);
            if (!inScope && !watched) return;

            change.Seq = ++_seq;
            _ring[change.Seq % RetainedEvents] = change;

            foreach (Alert alert in _alerts.Evaluate(change, _settings, _filter, inScope))
            {
                if (_alertLog.Count >= AlertLogLimit) _alertLog.RemoveAt(0);
                _alertLog.Add(alert);
                _pendingAlerts.Enqueue(alert);
                while (_pendingAlerts.Count > 100) _pendingAlerts.Dequeue();
                _alertCount++;
                if (alert.Severity == Severity.High) _highAlerts++;
            }

            if (_feed.Count >= FeedQueueLimit)
            {
                _feed.Dequeue();
                _feedSkipped++;
            }
            _feed.Enqueue(change);

            if (!inScope) return; // Watch-list match outside the scope: shown, but not counted.

            _stats.Add(change);
            _recorder?.Append(json);

            if (change.Type == ChangeType.Log)
            {
                _logEvents.Enqueue(change);
                if (_logEvents.Count > 200) _logEvents.Dequeue();
            }

            int delta = change.Delta;
            if (delta < 0) KeepLargest(_removals, change, -delta);
            else if (delta > 0) KeepLargest(_additions, change, delta);
        }
    }

    private static void KeepLargest(PriorityQueue<ChangeEvent, int> heap, ChangeEvent change, int size)
    {
        if (heap.Count < NotableLimit) heap.Enqueue(change, size);
        else if (heap.TryPeek(out _, out int smallest) && size > smallest) heap.EnqueueDequeue(change, size);
    }

    private void CountRate()
    {
        long second = Environment.TickCount64 / 1000;
        int slot = (int)(second % _rateKeys.Length);
        if (_rateKeys[slot] != second)
        {
            _rateKeys[slot] = second;
            _rateCounts[slot] = 0;
        }
        _rateCounts[slot]++;
    }

    private double Rate()
    {
        long now = Environment.TickCount64 / 1000;
        long total = 0;
        for (int i = 0; i < _rateKeys.Length; i++)
            if (_rateKeys[i] < now && _rateKeys[i] >= now - 10) total += _rateCounts[i];
        return Math.Round(total / 10.0, 1);
    }

    public FeedBatch DrainFeed()
    {
        lock (_gate)
        {
            var batch = new FeedBatch([.. _feed], _feedSkipped);
            _feed.Clear();
            _feedSkipped = 0;
            return batch;
        }
    }

    public List<Alert> DrainAlerts()
    {
        lock (_gate)
        {
            List<Alert> alerts = [.. _pendingAlerts];
            _pendingAlerts.Clear();
            return alerts;
        }
    }

    public ChangeEvent? Find(long seq)
    {
        if (seq <= 0) return null;
        lock (_gate)
        {
            ChangeEvent? change = _ring[seq % RetainedEvents];
            return change?.Seq == seq ? change : null;
        }
    }

    public bool IsWatched(ChangeEvent change)
    {
        lock (_gate) return _filter.IsWatchedPage(change) || _filter.IsWatchedUser(change);
    }

    public Dictionary<string, object?> Snapshot(string view, int rangeMinutes)
    {
        lock (_gate)
        {
            Counters t = _stats.Totals;
            var payload = new Dictionary<string, object?>
            {
                ["type"] = "tick",
                ["view"] = view,
                ["kpi"] = new
                {
                    totals = t.Clone(),
                    uniquePages = _stats.UniquePages,
                    uniqueUsers = _stats.UniqueUsers,
                    approximate = _stats.Pruned,
                    rate = Rate(),
                    received = _received,
                    alerts = _alertCount,
                    highAlerts = _highAlerts,
                    startedAt = _startedAt.ToUnixTimeSeconds(),
                    scope = _scopeHistory.Count > 0 ? _scopeHistory[^1] : ""
                }
            };

            switch (view)
            {
                case "overview":
                    payload["overview"] = Overview(Math.Clamp(rangeMinutes, 1, 60));
                    break;
                case "visual":
                    (List<string> wikis, long first, int minutes, List<int[]> cells) = _stats.Heatmap(14);
                    payload["visual"] = new
                    {
                        heatmap = new { wikis, first, minutes, cells },
                        wikis = _stats.TopWikis(40),
                        flows = _stats.Flows().Select(f => new
                        {
                            project = f.Project.ToString(),
                            type = f.Type.ToString(),
                            actor = f.Actor.ToString(),
                            value = f.Value
                        })
                    };
                    break;
                case "rankings":
                    payload["rankings"] = new
                    {
                        pages = _stats.TopPages(15).Select(PageRow),
                        contested = _stats.TopContested(10).Select(PageRow),
                        editors = _stats.TopByEditors(10).Select(PageRow),
                        churn = _stats.TopByChurn(10).Select(PageRow),
                        users = _stats.TopUsers(15, bots: false).Select(UserRow),
                        bots = _stats.TopUsers(10, bots: true).Select(UserRow),
                        languages = _stats.TopLanguages(12),
                        namespaces = _stats.TopNamespaces(10),
                        histogram = StatsEngine.SizeLabels.Select((label, i) => new NamedCount(label, _stats.SizeHistogram[i])),
                        words = _stats.TopWords(60)
                    };
                    break;
                case "logs":
                    payload["logs"] = new
                    {
                        actions = _stats.TopLogActions(20),
                        recent = _logEvents.Reverse().Take(100).Select(c => FeedRow(c, false)).ToList()
                    };
                    break;
            }
            return payload;
        }
    }

    private object Overview(int rangeMinutes)
    {
        // About 60 bars whatever the range.
        int group = rangeMinutes <= 1 ? 1 : rangeMinutes <= 5 ? 5 : rangeMinutes <= 15 ? 15 : 60;
        int points = rangeMinutes * 60 / group;
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new
        {
            step = group,
            series = _stats.Seconds.Read(now - 1, points, group),
            topWikis = _stats.TopWikis(8),
            topPages = _stats.TopPages(8).Select(PageRow)
        };
    }

    private static object PageRow(PageStat p) => new
    {
        p.Title,
        p.Domain,
        p.Changes,
        editors = p.Editors.Count,
        p.Reverts,
        p.Net,
        p.Churn,
        seq = p.LastSeq
    };

    private static object UserRow(UserStat u) => new
    {
        u.Name,
        actor = u.Actor.ToString(),
        u.Changes,
        u.Net,
        seq = u.LastSeq
    };

    public static object FeedRow(ChangeEvent c, bool watched) => new
    {
        seq = c.Seq,
        t = c.Timestamp,
        domain = c.Domain,
        type = c.Type.ToString(),
        ns = StatsEngine.NamespaceName(c.Namespace),
        title = c.Title,
        user = c.User,
        actor = c.Actor.ToString(),
        minor = c.Minor,
        hasSize = c.HasSize,
        delta = c.Delta,
        comment = c.Comment.Length > 240 ? c.Comment[..240] + "…" : c.Comment,
        revert = c.IsRevert,
        log = c.LogType.Length > 0 ? c.LogType + "/" + c.LogAction : "",
        diff = c.OldRevision.HasValue && c.NewRevision.HasValue,
        watched
    };

    /// <summary>Takes a consistent copy of the session for report generation.</summary>
    public ReportData CreateReport(bool includeEvents)
    {
        lock (_gate)
        {
            var events = new List<ChangeEvent>();
            if (includeEvents)
            {
                long first = Math.Max(1, _seq - RetainedEvents + 1);
                for (long s = first; s <= _seq; s++)
                {
                    ChangeEvent? c = _ring[s % RetainedEvents];
                    if (c?.Seq == s) events.Add(c);
                }
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long from = Math.Min(_startedAt.ToUnixTimeSeconds(), _stats.FirstTime);
            long elapsedMinutes = Math.Clamp(now / 60 - from / 60 + 1, 1, 1440);
            int group = (int)Math.Max(1, (elapsedMinutes + 89) / 90);
            int points = (int)Math.Max(1, (elapsedMinutes + group - 1) / group);

            (List<string> wikis, long first30, int minutes, List<int[]> cells) = _stats.Heatmap(12);

            return new ReportData
            {
                GeneratedAt = DateTimeOffset.UtcNow,
                StartedAt = _startedAt,
                ScopeHistory = [.. _scopeHistory],
                Totals = _stats.Totals.Clone(),
                Received = _received,
                Duplicates = _duplicates,
                UniquePages = _stats.UniquePages,
                UniqueUsers = _stats.UniqueUsers,
                Approximate = _stats.Pruned,
                SeriesMinutes = group,
                Series = _stats.Minutes.Read(now / 60, points, group),
                TopWikis = _stats.TopWikis(20),
                TopLanguages = _stats.TopLanguages(15),
                Namespaces = _stats.TopNamespaces(12),
                LogActions = _stats.TopLogActions(20),
                Words = _stats.TopWords(40),
                Histogram = StatsEngine.SizeLabels.Select((label, i) => new NamedCount(label, _stats.SizeHistogram[i])).ToList(),
                TopPages = _stats.TopPages(25).Select(Copy).ToList(),
                Contested = _stats.TopContested(15).Select(Copy).ToList(),
                TopUsers = _stats.TopUsers(25, bots: false).Select(Copy).ToList(),
                TopBots = _stats.TopUsers(15, bots: true).Select(Copy).ToList(),
                Flows = _stats.Flows(),
                HeatWikis = wikis,
                HeatFirst = first30,
                HeatCells = cells,
                Alerts = [.. _alertLog],
                AlertCount = _alertCount,
                LargestRemovals = _removals.UnorderedItems.OrderByDescending(i => i.Priority).Select(i => i.Element).ToList(),
                LargestAdditions = _additions.UnorderedItems.OrderByDescending(i => i.Priority).Select(i => i.Element).ToList(),
                Connection = [.. _connection],
                Events = events
            };
        }
    }

    private static PageRecord Copy(PageStat p) =>
        new(p.Domain, p.Title, p.Changes, p.Editors.Count, p.Reverts, p.Net, p.Churn);

    private static UserRecord Copy(UserStat u) => new(u.Name, u.Actor, u.Changes, u.Net);
}
