namespace LaneOracle.Core.Snapshots;

/// <summary>
/// Herald-Ancient win rate for the current patch window.
/// </summary>
public sealed record HeroMetaStats
{
    public double WinRate { get; init; }

    public long Matches { get; init; }
}
