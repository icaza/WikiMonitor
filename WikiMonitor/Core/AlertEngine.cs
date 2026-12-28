namespace WikiMonitor.Core;

public enum Severity { Info, Low, Medium, High }

public sealed record Alert(
    long Id, long Time, Severity Severity, string Kind, string Message,
    long Seq, string Domain, string Title, string User);

/// <summary>
/// Heuristic detectors (vandalism signals, edit wars, breaking-news surges, watchlist).
/// An alert is a lead to review, not a verdict.
/// </summary>
public sealed class AlertEngine
{
    private const int EditWarWindow = 600;
    private const int TrendingWindow = 600;
    private const int Cooldown = 600;

    private readonly Dictionary<string, Queue<long>> _reverts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, long>> _editors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Queue<long>> _userRate = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _lastRaised = new(StringComparer.Ordinal);
    private long _nextId;
    private int _sinceCleanup;

    public List<Alert> Evaluate(ChangeEvent c, MonitorSettings s, ScopeFilter filter, bool inScope)
    {
        var alerts = new List<Alert>();

        if (filter.IsWatchedPage(c))
            Raise(alerts, c, Severity.High, "Watched page", $"{c.User} changed a watched page", key: null);
        if (filter.IsWatchedUser(c))
            Raise(alerts, c, Severity.High, "Watched user", $"Activity by watched user {c.User}", key: null);
        if (!inScope) return alerts;

        if (c.Type == ChangeType.Edit && c.Namespace == 0 && c.Actor != ActorKind.Bot)
        {
            int delta = c.Delta;
            if (delta <= -s.LargeRemovalBytes)
            {
                bool blanking = c.NewLength is < 150;
                Raise(alerts, c, blanking || delta <= -3L * s.LargeRemovalBytes ? Severity.High : Severity.Medium,
                    blanking ? "Possible blanking" : "Large removal", $"{-delta:N0} bytes removed by {c.User}", key: null);
            }
        }

        if (c.HasSize && c.Actor != ActorKind.Bot && c.Delta >= s.LargeAdditionBytes)
            Raise(alerts, c, Severity.Low, "Large addition", $"{c.Delta:N0} bytes added by {c.User}", key: null);

        if (c.IsRevert)
        {
            Queue<long> times = GetOrAdd(_reverts, c.PageKey);
            times.Enqueue(c.Timestamp);
            while (times.Count > 0 && times.Peek() < c.Timestamp - EditWarWindow) times.Dequeue();
            if (times.Count >= s.EditWarReverts)
                Raise(alerts, c, Severity.High, "Possible edit war",
                    $"{times.Count} reverts in {EditWarWindow / 60} minutes", "war|" + c.PageKey);
        }

        if (c.Type == ChangeType.Edit && c.Namespace == 0 && c.Actor != ActorKind.Bot)
        {
            if (!_editors.TryGetValue(c.PageKey, out Dictionary<string, long>? editors))
                _editors[c.PageKey] = editors = new Dictionary<string, long>(StringComparer.Ordinal);
            editors[c.User] = c.Timestamp;
            if (editors.Count >= s.TrendingEditors)
            {
                foreach (string old in editors.Where(p => p.Value < c.Timestamp - TrendingWindow).Select(p => p.Key).ToList())
                    editors.Remove(old);
                if (editors.Count >= s.TrendingEditors)
                    Raise(alerts, c, Severity.Medium, "Trending article",
                        $"{editors.Count} different editors in {TrendingWindow / 60} minutes", "trend|" + c.PageKey);
            }
        }

        if (c.Actor != ActorKind.Bot && c.Type is ChangeType.Edit or ChangeType.New)
        {
            Queue<long> times = GetOrAdd(_userRate, c.User);
            times.Enqueue(c.Timestamp);
            while (times.Count > 0 && times.Peek() <= c.Timestamp - 60) times.Dequeue();
            if (times.Count >= s.RapidEditsPerMinute)
                Raise(alerts, c, Severity.Medium, "Rapid editing",
                    $"{c.User}: {times.Count} changes in one minute", "rate|" + c.User);
        }

        if (++_sinceCleanup >= 5000) Cleanup(c.Timestamp);
        return alerts;
    }

    private void Raise(List<Alert> alerts, ChangeEvent c, Severity severity, string kind, string message, string? key)
    {
        if (key != null)
        {
            if (_lastRaised.TryGetValue(key, out long last) && c.Timestamp - last < Cooldown) return;
            _lastRaised[key] = c.Timestamp;
        }
        alerts.Add(new Alert(++_nextId, c.Timestamp, severity, kind, message, c.Seq, c.Domain, c.Title, c.User));
    }

    private static Queue<long> GetOrAdd(Dictionary<string, Queue<long>> map, string key)
    {
        if (!map.TryGetValue(key, out Queue<long>? queue)) map[key] = queue = new Queue<long>();
        return queue;
    }

    private void Cleanup(long now)
    {
        _sinceCleanup = 0;
        foreach (string k in _reverts.Where(p => p.Value.Count == 0 || p.Value.Last() < now - EditWarWindow).Select(p => p.Key).ToList())
            _reverts.Remove(k);
        foreach (string k in _editors.Where(p => p.Value.Values.All(t => t < now - TrendingWindow)).Select(p => p.Key).ToList())
            _editors.Remove(k);
        foreach (string k in _userRate.Where(p => p.Value.Count == 0 || p.Value.Last() < now - 60).Select(p => p.Key).ToList())
            _userRate.Remove(k);
        foreach (string k in _lastRaised.Where(p => p.Value < now - Cooldown).Select(p => p.Key).ToList())
            _lastRaised.Remove(k);
    }
}
