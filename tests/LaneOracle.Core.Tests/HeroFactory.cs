using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Tests;

internal static class HeroFactory
{
    public static HeroSnapshot Hero(
        int id,
        string name,
        double winRate,
        Position position = Position.Pos1,
        IReadOnlyList<Position>? flex = null,
        IReadOnlyList<PlaystyleTrait>? traits = null,
        PrimaryAttribute attribute = PrimaryAttribute.Strength,
        int complexity = 1,
        bool noMicro = true,
        string hook = "Test hook.",
        InnateAbilityInfo? innate = null) =>
        new()
        {
            Id = id,
            Slug = name.ToLowerInvariant().Replace(' ', '_'),
            Name = name,
            PrimaryAttribute = attribute,
            Positions = new HeroPositions
            {
                Primary = position,
                Flex = flex ?? Array.Empty<Position>(),
            },
            Traits = traits ?? Array.Empty<PlaystyleTrait>(),
            Complexity = complexity,
            NoMicro = noMicro,
            Portrait = $"assets/heroes/{id}.png",
            Meta = new HeroMetaStats { WinRate = winRate, Matches = 100_000 },
            InnateAbility = innate ?? new InnateAbilityInfo
            {
                Name = "Test Innate",
                Icon = $"assets/innates/{id}.png",
                Description = "Test innate description.",
            },
            CoachingHook = hook,
        };

    public static MetaSnapshot Snapshot(params HeroSnapshot[] heroes) =>
        new()
        {
            SchemaVersion = 1,
            Patch = "7.00",
            StatsWindow = "7 days",
            SampleSize = 25_000_000,
            GeneratedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            Source = "test",
            Heroes = heroes,
        };
}
