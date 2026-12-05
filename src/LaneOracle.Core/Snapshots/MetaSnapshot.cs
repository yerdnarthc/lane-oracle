namespace LaneOracle.Core.Snapshots;

/// <summary>
/// The checked-in static payload the SPA loads at startup. No runtime API calls are made.
/// </summary>
public sealed record MetaSnapshot
{
    public int SchemaVersion { get; init; }

    public string Patch { get; init; } = string.Empty;

    public string StatsWindow { get; init; } = string.Empty;

    public long SampleSize { get; init; }

    public DateTimeOffset GeneratedAt { get; init; }

    public string Source { get; init; } = string.Empty;

    public IReadOnlyList<HeroSnapshot> Heroes { get; init; } = Array.Empty<HeroSnapshot>();
}
