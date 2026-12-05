namespace LaneOracle.Core.Recommendations;

public sealed record EvaluationResult
{
    public IReadOnlyList<Recommendation> Recommendations { get; init; } = Array.Empty<Recommendation>();

    public int CandidateCount { get; init; }

    public bool UsedRelaxation { get; init; }
}
