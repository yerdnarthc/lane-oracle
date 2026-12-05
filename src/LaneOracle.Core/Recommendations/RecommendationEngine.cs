using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Recommendations;

/// <summary>
/// The public evaluation entry point: turns a Draft Board plus active criteria into a ranked
/// shortlist of Recommendations.
/// </summary>
public sealed class RecommendationEngine
{
    public const int ShortlistLimit = 9;

    /// <summary>
    /// Penalty applied when a specific Position filter is active and the hero only flexes into it.
    /// </summary>
    public const double FlexPositionPenalty = 2.0;

    public static RecommendationEngine Default { get; } = new();

    public EvaluationResult Evaluate(EvaluationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Snapshot);
        ArgumentNullException.ThrowIfNull(request.Board);
        ArgumentNullException.ThrowIfNull(request.Criteria);

        var excluded = request.Board.UnavailableHeroIds.ToHashSet();
        var scored = new List<(HeroSnapshot Hero, double Score)>();

        foreach (var hero in request.Snapshot.Heroes)
        {
            if (excluded.Contains(hero.Id))
            {
                continue;
            }

            if (!PassesHardFilters(hero, request.Criteria))
            {
                continue;
            }

            scored.Add((hero, Score(hero, request.Criteria)));
        }

        var recommendations = scored
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Hero.Name, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Hero.Id)
            .Take(ShortlistLimit)
            .Select((candidate, index) => new Recommendation
            {
                Rank = index + 1,
                Hero = candidate.Hero,
                Score = candidate.Score,
                WinRateDeltaLabel = CoachingNoteFormatter.WinRateDeltaLabel(candidate.Hero),
                CoachingNote = CoachingNoteFormatter.For(request.Board, candidate.Hero),
            })
            .ToArray();

        return new EvaluationResult
        {
            Recommendations = recommendations,
            CandidateCount = scored.Count,
            UsedRelaxation = false,
        };
    }

    private static bool PassesHardFilters(HeroSnapshot hero, HeroCriteria criteria)
    {
        if (criteria.DesiredPosition is { } position && !hero.Positions.Supports(position))
        {
            return false;
        }

        if (criteria.DesiredAttribute is { } attribute && hero.PrimaryAttribute != attribute)
        {
            return false;
        }

        if (hero.Complexity > criteria.MaxComplexity)
        {
            return false;
        }

        if (criteria.NoMicroOnly && !hero.NoMicro)
        {
            return false;
        }

        return criteria.RequiredTraits.All(hero.Traits.Contains);
    }

    private static double Score(HeroSnapshot hero, HeroCriteria criteria)
    {
        var score = hero.Meta.WinRate;

        if (criteria.DesiredPosition is { } position && hero.Positions.SupportsOnlyAsFlex(position))
        {
            score -= FlexPositionPenalty;
        }

        return score;
    }
}
