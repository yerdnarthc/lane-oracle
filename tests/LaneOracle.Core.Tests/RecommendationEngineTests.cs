using LaneOracle.Core.Drafting;
using LaneOracle.Core.Recommendations;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Tests;

public sealed class RecommendationEngineTests
{
    private readonly RecommendationEngine _engine = RecommendationEngine.Default;

    [Fact]
    public void EmptyBoard_RanksCandidatesByHeraldAncientWinRateDescending()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Alpha", winRate: 51.2),
            HeroFactory.Hero(2, "Bravo", winRate: 54.8),
            HeroFactory.Hero(3, "Charlie", winRate: 52.4));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot));

        Assert.Collection(
            result.Recommendations,
            first => Assert.Equal("Bravo", first.Hero.Name),
            second => Assert.Equal("Charlie", second.Hero.Name),
            third => Assert.Equal("Alpha", third.Hero.Name));

        Assert.Equal(new[] { 1, 2, 3 }, result.Recommendations.Select(recommendation => recommendation.Rank));
        Assert.Equal(3, result.CandidateCount);
        Assert.False(result.UsedRelaxation);
    }

    [Fact]
    public void EmptyBoard_CapsShortlistAtNineRecommendations()
    {
        var heroes = Enumerable.Range(1, 12)
            .Select(id => HeroFactory.Hero(id, $"Hero {id:00}", winRate: 50.0 + id))
            .ToArray();

        var result = _engine.Evaluate(new EvaluationRequest(HeroFactory.Snapshot(heroes)));

        Assert.Equal(RecommendationEngine.ShortlistLimit, result.Recommendations.Count);
        Assert.Equal(12, result.CandidateCount);
        Assert.Equal(9, result.Recommendations[^1].Rank);
        Assert.Equal("Hero 12", result.Recommendations[0].Hero.Name);
    }

    [Fact]
    public void EmptyBoard_BreaksScoreTiesDeterministicallyByName()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Zeus", winRate: 52.0),
            HeroFactory.Hero(2, "Abaddon", winRate: 52.0));

        var firstRun = _engine.Evaluate(new EvaluationRequest(snapshot));
        var secondRun = _engine.Evaluate(new EvaluationRequest(snapshot));

        Assert.Equal("Abaddon", firstRun.Recommendations[0].Hero.Name);
        Assert.Equal("Zeus", firstRun.Recommendations[1].Hero.Name);
        Assert.Equal(
            firstRun.Recommendations.Select(recommendation => recommendation.Hero.Id),
            secondRun.Recommendations.Select(recommendation => recommendation.Hero.Id));
    }

    [Fact]
    public void EmptyBoard_ProducesDeterministicPatchMetaFitCoachingNotes()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Alpha", winRate: 55.08, hook: "Resilient frontliner."));

        var recommendation = _engine.Evaluate(new EvaluationRequest(snapshot)).Recommendations[0];

        Assert.Equal(
            "Patch meta fit \u00b7 55.1% Herald\u2013Ancient win rate \u00b7 Resilient frontliner.",
            recommendation.CoachingNote);
        Assert.Equal("+5.1% WR", recommendation.WinRateDeltaLabel);
    }

    [Fact]
    public void InnateAbility_DoesNotAffectRankingScoresOrCoachingNotes()
    {
        var withoutInnate = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Alpha", winRate: 51.0),
            HeroFactory.Hero(2, "Bravo", winRate: 54.0));
        var withInnate = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Alpha", winRate: 51.0, innate: new InnateAbilityInfo
            {
                Name = "Alpha Innate",
                Icon = "assets/innates/alpha.png",
                Description = "A powerful innate.",
            }),
            HeroFactory.Hero(2, "Bravo", winRate: 54.0, innate: new InnateAbilityInfo
            {
                Name = "Bravo Innate",
                Icon = "assets/innates/bravo.png",
                Description = "Another innate.",
            }));

        var baseline = _engine.Evaluate(new EvaluationRequest(withoutInnate));
        var withInnates = _engine.Evaluate(new EvaluationRequest(withInnate));

        Assert.Equal(
            baseline.Recommendations.Select(Project),
            withInnates.Recommendations.Select(Project));

        static (int Rank, int HeroId, double Score, string Note, string Edge) Project(Recommendation recommendation) =>
            (recommendation.Rank, recommendation.Hero.Id, recommendation.Score, recommendation.CoachingNote, recommendation.WinRateDeltaLabel);
    }

    [Fact]
    public void EmptyBoard_DoesNotFilterHeroesByComplexity()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Alpha", winRate: 51.0, complexity: 1),
            HeroFactory.Hero(2, "Bravo", winRate: 54.0, complexity: 4));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot));

        Assert.Equal(2, result.CandidateCount);
        Assert.Equal(new[] { "Bravo", "Alpha" }, result.Recommendations.Select(recommendation => recommendation.Hero.Name));
    }

    [Fact]
    public void BannedHeroesOnly_StillUsesPatchMetaFitNotes()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Alpha", winRate: 51.0),
            HeroFactory.Hero(2, "Bravo", winRate: 54.0));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { BannedHeroes = new[] { 2 } },
        });

        var recommendation = Assert.Single(result.Recommendations);
        Assert.Equal("Alpha", recommendation.Hero.Name);
        Assert.StartsWith("Patch meta fit", recommendation.CoachingNote, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptySnapshot_ReturnsNoRecommendations()
    {
        var result = _engine.Evaluate(new EvaluationRequest(HeroFactory.Snapshot()));

        Assert.Empty(result.Recommendations);
        Assert.Equal(0, result.CandidateCount);
    }
}
