using System.Runtime.CompilerServices;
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

    public const int DefaultShrinkageK = 200;

    public const double VsWeight = 1.5;

    public const double WithWeight = 1.0;

    public const double HardCcNeedBonus = 1.5;

    public const double FrontlineNeedBonus = 1.2;

    public const double WaveclearNeedBonus = 0.8;

    public const double SaveNeedBonus = 0.7;

    public const double MaxTeamNeedBonus = 2.5;

    public const double SignificantEdgeThreshold = 1.0;

    /// <summary>
    /// Penalty applied when a specific Position filter is active and the hero only flexes into it.
    /// </summary>
    public const double FlexPositionPenalty = 2.0;

    private static readonly (PlaystyleTrait Trait, double Bonus)[] TrackedTeamNeeds =
    [
        (PlaystyleTrait.HardCC, HardCcNeedBonus),
        (PlaystyleTrait.Frontline, FrontlineNeedBonus),
        (PlaystyleTrait.Waveclear, WaveclearNeedBonus),
        (PlaystyleTrait.Save, SaveNeedBonus),
    ];

    private static readonly ConditionalWeakTable<MatchupSnapshot, Dictionary<int, HeroMatchupLookup>> MatchupLookupCache = new();

    private static readonly Dictionary<int, HeroMatchupLookup> EmptyMatchupLookup = new();

    public static RecommendationEngine Default { get; } = new();

    public static double SmoothDelta(double rawDelta, long matches, int shrinkageK = DefaultShrinkageK)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(shrinkageK);
        return matches <= 0 ? 0.0 : rawDelta * matches / (double)(matches + shrinkageK);
    }

    public EvaluationResult Evaluate(EvaluationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Snapshot);
        ArgumentNullException.ThrowIfNull(request.Board);
        ArgumentNullException.ThrowIfNull(request.Criteria);

        var shrinkageK = request.Matchups is { ShrinkageK: > 0 } matchups
            ? matchups.ShrinkageK
            : DefaultShrinkageK;

        var heroesById = request.Snapshot.Heroes.ToDictionary(hero => hero.Id);
        var matchupsByHeroId = GetMatchupLookup(request.Matchups);
        var excluded = request.Board.UnavailableHeroIds.ToHashSet();
        var alliedPicks = request.Board.AlliedPicks.Distinct().ToArray();
        var enemyPicks = request.Board.EnemyPicks.Distinct().ToArray();
        var missingTeamNeeds = ComputeMissingTeamNeeds(alliedPicks, heroesById);

        var context = new EvaluationContext(
            request.Criteria,
            alliedPicks,
            enemyPicks,
            missingTeamNeeds,
            heroesById,
            matchupsByHeroId,
            shrinkageK);

        var scored = new List<ScoredCandidate>();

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

            scored.Add(ScoreCandidate(hero, context));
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
                WinRateDeltaLabel = CoachingNoteFormatter.EdgeBadge(
                    request.Board,
                    candidate.Hero,
                    candidate.StrongestEdge,
                    candidate.TeamNeedBonus),
                CoachingNote = CoachingNoteFormatter.For(
                    request.Board,
                    candidate.Hero,
                    candidate.StrongestEdge,
                    candidate.FilledNeeds),
            })
            .ToArray();

        return new EvaluationResult
        {
            Recommendations = recommendations,
            CandidateCount = scored.Count,
            UsedRelaxation = false,
        };
    }

    private static Dictionary<int, HeroMatchupLookup> GetMatchupLookup(MatchupSnapshot? matchups) =>
        matchups is null || matchups.Heroes.Count == 0
            ? EmptyMatchupLookup
            : MatchupLookupCache.GetValue(matchups, BuildMatchupLookup);

    private static Dictionary<int, HeroMatchupLookup> BuildMatchupLookup(MatchupSnapshot matchups)
    {
        var lookup = new Dictionary<int, HeroMatchupLookup>(matchups.Heroes.Count);
        foreach (var entry in matchups.Heroes)
        {
            var vs = new Dictionary<int, MatchupEdge>(entry.Vs.Count);
            foreach (var edge in entry.Vs)
            {
                vs[edge.OtherHeroId] = edge;
            }

            var with = new Dictionary<int, MatchupEdge>(entry.With.Count);
            foreach (var edge in entry.With)
            {
                with[edge.OtherHeroId] = edge;
            }

            lookup[entry.HeroId] = new HeroMatchupLookup(vs, with);
        }

        return lookup;
    }

    private static IReadOnlyList<(PlaystyleTrait Trait, double Bonus)> ComputeMissingTeamNeeds(
        int[] alliedPicks,
        Dictionary<int, HeroSnapshot> heroesById)
    {
        if (alliedPicks.Length == 0)
        {
            return Array.Empty<(PlaystyleTrait, double)>();
        }

        var coveredTraits = new HashSet<PlaystyleTrait>();
        foreach (var allyId in alliedPicks)
        {
            if (heroesById.TryGetValue(allyId, out var allyHero))
            {
                foreach (var trait in allyHero.Traits)
                {
                    coveredTraits.Add(trait);
                }
            }
        }

        var missing = new List<(PlaystyleTrait Trait, double Bonus)>(TrackedTeamNeeds.Length);
        foreach (var need in TrackedTeamNeeds)
        {
            if (!coveredTraits.Contains(need.Trait))
            {
                missing.Add(need);
            }
        }

        return missing;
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

    private static ScoredCandidate ScoreCandidate(HeroSnapshot hero, EvaluationContext context)
    {
        var vsSum = 0.0;
        var withSum = 0.0;
        DraftEdgeHighlight? strongestEdge = null;

        if (context.MatchupsByHeroId.TryGetValue(hero.Id, out var heroMatchups))
        {
            vsSum = AccumulateEdges(context.EnemyPicks, heroMatchups.Vs, isVs: true, context, ref strongestEdge);
            withSum = AccumulateEdges(context.AlliedPicks, heroMatchups.With, isVs: false, context, ref strongestEdge);
        }

        var filledNeeds = new List<PlaystyleTrait>();
        var rawTeamNeedBonus = 0.0;
        foreach (var (trait, bonus) in context.MissingTeamNeeds)
        {
            if (hero.Traits.Contains(trait))
            {
                filledNeeds.Add(trait);
                rawTeamNeedBonus += bonus;
            }
        }

        var teamNeedBonus = Math.Min(rawTeamNeedBonus, MaxTeamNeedBonus);
        var flexPenalty = context.Criteria.DesiredPosition is { } position && hero.Positions.SupportsOnlyAsFlex(position)
            ? FlexPositionPenalty
            : 0.0;

        var score = hero.Meta.WinRate + (VsWeight * vsSum) + (WithWeight * withSum) + teamNeedBonus - flexPenalty;

        return new ScoredCandidate(hero, score, strongestEdge, filledNeeds, teamNeedBonus);
    }

    private static double AccumulateEdges(
        int[] pickIds,
        Dictionary<int, MatchupEdge> edges,
        bool isVs,
        EvaluationContext context,
        ref DraftEdgeHighlight? strongestEdge)
    {
        var sum = 0.0;

        foreach (var otherHeroId in pickIds)
        {
            if (!edges.TryGetValue(otherHeroId, out var edge))
            {
                continue;
            }

            var smoothed = SmoothDelta(edge.RawDelta, edge.Matches, context.ShrinkageK);
            sum += smoothed;

            if (smoothed >= SignificantEdgeThreshold)
            {
                var name = context.HeroesById.TryGetValue(otherHeroId, out var other) ? other.Name : $"Hero {otherHeroId}";
                var candidateEdge = new DraftEdgeHighlight(isVs, otherHeroId, name, smoothed);
                if (IsStrongerEdge(candidateEdge, strongestEdge))
                {
                    strongestEdge = candidateEdge;
                }
            }
        }

        return sum;
    }

    private static bool IsStrongerEdge(DraftEdgeHighlight candidate, DraftEdgeHighlight? current)
    {
        if (current is not { } existing)
        {
            return true;
        }

        if (candidate.SmoothedDelta != existing.SmoothedDelta)
        {
            return candidate.SmoothedDelta > existing.SmoothedDelta;
        }

        if (candidate.IsVs != existing.IsVs)
        {
            return candidate.IsVs;
        }

        var nameCompare = StringComparer.Ordinal.Compare(candidate.OtherHeroName, existing.OtherHeroName);
        if (nameCompare != 0)
        {
            return nameCompare < 0;
        }

        return candidate.OtherHeroId < existing.OtherHeroId;
    }

    private sealed record EvaluationContext(
        HeroCriteria Criteria,
        int[] AlliedPicks,
        int[] EnemyPicks,
        IReadOnlyList<(PlaystyleTrait Trait, double Bonus)> MissingTeamNeeds,
        Dictionary<int, HeroSnapshot> HeroesById,
        Dictionary<int, HeroMatchupLookup> MatchupsByHeroId,
        int ShrinkageK);

    private sealed record HeroMatchupLookup(
        Dictionary<int, MatchupEdge> Vs,
        Dictionary<int, MatchupEdge> With);

    private sealed record ScoredCandidate(
        HeroSnapshot Hero,
        double Score,
        DraftEdgeHighlight? StrongestEdge,
        IReadOnlyList<PlaystyleTrait> FilledNeeds,
        double TeamNeedBonus);
}
