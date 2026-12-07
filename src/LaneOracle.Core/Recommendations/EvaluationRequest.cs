using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Recommendations;

public sealed record EvaluationRequest(MetaSnapshot Snapshot)
{
    public MatchupSnapshot? Matchups { get; init; }

    public DraftBoard Board { get; init; } = new();

    public HeroCriteria Criteria { get; init; } = HeroCriteria.Default;

    public PersonalHeroPool HeroPool { get; init; } = PersonalHeroPool.Default;
}
