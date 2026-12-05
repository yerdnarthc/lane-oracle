namespace LaneOracle.Core.Drafting;

/// <summary>
/// The live match state entered by the player. Hero ids follow Valve's stable hero ids.
/// </summary>
public sealed record DraftBoard
{
    public IReadOnlyList<int> AlliedPicks { get; init; } = Array.Empty<int>();

    public IReadOnlyList<int> EnemyPicks { get; init; } = Array.Empty<int>();

    public IReadOnlyList<int> BannedHeroes { get; init; } = Array.Empty<int>();

    public bool IsEmpty => AlliedPicks.Count == 0 && EnemyPicks.Count == 0 && BannedHeroes.Count == 0;

    public bool HasPicks => AlliedPicks.Count > 0 || EnemyPicks.Count > 0;

    public IEnumerable<int> UnavailableHeroIds =>
        AlliedPicks.Concat(EnemyPicks).Concat(BannedHeroes);
}
