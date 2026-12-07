using System.Text.Json;
using LaneOracle.Core.Drafting;

namespace LaneOracle.Core.Tests;

public sealed class PlayerPreferencesTests
{
    [Fact]
    public void RoundTrip_PreservesDefaultsAndExactSchemaShape()
    {
        var json = PlayerPreferences.Default.ToJson();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal(0, root.GetProperty("position").GetInt32());
        Assert.Equal(0, root.GetProperty("primaryAttribute").GetInt32());
        Assert.Equal(0, root.GetProperty("traits").GetArrayLength());
        Assert.Equal(3, root.GetProperty("maxComplexity").GetInt32());
        Assert.False(root.GetProperty("noMicroOnly").GetBoolean());
        Assert.False(root.GetProperty("comfortPoolOnly").GetBoolean());
        Assert.Equal(0, root.GetProperty("excludedHeroIds").GetArrayLength());
        Assert.Equal(0, root.GetProperty("comfortHeroIds").GetArrayLength());

        var hydrated = PlayerPreferences.FromJson(json);
        Assert.Null(hydrated.Criteria.DesiredPosition);
        Assert.Null(hydrated.Criteria.DesiredAttribute);
        Assert.Empty(hydrated.Criteria.RequiredTraits);
        Assert.Equal(int.MaxValue, hydrated.Criteria.MaxComplexity);
        Assert.False(hydrated.Criteria.NoMicroOnly);
        Assert.False(hydrated.HeroPool.ComfortPoolOnly);
        Assert.Empty(hydrated.HeroPool.ExcludedHeroIds);
        Assert.Empty(hydrated.HeroPool.ComfortHeroIds);
    }

    [Fact]
    public void RoundTrip_PreservesPopulatedCriteriaAndPersonalHeroPool()
    {
        var original = new PlayerPreferences
        {
            Criteria = new HeroCriteria
            {
                DesiredPosition = Position.Pos3,
                DesiredAttribute = PrimaryAttribute.Strength,
                RequiredTraits = new[] { PlaystyleTrait.HardCC, PlaystyleTrait.Initiator },
                MaxComplexity = 2,
                NoMicroOnly = true,
            },
            HeroPool = new PersonalHeroPool
            {
                ComfortPoolOnly = true,
                ExcludedHeroIds = new[] { 42, 7 },
                ComfortHeroIds = new[] { 101, 2 },
            },
        };

        var json = original.ToJson();
        var hydrated = PlayerPreferences.FromJson(json);

        Assert.Equal(Position.Pos3, hydrated.Criteria.DesiredPosition);
        Assert.Equal(PrimaryAttribute.Strength, hydrated.Criteria.DesiredAttribute);
        Assert.Equal(new[] { PlaystyleTrait.Initiator, PlaystyleTrait.HardCC }, hydrated.Criteria.RequiredTraits);
        Assert.Equal(2, hydrated.Criteria.MaxComplexity);
        Assert.True(hydrated.Criteria.NoMicroOnly);
        Assert.True(hydrated.HeroPool.ComfortPoolOnly);
        Assert.Equal(new[] { 7, 42 }, hydrated.HeroPool.ExcludedHeroIds);
        Assert.Equal(new[] { 2, 101 }, hydrated.HeroPool.ComfortHeroIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{not-json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{"version":2,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":0,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":"1","position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":"Pos1","primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":99,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":"Strength","traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":5,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":"HardCC","maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[99],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":"3","noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":0,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":"false","comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":1,"excludedHeroIds":[],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":["1"],"comfortHeroIds":[]}""")]
    [InlineData("""{"version":1,"position":0,"primaryAttribute":0,"traits":[],"maxComplexity":3,"noMicroOnly":false,"comfortPoolOnly":false,"excludedHeroIds":[],"comfortHeroIds":"1"}""")]
    public void FromJson_RecoversToDefaults_OnMalformedOrInvalidPayloads(string? rawJson)
    {
        var hydrated = PlayerPreferences.FromJson(rawJson);

        Assert.Null(hydrated.Criteria.DesiredPosition);
        Assert.Null(hydrated.Criteria.DesiredAttribute);
        Assert.Empty(hydrated.Criteria.RequiredTraits);
        Assert.Equal(int.MaxValue, hydrated.Criteria.MaxComplexity);
        Assert.False(hydrated.Criteria.NoMicroOnly);
        Assert.False(hydrated.HeroPool.ComfortPoolOnly);
        Assert.Empty(hydrated.HeroPool.ExcludedHeroIds);
        Assert.Empty(hydrated.HeroPool.ComfortHeroIds);
    }

    [Fact]
    public void FromJson_PrunesUnknownHeroIds_WhileKeepingValidOnes()
    {
        const string json = """
        {
          "version": 1,
          "position": 2,
          "primaryAttribute": 3,
          "traits": [2],
          "maxComplexity": 2,
          "noMicroOnly": true,
          "comfortPoolOnly": false,
          "excludedHeroIds": [1, 999999, 2, 1],
          "comfortHeroIds": [3, 888888, 3]
        }
        """;

        var validHeroIds = new HashSet<int> { 1, 2, 3 };
        var hydrated = PlayerPreferences.FromJson(json, validHeroIds);

        Assert.Equal(Position.Pos2, hydrated.Criteria.DesiredPosition);
        Assert.Equal(PrimaryAttribute.Intelligence, hydrated.Criteria.DesiredAttribute);
        Assert.Equal(new[] { PlaystyleTrait.HardCC }, hydrated.Criteria.RequiredTraits);
        Assert.Equal(2, hydrated.Criteria.MaxComplexity);
        Assert.True(hydrated.Criteria.NoMicroOnly);
        Assert.Equal(new[] { 1, 2 }, hydrated.HeroPool.ExcludedHeroIds);
        Assert.Equal(new[] { 3 }, hydrated.HeroPool.ComfortHeroIds);
    }

    [Fact]
    public void PersonalHeroPool_ActiveComfortCount_SubtractsExcludedHeroes()
    {
        var pool = new PersonalHeroPool
        {
            ComfortHeroIds = new[] { 1, 2, 2, 3 },
            ExcludedHeroIds = Array.Empty<int>(),
        };

        Assert.Equal(3, pool.ActiveComfortCount);

        var withExcluded = pool with { ExcludedHeroIds = new[] { 2, 99 } };
        Assert.Equal(2, withExcluded.ActiveComfortCount);

        var restored = withExcluded with { ExcludedHeroIds = Array.Empty<int>() };
        Assert.Equal(3, restored.ActiveComfortCount);
    }
}
