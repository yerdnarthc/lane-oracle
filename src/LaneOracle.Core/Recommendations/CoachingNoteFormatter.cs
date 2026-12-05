using System.Globalization;
using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Recommendations;

/// <summary>
/// Builds deterministic one-line Coaching Notes. The draft-aware edge template arrives with
/// the live Draft Board ticket; this tracer bullet only needs the empty-board meta note.
/// </summary>
public static class CoachingNoteFormatter
{
    private const string MetaFitLabel = "Patch meta fit";

    public static string PatchMetaFit(HeroSnapshot hero)
    {
        ArgumentNullException.ThrowIfNull(hero);

        var winRate = hero.Meta.WinRate.ToString("0.0", CultureInfo.InvariantCulture);
        return $"{MetaFitLabel} \u00b7 {winRate}% Herald\u2013Ancient win rate \u00b7 {hero.CoachingHook}";
    }

    public static string DraftEdge(HeroSnapshot hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        return hero.CoachingHook;
    }

    public static string For(DraftBoard board, HeroSnapshot hero)
    {
        ArgumentNullException.ThrowIfNull(board);

        return board.HasPicks
            ? DraftEdge(hero)
            : PatchMetaFit(hero);
    }

    public static string WinRateDeltaLabel(HeroSnapshot hero)
    {
        ArgumentNullException.ThrowIfNull(hero);

        var delta = hero.Meta.WinRate - 50.0;
        var sign = delta >= 0 ? "+" : string.Empty;
        return $"{sign}{delta.ToString("0.0", CultureInfo.InvariantCulture)}% WR";
    }
}
