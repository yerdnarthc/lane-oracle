namespace LaneOracle.Core.Snapshots;

/// <summary>
/// Read-only innate ability context. It never affects filtering, scoring, or Coaching Notes.
/// </summary>
public sealed record InnateAbilityInfo
{
    public string Name { get; init; } = string.Empty;

    public string Icon { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;
}
