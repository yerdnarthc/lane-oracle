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
        Assert.Equal("+1.0% WR", recommendation.WinRateDeltaLabel);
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

    [Fact]
    public void SmoothDelta_ThrowsWhenShrinkageKIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RecommendationEngine.SmoothDelta(2.0, matches: 100, shrinkageK: -1));
    }

    [Fact]
    public void Evaluate_HonorsPositiveSnapshotShrinkageKAndFallsBackToDefault()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Enemy", winRate: 50.0),
            HeroFactory.Hero(2, "Candidate", winRate: 50.0));

        var customKMatchups = new MatchupSnapshot
        {
            ShrinkageK = 100,
            Heroes = new[]
            {
                new HeroMatchupEntry
                {
                    HeroId = 2,
                    // 4.0 * 100 / (100 + 100) = 2.0 -> 1.5x = +3.0
                    Vs = new[] { new MatchupEdge { OtherHeroId = 1, Matches = 100, RawDelta = 4.0 } },
                },
            },
        };

        var board = new DraftBoard { EnemyPicks = new[] { 1 } };
        var first = _engine.Evaluate(new EvaluationRequest(snapshot) { Matchups = customKMatchups, Board = board });
        var second = _engine.Evaluate(new EvaluationRequest(snapshot) { Matchups = customKMatchups, Board = board });

        Assert.Equal(53.0, Assert.Single(first.Recommendations).Score, precision: 6);
        Assert.Equal(53.0, Assert.Single(second.Recommendations).Score, precision: 6);

        var defaultFallbackMatchups = customKMatchups with { ShrinkageK = 0 };
        var fallback = _engine.Evaluate(new EvaluationRequest(snapshot) { Matchups = defaultFallbackMatchups, Board = board });
        // 4.0 * 100 / (100 + 200) = 4/3 -> 1.5x = +2.0
        Assert.Equal(52.0, Assert.Single(fallback.Recommendations).Score, precision: 6);
    }

    [Fact]
    public void LiveDraft_EdgeBadgeFallsBackToTeamNeedThenWinRateDelta_AndAppliesNegativeMatchupDeltas()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "Enemy", winRate: 50.0),
            HeroFactory.Hero(2, "Ally", winRate: 50.0, traits: new[] { PlaystyleTrait.Escape }),
            HeroFactory.Hero(3, "NeedOnly", winRate: 51.0, traits: new[] { PlaystyleTrait.HardCC }, hook: "Stun hook."),
            HeroFactory.Hero(4, "FallbackOnly", winRate: 52.0, hook: "Plain hook."),
            HeroFactory.Hero(5, "NegativeMatchups", winRate: 54.0, hook: "Countered hook."));

        var matchups = new MatchupSnapshot
        {
            ShrinkageK = 200,
            Heroes = new[]
            {
                new HeroMatchupEntry
                {
                    HeroId = 5,
                    // vs: -4.0 * 200 / 400 = -2.0 -> 1.5x = -3.0
                    Vs = new[] { new MatchupEdge { OtherHeroId = 1, Matches = 200, RawDelta = -4.0 } },
                    // with: -2.0 * 200 / 400 = -1.0 -> 1.0x = -1.0
                    With = new[] { new MatchupEdge { OtherHeroId = 2, Matches = 200, RawDelta = -2.0 } },
                },
            },
        };

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Matchups = matchups,
            Board = new DraftBoard { EnemyPicks = new[] { 1 }, AlliedPicks = new[] { 2 } },
        });

        var needOnly = result.Recommendations.Single(r => r.Hero.Id == 3);
        Assert.Equal("+1.5 need", needOnly.WinRateDeltaLabel);
        Assert.Equal("Fills missing Hard CC \u00b7 Stun hook.", needOnly.CoachingNote);

        var fallbackOnly = result.Recommendations.Single(r => r.Hero.Id == 4);
        Assert.Equal("+2.0% WR", fallbackOnly.WinRateDeltaLabel);
        Assert.Equal("Plain hook.", fallbackOnly.CoachingNote);

        var negative = result.Recommendations.Single(r => r.Hero.Id == 5);
        // 54.0 - 3.0 (vs) - 1.0 (with) = 50.0
        Assert.Equal(50.0, negative.Score, precision: 6);
        Assert.Equal("Countered hook.", negative.CoachingNote);
        Assert.Equal("+4.0% WR", negative.WinRateDeltaLabel);
    }

    [Fact]
    public void PositionFilter_AppliesMinusTwoFlexPenaltyAndExcludesUnsupportedHeroes()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "PrimaryCarry", winRate: 51.0, position: Position.Pos1),
            HeroFactory.Hero(2, "FlexCarry", winRate: 52.5, position: Position.Pos3, flex: new[] { Position.Pos1 }),
            HeroFactory.Hero(3, "SecondPrimary", winRate: 50.5, position: Position.Pos1),
            HeroFactory.Hero(4, "PureSupport", winRate: 58.0, position: Position.Pos5));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria { DesiredPosition = Position.Pos1 },
        });

        Assert.False(result.UsedRelaxation);
        Assert.Equal(3, result.CandidateCount);
        Assert.DoesNotContain(result.Recommendations, r => r.Hero.Id == 4);

        // PrimaryCarry (51.0) outranks FlexCarry (52.5 - 2.0 = 50.5) and ties with SecondPrimary (50.5, broken by name)
        Assert.Equal(new[] { "PrimaryCarry", "FlexCarry", "SecondPrimary" }, result.Recommendations.Select(r => r.Hero.Name));
        Assert.Equal(50.5, result.Recommendations.Single(r => r.Hero.Id == 2).Score, precision: 6);
    }

    [Fact]
    public void PositionOverlapWarning_DetectsPrimaryOnlyMatchAndPreservesFilter()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "AlliedPrimaryCarry", winRate: 52.0, position: Position.Pos1),
            HeroFactory.Hero(2, "AlliedFlexCarry", winRate: 52.0, position: Position.Pos3, flex: new[] { Position.Pos1 }),
            HeroFactory.Hero(3, "CandidateOne", winRate: 54.0, position: Position.Pos1),
            HeroFactory.Hero(4, "CandidateTwo", winRate: 53.0, position: Position.Pos1),
            HeroFactory.Hero(5, "CandidateThree", winRate: 52.0, position: Position.Pos1),
            HeroFactory.Hero(6, "SupportHero", winRate: 59.0, position: Position.Pos5));

        var flexOnlyAlly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { AlliedPicks = new[] { 2 } },
            Criteria = new HeroCriteria { DesiredPosition = Position.Pos1 },
        });
        Assert.Null(flexOnlyAlly.PositionOverlap);

        var primaryAlly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { AlliedPicks = new[] { 1, 2 } },
            Criteria = new HeroCriteria { DesiredPosition = Position.Pos1 },
        });

        Assert.NotNull(primaryAlly.PositionOverlap);
        Assert.Equal(Position.Pos1, primaryAlly.PositionOverlap!.Position);
        var overlapping = Assert.Single(primaryAlly.PositionOverlap.OverlappingAllies);
        Assert.Equal("AlliedPrimaryCarry", overlapping.Name);
        Assert.DoesNotContain(primaryAlly.Recommendations, r => r.Hero.Id == 6);

        var anyPosition = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { AlliedPicks = new[] { 1 } },
            Criteria = HeroCriteria.Default,
        });
        Assert.Null(anyPosition.PositionOverlap);
    }

    [Fact]
    public void HardFilters_ApplyAndTraitsAttributeComplexityAndNoMicro()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "MatchOne", winRate: 54.0, attribute: PrimaryAttribute.Strength, complexity: 1, noMicro: true, traits: new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC }),
            HeroFactory.Hero(2, "MatchTwo", winRate: 53.0, attribute: PrimaryAttribute.Strength, complexity: 2, noMicro: true, traits: new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC, PlaystyleTrait.Frontline }),
            HeroFactory.Hero(3, "MatchThree", winRate: 52.0, attribute: PrimaryAttribute.Strength, complexity: 2, noMicro: true, traits: new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC }),
            HeroFactory.Hero(4, "MissingSecondTrait", winRate: 59.0, attribute: PrimaryAttribute.Strength, complexity: 1, noMicro: true, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(5, "WrongAttribute", winRate: 59.0, attribute: PrimaryAttribute.Agility, complexity: 1, noMicro: true, traits: new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC }),
            HeroFactory.Hero(6, "TooComplex", winRate: 59.0, attribute: PrimaryAttribute.Strength, complexity: 3, noMicro: true, traits: new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC }),
            HeroFactory.Hero(7, "HasMicro", winRate: 59.0, attribute: PrimaryAttribute.Strength, complexity: 1, noMicro: false, traits: new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC }));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria
            {
                DesiredAttribute = PrimaryAttribute.Strength,
                RequiredTraits = new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC },
                MaxComplexity = 2,
                NoMicroOnly = true,
            },
        });

        Assert.False(result.UsedRelaxation);
        Assert.Equal(3, result.CandidateCount);
        Assert.Equal(new[] { "MatchOne", "MatchTwo", "MatchThree" }, result.Recommendations.Select(r => r.Hero.Name));
    }

    [Fact]
    public void NearMatchRelaxation_Step1_RelaxesComfortPoolBeforeTraitsAndCapsAtFive()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "StrictComfort", winRate: 50.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(2, "NonComfortA", winRate: 56.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(3, "NonComfortB", winRate: 55.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(4, "NonComfortC", winRate: 54.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(5, "NonComfortD", winRate: 53.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(6, "NonComfortE", winRate: 52.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(7, "ExcludedHero", winRate: 60.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }),
            HeroFactory.Hero(8, "BannedHero", winRate: 60.0, position: Position.Pos1, traits: new[] { PlaystyleTrait.Initiator }));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Board = new DraftBoard { BannedHeroes = new[] { 8 } },
            Criteria = new HeroCriteria
            {
                DesiredPosition = Position.Pos1,
                RequiredTraits = new[] { PlaystyleTrait.Initiator },
            },
            HeroPool = new PersonalHeroPool
            {
                ComfortPoolOnly = true,
                ComfortHeroIds = new[] { 1 },
                ExcludedHeroIds = new[] { 7 },
            },
        });

        Assert.True(result.UsedRelaxation);
        Assert.Equal(1, result.CandidateCount);
        Assert.Equal(RecommendationEngine.NearMatchShortlistLimit, result.Recommendations.Count);
        Assert.Equal(new[] { "Comfort Pool" }, result.RelaxedFilters);

        // Strict match pinned at #1 even though its score is lower than near-matches
        Assert.Equal("StrictComfort", result.Recommendations[0].Hero.Name);
        Assert.False(result.Recommendations[0].IsNearMatch);
        Assert.DoesNotContain("[Near-match:", result.Recommendations[0].CoachingNote, StringComparison.Ordinal);

        Assert.All(result.Recommendations.Skip(1), r =>
        {
            Assert.True(r.IsNearMatch);
            Assert.Equal("Comfort Pool", r.RelaxedFilterLabel);
            Assert.StartsWith("[Near-match: relaxed Comfort Pool] \u00b7 ", r.CoachingNote, StringComparison.Ordinal);
        });

        Assert.DoesNotContain(result.Recommendations, r => r.Hero.Id is 7 or 8);
    }

    [Fact]
    public void NearMatchRelaxation_Step2_RelaxesTraitsPartialBeforeNoneBeforeAttribute()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "StrictMatch", winRate: 50.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save, PlaystyleTrait.Waveclear }),
            HeroFactory.Hero(2, "TwoOfThreeTraits", winRate: 51.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save }),
            HeroFactory.Hero(3, "OneOfThreeTraits", winRate: 55.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: new[] { PlaystyleTrait.Save }),
            HeroFactory.Hero(4, "NoTraitsSameAttr", winRate: 58.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: Array.Empty<PlaystyleTrait>()),
            HeroFactory.Hero(5, "DifferentAttr", winRate: 60.0, position: Position.Pos5, attribute: PrimaryAttribute.Strength, traits: new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save, PlaystyleTrait.Waveclear }));

        var partialOnly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria
            {
                DesiredPosition = Position.Pos5,
                DesiredAttribute = PrimaryAttribute.Intelligence,
                RequiredTraits = new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save, PlaystyleTrait.Waveclear },
            },
        });

        Assert.True(partialOnly.UsedRelaxation);
        Assert.Equal(1, partialOnly.CandidateCount);
        Assert.Equal(new[] { "Playstyle Traits (partial)" }, partialOnly.RelaxedFilters);
        Assert.Equal(new[] { "StrictMatch", "TwoOfThreeTraits", "OneOfThreeTraits" }, partialOnly.Recommendations.Select(r => r.Hero.Name));
        Assert.DoesNotContain(partialOnly.Recommendations, r => r.Hero.Id is 4 or 5);

        // Remove one partial match so Step 2b (none) must also run, still before Step 3 (Primary Attribute)
        var snapshotNeedingNone = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "StrictMatch", winRate: 50.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save }),
            HeroFactory.Hero(2, "PartialMatch", winRate: 51.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: new[] { PlaystyleTrait.Save }),
            HeroFactory.Hero(3, "NoTraitsSameAttr", winRate: 52.0, position: Position.Pos5, attribute: PrimaryAttribute.Intelligence, traits: Array.Empty<PlaystyleTrait>()),
            HeroFactory.Hero(4, "DifferentAttr", winRate: 60.0, position: Position.Pos5, attribute: PrimaryAttribute.Strength, traits: new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save }));

        var partialThenNone = _engine.Evaluate(new EvaluationRequest(snapshotNeedingNone)
        {
            Criteria = new HeroCriteria
            {
                DesiredPosition = Position.Pos5,
                DesiredAttribute = PrimaryAttribute.Intelligence,
                RequiredTraits = new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Save },
            },
        });

        Assert.Equal(new[] { "Playstyle Traits (partial)", "Playstyle Traits" }, partialThenNone.RelaxedFilters);
        Assert.Equal(new[] { "StrictMatch", "PartialMatch", "NoTraitsSameAttr" }, partialThenNone.Recommendations.Select(r => r.Hero.Name));
        Assert.DoesNotContain(partialThenNone.Recommendations, r => r.Hero.Id == 4);
    }

    [Fact]
    public void NearMatchRelaxation_Steps3To5_RelaxAttributeThenComplexityNoMicroThenPositionLastResort()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "StrictPos2", winRate: 51.0, position: Position.Pos2, attribute: PrimaryAttribute.Intelligence, complexity: 1, noMicro: true),
            HeroFactory.Hero(2, "OtherAttrPos2", winRate: 52.0, position: Position.Pos2, attribute: PrimaryAttribute.Agility, complexity: 1, noMicro: true),
            HeroFactory.Hero(3, "ComplexMicroPos2", winRate: 53.0, position: Position.Pos2, attribute: PrimaryAttribute.Intelligence, complexity: 3, noMicro: false),
            HeroFactory.Hero(4, "OtherPosition", winRate: 60.0, position: Position.Pos1, attribute: PrimaryAttribute.Intelligence, complexity: 1, noMicro: true));

        // 3 non-excluded Pos2 heroes exist -> Step 3 (Attribute) + Step 4 (Complexity / No Micro) reach 3; Step 5 (Position) MUST NOT run
        var stopsBeforePosition = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria
            {
                DesiredPosition = Position.Pos2,
                DesiredAttribute = PrimaryAttribute.Intelligence,
                MaxComplexity = 1,
                NoMicroOnly = true,
            },
        });

        Assert.True(stopsBeforePosition.UsedRelaxation);
        Assert.Equal(new[] { "Primary Attribute", "Complexity / No Micro" }, stopsBeforePosition.RelaxedFilters);
        Assert.Equal(new[] { "StrictPos2", "OtherAttrPos2", "ComplexMicroPos2" }, stopsBeforePosition.Recommendations.Select(r => r.Hero.Name));
        Assert.DoesNotContain(stopsBeforePosition.Recommendations, r => r.Hero.Id == 4);

        // Exclude one Pos2 hero via Personal Exclusions -> only 2 non-excluded Pos2 heroes exist -> Step 5 (Position) triggers as last resort
        var relaxesPositionLastResort = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria
            {
                DesiredPosition = Position.Pos2,
                DesiredAttribute = PrimaryAttribute.Intelligence,
                MaxComplexity = 1,
                NoMicroOnly = true,
            },
            HeroPool = new PersonalHeroPool { ExcludedHeroIds = new[] { 3 } },
        });

        Assert.True(relaxesPositionLastResort.UsedRelaxation);
        Assert.Equal(new[] { "Primary Attribute", "Position" }, relaxesPositionLastResort.RelaxedFilters);
        Assert.Equal(new[] { "StrictPos2", "OtherAttrPos2", "OtherPosition" }, relaxesPositionLastResort.Recommendations.Select(r => r.Hero.Name));
        Assert.Equal("Position", relaxesPositionLastResort.Recommendations[2].RelaxedFilterLabel);
        Assert.StartsWith("[Near-match: relaxed Position] \u00b7 ", relaxesPositionLastResort.Recommendations[2].CoachingNote, StringComparison.Ordinal);
        Assert.DoesNotContain(relaxesPositionLastResort.Recommendations, r => r.Hero.Id == 3);
    }

    [Fact]
    public void NearMatchRelaxation_Step4_LabelsNoMicroAndComplexityIndividuallyAndTreatsComplexityThreeAsUncapped()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "SimpleNoMicro", winRate: 51.0, complexity: 1, noMicro: true),
            HeroFactory.Hero(2, "SimpleWithMicro", winRate: 52.0, complexity: 1, noMicro: false),
            HeroFactory.Hero(3, "ComplexNoMicro", winRate: 53.0, complexity: 3, noMicro: true),
            HeroFactory.Hero(4, "ComplexWithMicro", winRate: 54.0, complexity: 3, noMicro: false));

        // MaxComplexity = 3 (laneoracle.prefs.v1 default) + NoMicroOnly = true -> must label "No Micro", not "Complexity / No Micro"
        var noMicroOnly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria { MaxComplexity = 3, NoMicroOnly = true },
        });

        Assert.True(noMicroOnly.UsedRelaxation);
        Assert.Equal(new[] { "No Micro" }, noMicroOnly.RelaxedFilters);
        Assert.Contains(noMicroOnly.Recommendations, r => r.RelaxedFilterLabel == "No Micro");

        // MaxComplexity = 1 + NoMicroOnly = false -> must label "Complexity"
        var complexityOnly = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria { MaxComplexity = 1, NoMicroOnly = false },
        });

        Assert.True(complexityOnly.UsedRelaxation);
        Assert.Equal(new[] { "Complexity" }, complexityOnly.RelaxedFilters);
        Assert.Contains(complexityOnly.Recommendations, r => r.RelaxedFilterLabel == "Complexity");
    }

    [Fact]
    public void PersonalExclusions_NeverRelaxedAndOverrideComfortPool()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "AvailableA", winRate: 51.0, position: Position.Pos1),
            HeroFactory.Hero(2, "AvailableB", winRate: 52.0, position: Position.Pos1),
            HeroFactory.Hero(3, "ExcludedComfort", winRate: 60.0, position: Position.Pos1),
            HeroFactory.Hero(4, "ExcludedOther", winRate: 59.0, position: Position.Pos2));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria { DesiredPosition = Position.Pos1 },
            HeroPool = new PersonalHeroPool
            {
                ComfortPoolOnly = true,
                ComfortHeroIds = new[] { 3 },
                ExcludedHeroIds = new[] { 3, 4 },
            },
        });

        Assert.Equal(new[] { "AvailableB", "AvailableA" }, result.Recommendations.Select(r => r.Hero.Name));
        Assert.DoesNotContain(result.Recommendations, r => r.Hero.Id is 3 or 4);
    }

    [Fact]
    public void ComfortPoolMode_IntersectsWithActiveFilters()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "ComfortPos1A", winRate: 53.0, position: Position.Pos1),
            HeroFactory.Hero(2, "ComfortPos1B", winRate: 52.0, position: Position.Pos1),
            HeroFactory.Hero(3, "ComfortPos1C", winRate: 51.0, position: Position.Pos1),
            HeroFactory.Hero(4, "ComfortPos5", winRate: 60.0, position: Position.Pos5),
            HeroFactory.Hero(5, "NonComfortPos1", winRate: 59.0, position: Position.Pos1));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            Criteria = new HeroCriteria { DesiredPosition = Position.Pos1 },
            HeroPool = new PersonalHeroPool
            {
                ComfortPoolOnly = true,
                ComfortHeroIds = new[] { 1, 2, 3, 4 },
            },
        });

        Assert.False(result.UsedRelaxation);
        Assert.Equal(3, result.CandidateCount);
        Assert.Equal(new[] { "ComfortPos1A", "ComfortPos1B", "ComfortPos1C" }, result.Recommendations.Select(r => r.Hero.Name));
        Assert.Equal(53.0, result.Recommendations[0].Score, precision: 6);
    }

    [Fact]
    public void ComfortPool_WhenModeOff_AppliesPlusHalfPointTiebreaker()
    {
        var snapshot = HeroFactory.Snapshot(
            HeroFactory.Hero(1, "ComfortHero", winRate: 50.0, position: Position.Pos1),
            HeroFactory.Hero(2, "SlightlyHigher", winRate: 50.4, position: Position.Pos1),
            HeroFactory.Hero(3, "ClearlyHigher", winRate: 50.6, position: Position.Pos1));

        var result = _engine.Evaluate(new EvaluationRequest(snapshot)
        {
            HeroPool = new PersonalHeroPool
            {
                ComfortPoolOnly = false,
                ComfortHeroIds = new[] { 1 },
            },
        });

        Assert.Equal(new[] { "ClearlyHigher", "ComfortHero", "SlightlyHigher" }, result.Recommendations.Select(r => r.Hero.Name));
        Assert.Equal(50.6, result.Recommendations[0].Score, precision: 6);
        Assert.Equal(50.5, result.Recommendations[1].Score, precision: 6);
        Assert.Equal(50.4, result.Recommendations[2].Score, precision: 6);
    }
}
