using LaneOracle.Core.Drafting;

namespace LaneOracle.Core.Snapshots;

/// <summary>
/// A hero's primary Position plus any additional Positions it can flex into.
/// </summary>
public sealed record HeroPositions
{
    public Position Primary { get; init; }

    public IReadOnlyList<Position> Flex { get; init; } = Array.Empty<Position>();

    public bool Supports(Position position) => Primary == position || Flex.Contains(position);

    public bool SupportsOnlyAsFlex(Position position) => Primary != position && Flex.Contains(position);
}
