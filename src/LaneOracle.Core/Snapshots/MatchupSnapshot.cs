namespace LaneOracle.Core.Snapshots;

/// <summary>
/// Precomputed pairwise counter (vs) and synergy (with) win-rate deltas smoothed via empirical Bayes shrinkage.
/// </summary>
public sealed record MatchupSnapshot
{
    public int SchemaVersion { get; init; } = 1;

    public string Patch { get; init; } = string.Empty;

    public string StatsWindow { get; init; } = string.Empty;

    public long SampleSize { get; init; }

    public DateTimeOffset GeneratedAt { get; init; }

    public int ShrinkageK { get; init; } = 200;

    public IReadOnlyList<HeroMatchupEntry> Heroes { get; init; } = Array.Empty<HeroMatchupEntry>();
}

/// <summary>
/// Pairwise counter and synergy edges for a single hero.
/// </summary>
public sealed record HeroMatchupEntry
{
    public int HeroId { get; init; }

    public IReadOnlyList<MatchupEdge> Vs { get; init; } = Array.Empty<MatchupEdge>();

    public IReadOnlyList<MatchupEdge> With { get; init; } = Array.Empty<MatchupEdge>();
}

/// <summary>
/// One baseline-adjusted pairwise edge against an enemy or alongside an ally.
/// </summary>
public sealed record MatchupEdge
{
    public int OtherHeroId { get; init; }

    public long Matches { get; init; }

    public long Wins { get; init; }

    public double RawDelta { get; init; }

    public double SmoothedDelta { get; init; }
}
