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

    public int ActiveComfortCount
    {
        get
        {
            if (ComfortHeroIds.Count == 0)
            {
                return 0;
            }

            if (ExcludedHeroIds.Count == 0)
            {
                return ComfortHeroIds.Distinct().Count();
            }

            var excluded = ExcludedHeroIds.ToHashSet();
            return ComfortHeroIds.Distinct().Count(id => !excluded.Contains(id));
        }
    }
}
