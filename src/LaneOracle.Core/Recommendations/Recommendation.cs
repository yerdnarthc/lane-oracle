using System.Globalization;
using LaneOracle.Core.Drafting;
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

    public string WinRateDeltaLabel { get; init; } = string.Empty;

    public string CoachingNote { get; init; } = string.Empty;

    public bool IsNearMatch { get; init; }

    public string? RelaxedFilterLabel { get; init; }

    public Position PrimaryPosition => Hero.Positions.Primary;

    public string PositionLabel => PrimaryPosition.ToDisplayName();

    public string PositionShortLabel => PrimaryPosition.ToShortName();

    public string WinRateLabel =>
        string.Create(CultureInfo.InvariantCulture, $"{Hero.Meta.WinRate:0.0}% WR");

    public string MatchCountLabel =>
        Hero.Meta.Matches.ToString("N0", CultureInfo.InvariantCulture);
}
