using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;
using LaneOracle.SnapshotSync;

namespace LaneOracle.Core.Tests;

public sealed class CuratedHeroCatalogTests
{
    [Fact]
    public void CheckedInCuratedCatalog_ValidatesAll127HeroesAndCoversAllSeedHeroes()
    {
        var curatedPath = Path.Combine(AppContext.BaseDirectory, "TestData", "curated-heroes.json");
        var catalog = CuratedMetadataLoader.LoadAndValidate(curatedPath);

        Assert.Equal(1, catalog.SchemaVersion);
        Assert.True(catalog.Heroes.Count >= 127, $"Expected at least 127 curated heroes, got {catalog.Heroes.Count}.");

        // All 5 Positions must be represented as primary.
        var primaryPositions = catalog.Heroes.Select(h => h.Positions!.Primary).Distinct().ToHashSet();
        foreach (var position in Enum.GetValues<Position>())
        {
            Assert.Contains(position, primaryPositions);
        }

        // Every hero in the checked-in tracer-bullet seed must exist with matching ID and slug.
        var seedPath = Path.Combine(AppContext.BaseDirectory, "TestData", "meta-snapshot.json");
        using var seedStream = File.OpenRead(seedPath);
        var seed = MetaSnapshotJson.Load(seedStream);

        var byId = catalog.Heroes.ToDictionary(h => h.Id);
        foreach (var seedHero in seed.Heroes)
        {
            Assert.True(byId.TryGetValue(seedHero.Id, out var curated), $"Seed hero {seedHero.Id} ({seedHero.Slug}) missing from curated-heroes.json.");
            Assert.Equal(seedHero.Slug, curated.Slug);
        }
    }

    [Theory]
    [InlineData("{ not valid json")]
    [InlineData("""{"schemaVersion": 2, "heroes": []}""")]
    [InlineData("""{"schemaVersion": 1, "heroes": []}""")]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 1, "slug": "axe", "positions": { "primary": "Pos3", "flex": [] }, "traits": ["Initiator"], "noMicro": true, "coachingHook": "Hook one." },
        { "id": 1, "slug": "bane", "positions": { "primary": "Pos5", "flex": [] }, "traits": ["HardCC"], "noMicro": true, "coachingHook": "Hook two." }
      ]
    }
    """)]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 2, "slug": "axe", "positions": { "primary": "Pos3", "flex": ["Pos3"] }, "traits": ["Initiator"], "noMicro": true, "coachingHook": "Hook." }
      ]
    }
    """)]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 2, "slug": "axe", "positions": { "primary": "Pos3", "flex": [] }, "traits": ["UnknownTrait"], "noMicro": true, "coachingHook": "Hook." }
      ]
    }
    """)]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 2, "slug": "axe", "positions": { "primary": "Pos3", "flex": [] }, "traits": ["Initiator"], "noMicro": true, "coachingHook": "Line one\nLine two" }
      ]
    }
    """)]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 2, "slug": "axe", "traits": ["Initiator"], "noMicro": true, "coachingHook": "Hook." }
      ]
    }
    """)]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 2, "slug": "axe", "positions": { "flex": [] }, "traits": ["Initiator"], "noMicro": true, "coachingHook": "Hook." }
      ]
    }
    """)]
    [InlineData("""
    {
      "schemaVersion": 1,
      "heroes": [
        { "id": 2, "slug": "axe", "positions": { "primary": "Pos3", "flex": [] }, "traits": ["Initiator"], "coachingHook": "Hook." }
      ]
    }
    """)]
    public void LoadAndValidate_RejectsMalformedCuratedMetadata(string rawJson)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"curated-invalid-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(tempFile, rawJson);
            Assert.Throws<CuratedMetadataException>(() => CuratedMetadataLoader.LoadAndValidate(tempFile));
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
