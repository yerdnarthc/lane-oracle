using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Recommendations;

/// <summary>
/// A ranked Candidate Hero with the one-line Coaching Note shown in the UI.
/// </summary>
public sealed record Recommendation
{
    public int Rank { get; init; }

    public HeroSnapshot Hero { get; init; } = new();

    public double Score { get; init; }

    public string EdgeLabel { get; init; } = string.Empty;

    public string CoachingNote { get; init; } = string.Empty;
}
