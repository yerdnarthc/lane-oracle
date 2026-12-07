using System.Globalization;
using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Recommendations;

/// <summary>
/// Builds deterministic one-line Coaching Notes and Edge Badges for both empty-board meta
/// and live Draft Board evaluations.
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

    public static string DraftEdge(
        HeroSnapshot hero,
        DraftEdgeHighlight? strongestEdge = null,
        IReadOnlyList<PlaystyleTrait>? filledNeeds = null)
    {
        ArgumentNullException.ThrowIfNull(hero);

        string? edgeText = strongestEdge is { } edge && edge.SmoothedDelta >= RecommendationEngine.SignificantEdgeThreshold
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"{(edge.IsVs ? "Strong vs" : "Synergizes with")} {edge.OtherHeroName} (+{edge.SmoothedDelta:0.0}%)")
            : null;

        string? needText = filledNeeds is { Count: > 0 } needs
            ? needs.Count == 1
                ? $"Fills missing {needs[0].ToDisplayName()}"
                : $"Fills missing {needs[0].ToDisplayName()} & {needs[1].ToDisplayName()}"
            : null;

        return (edgeText, needText) switch
        {
            (not null, not null) => $"{edgeText} \u00b7 {needText}",
            (not null, null) => $"{edgeText} \u00b7 {hero.CoachingHook}",
            (null, not null) => $"{needText} \u00b7 {hero.CoachingHook}",
            _ => hero.CoachingHook,
        };
    }

    public static string For(
        DraftBoard board,
        HeroSnapshot hero,
        DraftEdgeHighlight? strongestEdge = null,
        IReadOnlyList<PlaystyleTrait>? filledNeeds = null)
    {
        ArgumentNullException.ThrowIfNull(board);

        return board.HasPicks
            ? DraftEdge(hero, strongestEdge, filledNeeds)
            : PatchMetaFit(hero);
    }

    public static string WithNearMatchPrefix(string note, string? relaxedFilterLabel) =>
        string.IsNullOrWhiteSpace(relaxedFilterLabel)
            ? note
            : $"[Near-match: relaxed {relaxedFilterLabel}] \u00b7 {note}";

    public static string WinRateDeltaLabel(HeroSnapshot hero)
    {
        ArgumentNullException.ThrowIfNull(hero);

        var delta = hero.Meta.WinRate - 50.0;
        var sign = delta >= 0 ? "+" : string.Empty;
        return $"{sign}{delta.ToString("0.0", CultureInfo.InvariantCulture)}% WR";
    }

    public static string EdgeBadge(
        DraftBoard board,
        HeroSnapshot hero,
        DraftEdgeHighlight? strongestEdge,
        double teamNeedBonus)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(hero);

        if (!board.HasPicks)
        {
            return WinRateDeltaLabel(hero);
        }

        if (strongestEdge is { } edge && edge.SmoothedDelta >= RecommendationEngine.SignificantEdgeThreshold)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"+{edge.SmoothedDelta:0.0}% {(edge.IsVs ? "vs" : "with")}");
        }

        if (teamNeedBonus > 0.0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"+{teamNeedBonus:0.0} need");
        }

        return WinRateDeltaLabel(hero);
    }
}

public readonly record struct DraftEdgeHighlight(
    bool IsVs,
    int OtherHeroId,
    string OtherHeroName,
    double SmoothedDelta);
