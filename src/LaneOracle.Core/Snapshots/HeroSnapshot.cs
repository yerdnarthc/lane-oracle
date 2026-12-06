using LaneOracle.Core.Drafting;

namespace LaneOracle.Core.Snapshots;

/// <summary>
/// One hero entry in a checked-in meta snapshot.
/// </summary>
public sealed record HeroSnapshot
{
    public int Id { get; init; }

    public string Slug { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public PrimaryAttribute PrimaryAttribute { get; init; }

    public HeroPositions Positions { get; init; } = new();

    public IReadOnlyList<PlaystyleTrait> Traits { get; init; } = Array.Empty<PlaystyleTrait>();

    public int Complexity { get; init; }

    public bool NoMicro { get; init; }

    public string Portrait { get; init; } = string.Empty;

    public string MinimapIcon { get; init; } = string.Empty;

    public HeroMetaStats Meta { get; init; } = new();

    public InnateAbilityInfo InnateAbility { get; init; } = new();

    public string CoachingHook { get; init; } = string.Empty;
}
