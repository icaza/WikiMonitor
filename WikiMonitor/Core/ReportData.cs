namespace WikiMonitor.Core;

public sealed record PageRecord(string Domain, string Title, int Changes, int Editors, int Reverts, long Net, long Churn);

public sealed record UserRecord(string Name, ActorKind Actor, int Changes, long Net);

/// <summary>Immutable copy of a session, used to write reports away from the UI thread.</summary>
public sealed class ReportData
{
    public required DateTimeOffset GeneratedAt { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public required List<string> ScopeHistory { get; init; }
    public required Counters Totals { get; init; }
    public required long Received { get; init; }
    public required long Duplicates { get; init; }
    public required int UniquePages { get; init; }
    public required int UniqueUsers { get; init; }
    public required bool Approximate { get; init; }
    public required int SeriesMinutes { get; init; }
    public required List<SeriesPoint> Series { get; init; }
    public required List<NamedCount> TopWikis { get; init; }
    public required List<NamedCount> TopLanguages { get; init; }
    public required List<NamedCount> Namespaces { get; init; }
    public required List<NamedCount> LogActions { get; init; }
    public required List<NamedCount> Words { get; init; }
    public required List<NamedCount> Histogram { get; init; }
    public required List<PageRecord> TopPages { get; init; }
    public required List<PageRecord> Contested { get; init; }
    public required List<UserRecord> TopUsers { get; init; }
    public required List<UserRecord> TopBots { get; init; }
    public required List<(ProjectKind Project, ChangeType Type, ActorKind Actor, long Value)> Flows { get; init; }
    public required List<string> HeatWikis { get; init; }
    public required long HeatFirst { get; init; }
    public required List<int[]> HeatCells { get; init; }
    public required List<Alert> Alerts { get; init; }
    public required long AlertCount { get; init; }
    public required List<ChangeEvent> LargestRemovals { get; init; }
    public required List<ChangeEvent> LargestAdditions { get; init; }
    public required List<ConnectionEntry> Connection { get; init; }
    public required List<ChangeEvent> Events { get; init; }
}
