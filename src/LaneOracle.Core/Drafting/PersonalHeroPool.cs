namespace LaneOracle.Core.Drafting;

/// <summary>
/// Player hero eligibility preferences: Personal Exclusions and Comfort Pool.
/// </summary>
public sealed record PersonalHeroPool
{
    public static PersonalHeroPool Default { get; } = new();

    public IReadOnlyCollection<int> ExcludedHeroIds { get; init; } = Array.Empty<int>();

    public IReadOnlyCollection<int> ComfortHeroIds { get; init; } = Array.Empty<int>();

    public bool ComfortPoolOnly { get; init; }
}
