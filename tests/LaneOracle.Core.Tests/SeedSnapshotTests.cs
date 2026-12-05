using LaneOracle.Core.Recommendations;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Tests;

public sealed class SeedSnapshotTests
{
    private static MetaSnapshot LoadSeed()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "meta-snapshot.json");
        using var stream = File.OpenRead(path);
        return MetaSnapshotJson.Load(stream);
    }

    [Fact]
    public void CheckedInSeedSnapshot_DeserializesWithUniqueHeroesAndRequiredContext()
    {
        var snapshot = LoadSeed();

        Assert.Equal(1, snapshot.SchemaVersion);
        Assert.Matches(@"^[0-9]+\.[0-9]+[a-z]?$", snapshot.Patch);
        Assert.Equal("7 days", snapshot.StatsWindow);
        Assert.True(snapshot.SampleSize > 0);
        Assert.NotEqual(default, snapshot.GeneratedAt);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.Source));
        Assert.True(snapshot.Heroes.Count >= RecommendationEngine.ShortlistLimit);

        Assert.Equal(snapshot.Heroes.Count, snapshot.Heroes.Select(hero => hero.Id).Distinct().Count());

        foreach (var hero in snapshot.Heroes)
        {
            Assert.False(string.IsNullOrWhiteSpace(hero.Name));
            Assert.False(string.IsNullOrWhiteSpace(hero.Portrait));
            Assert.InRange(hero.Meta.WinRate, 0.01, 99.99);
            Assert.False(string.IsNullOrWhiteSpace(hero.InnateAbility.Name));
            Assert.False(string.IsNullOrWhiteSpace(hero.InnateAbility.Icon));
            Assert.False(string.IsNullOrWhiteSpace(hero.InnateAbility.Description));
            Assert.False(string.IsNullOrWhiteSpace(hero.CoachingHook));
        }
    }

    [Fact]
    public void EmptyBoardEvaluation_OnCheckedInSeed_ReturnsTopNineWithMetaFitNotes()
    {
        var snapshot = LoadSeed();

        var result = RecommendationEngine.Default.Evaluate(new EvaluationRequest(snapshot));

        Assert.Equal(RecommendationEngine.ShortlistLimit, result.Recommendations.Count);
        Assert.Equal(snapshot.Heroes.Count, result.CandidateCount);

        for (var index = 1; index < result.Recommendations.Count; index++)
        {
            Assert.True(
                result.Recommendations[index - 1].Hero.Meta.WinRate >= result.Recommendations[index].Hero.Meta.WinRate,
                "Recommendations must stay ordered by Herald-Ancient win rate.");
        }

        Assert.All(result.Recommendations, recommendation =>
            Assert.StartsWith("Patch meta fit", recommendation.CoachingNote, StringComparison.Ordinal));
    }
}
