using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Recommendations;

public sealed record PositionOverlapWarning(
    Position Position,
    IReadOnlyList<HeroSnapshot> OverlappingAllies);

public sealed record EvaluationResult
{
    public IReadOnlyList<Recommendation> Recommendations { get; init; } = Array.Empty<Recommendation>();

    public int CandidateCount { get; init; }

    public bool UsedRelaxation { get; init; }

    public IReadOnlyList<string> RelaxedFilters { get; init; } = Array.Empty<string>();

    public PositionOverlapWarning? PositionOverlap { get; init; }
}
