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

    [Fact]
    public void SmoothDelta_AppliesEmpiricalBayesShrinkageWithK200()
    {
        Assert.Equal(2.0, RecommendationEngine.SmoothDelta(4.0, matches: 200), precision: 6);
        Assert.Equal(1.0, RecommendationEngine.SmoothDelta(5.0, matches: 50), precision: 6);
        Assert.Equal(0.0, RecommendationEngine.SmoothDelta(10.0, matches: 0), precision: 6);
        Assert.Equal(-1.5, RecommendationEngine.SmoothDelta(-3.0, matches: 200), precision: 6);
    }

    [Fact]
    public void LiveDraft_AppliesExactVsWithAndMissingTeamNeedWeights()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Enemy Carry", winRate: 50.0),
            HeroFactory.Hero(2, "Allied Support", winRate: 50.0, traits: new[] { PlaystyleTrait.Save }),
            HeroFactory.Hero(
                3,
                "Candidate",
                winRate: 51.0,
                traits: new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Waveclear, PlaystyleTrait.Save }));

        var matchups = new MatchupSnapshot
        {
            ShrinkageK = 200,
            Heroes = new[]
            {
                new HeroMatchupEntry
                {
                    HeroId = 3,
                    Vs = new[]
                    {
                        new MatchupEdge { OtherHeroId = 1, Matches = 200, RawDelta = 4.0 }, // smoothed = +2.0 -> 1.5x = +3.0
                    },
                    With = new[]
                    {
                        new MatchupEdge { OtherHeroId = 2, Matches = 600, RawDelta = 2.0 }, // smoothed = +1.5 -> 1.0x = +1.5
                    },
                },
            },
        };

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Matchups = matchups,
            Board = new DraftBoard
            {
                AlliedPicks = new[] { 2 },
                EnemyPicks = new[] { 1 },
            },
        });

        var candidate = Assert.Single(result.Recommendations);
        Assert.Equal("Candidate", candidate.Hero.Name);
        // 51.0 base + 1.5 * 2.0 (vs) + 1.0 * 1.5 (with) + 1.5 (HardCC) + 0.8 (Waveclear) = 57.8 (Save already covered by ally)
        Assert.Equal(57.8, candidate.Score, precision: 6);
    }

    [Fact]
    public void MissingTeamNeedBonus_CapsAtTwoPointFiveAndRequiresAtLeastOneAlly()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Enemy", winRate: 50.0),
            HeroFactory.Hero(2, "Ally No Needs", winRate: 50.0, traits: new[] { PlaystyleTrait.Escape }),
            HeroFactory.Hero(
                3,
                "All Needs Hero",
                winRate: 50.0,
                traits: new[]
                {
                    PlaystyleTrait.HardCC,
                    PlaystyleTrait.Frontline,
                    PlaystyleTrait.Waveclear,
                    PlaystyleTrait.Save,
                }));

        var enemyOnly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { EnemyPicks = new[] { 1 } },
        });

        var candidateWithoutAlly = enemyOnly.Recommendations.Single(r => r.Hero.Id == 3);
        Assert.Equal(50.0, candidateWithoutAlly.Score, precision: 6);

        var withAlly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { AlliedPicks = new[] { 2 }, EnemyPicks = new[] { 1 } },
        });

        var candidateWithAlly = Assert.Single(withAlly.Recommendations);
        // Raw sum is 1.5 + 1.2 + 0.8 + 0.7 = 4.2, capped at +2.5
        Assert.Equal(52.5, candidateWithAlly.Score, precision: 6);
    }

    [Fact]
    public void BannedHeroes_ExcludeCandidatesWithoutAffectingScoresOrNotes()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Enemy", winRate: 50.0),
            HeroFactory.Hero(2, "Banned Hero", winRate: 55.0, traits: new[] { PlaystyleTrait.HardCC }),
            HeroFactory.Hero(3, "Candidate", winRate: 52.0, hook: "Reliable core."));

        var matchups = new MatchupSnapshot
        {
            ShrinkageK = 200,
            Heroes = new[]
            {
                new HeroMatchupEntry
                {
                    HeroId = 3,
                    Vs = new[] { new MatchupEdge { OtherHeroId = 2, Matches = 1000, RawDelta = 8.0 } },
                    With = new[] { new MatchupEdge { OtherHeroId = 2, Matches = 1000, RawDelta = 8.0 } },
                },
            },
        };

        var withoutBan = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Matchups = matchups,
            Board = new DraftBoard { EnemyPicks = new[] { 1 } },
        });

        var withBan = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Matchups = matchups,
            Board = new DraftBoard { EnemyPicks = new[] { 1 }, BannedHeroes = new[] { 2 } },
        });

        Assert.DoesNotContain(withBan.Recommendations, r => r.Hero.Id == 2);

        var candidateWithoutBan = withoutBan.Recommendations.Single(r => r.Hero.Id == 3);
        var candidateWithBan = Assert.Single(withBan.Recommendations);
        Assert.Equal(candidateWithoutBan.Score, candidateWithBan.Score, precision: 6);
        Assert.Equal(candidateWithoutBan.CoachingNote, candidateWithBan.CoachingNote);
    }

    [Fact]
    public void CoachingNote_CitesOnlyEdgesAtOrAboveOnePercentSmoothedDelta()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Spectre", winRate: 54.0),
            HeroFactory.Hero(2, "Ally", winRate: 50.0, traits: new[] { PlaystyleTrait.Escape }),
            HeroFactory.Hero(3, "SubThreshold", winRate: 51.0, hook: "Default sub-threshold hook."),
            HeroFactory.Hero(4, "ExactThreshold", winRate: 51.0, hook: "Default threshold hook."),
            HeroFactory.Hero(5, "EdgeAndNeed", winRate: 51.0, traits: new[] { PlaystyleTrait.HardCC }, hook: "Unused when need fills."));

        var matchups = new MatchupSnapshot
        {
            ShrinkageK = 200,
            Heroes = new[]
            {
                new HeroMatchupEntry
                {
                    HeroId = 3,
                    // 1.98 * 200 / 400 = 0.99 (< 1.0 -> must NOT be cited)
                    Vs = new[] { new MatchupEdge { OtherHeroId = 1, Matches = 200, RawDelta = 1.98 } },
                },
                new HeroMatchupEntry
                {
                    HeroId = 4,
                    // 2.00 * 200 / 400 = 1.00 (>= 1.0 -> MUST be cited)
                    Vs = new[] { new MatchupEdge { OtherHeroId = 1, Matches = 200, RawDelta = 2.00 } },
                },
                new HeroMatchupEntry
                {
                    HeroId = 5,
                    // 4.00 * 200 / 400 = 2.00
                    With = new[] { new MatchupEdge { OtherHeroId = 2, Matches = 200, RawDelta = 4.00 } },
                },
            },
        };

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Matchups = matchups,
            Board = new DraftBoard { EnemyPicks = new[] { 1 }, AlliedPicks = new[] { 2 } },
        });

        var sub = result.Recommendations.Single(r => r.Hero.Id == 3);
        Assert.Equal("Default sub-threshold hook.", sub.CoachingNote);

        var exact = result.Recommendations.Single(r => r.Hero.Id == 4);
        Assert.Equal("Strong vs Spectre (+1.0%) \u00b7 Default threshold hook.", exact.CoachingNote);
        Assert.Equal("+1.0% vs", exact.WinRateDeltaLabel);

        var both = result.Recommendations.Single(r => r.Hero.Id == 5);
        Assert.Equal("Synergizes with Ally (+2.0%) \u00b7 Fills missing Hard CC", both.CoachingNote);
        Assert.Equal("+2.0% with", both.WinRateDeltaLabel);
    }
}
