namespace LaneOracle.Web.Prototype;

// THROWAWAY PROTOTYPE STATE — In-memory only (no localStorage/persistence per prototype skill rules).

public sealed record ProtoRecommendation(
    ProtoHero Hero,
    double Score,
    bool IsFlexFit,
    bool IsNearMatchFallback,
    string CoachingNote,
    string EdgeBadge
);

public sealed class PrototypeState
{
    // Draft Board (up to 4 Allied Picks, 5 Enemy Picks, unlimited Banned Heroes)
    public List<ProtoHero> AlliedPicks { get; } = [];
    public List<ProtoHero> EnemyPicks { get; } = [];
    public List<ProtoHero> BannedHeroes { get; } = [];

    // Active input target & search query
    public DraftSlotKind ActiveTarget { get; set; } = DraftSlotKind.Enemy;
    public string SearchQuery { get; set; } = "";

    // Filtering criteria
    public Position SelectedPosition { get; set; } = Position.Any;
    public PrimaryAttribute SelectedAttribute { get; set; } = PrimaryAttribute.Any;
    public HashSet<PlaystyleTrait> SelectedTraits { get; } = [];
    public int MaxComplexity { get; set; } = 3; // 1..3
    public bool NoMicroOnly { get; set; }
    public bool ComfortPoolOnly { get; set; }

    // Personal Hero Pool (pre-seeded sample exclusions & comfort stars in-memory)
    public HashSet<string> PersonalExclusions { get; } = [];
    public HashSet<string> ComfortPool { get; } = ["axe", "earthshaker", "juggernaut", "crystal_maiden", "mars", "zeus"];

    public IEnumerable<ProtoHero> SearchMatches()
    {
        var q = SearchQuery.Trim();
        var usedIds = UsedHeroIds();
        var available = PrototypeDraftData.Heroes.Where(h => !usedIds.Contains(h.Id));

        if (string.IsNullOrEmpty(q))
            return available.Take(8);

        return available
            .Where(h => h.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                     || h.ShortCode.Equals(q, StringComparison.OrdinalIgnoreCase)
                     || h.Aliases.Any(a => a.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .Take(8);
    }

    public HashSet<string> UsedHeroIds()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in AlliedPicks) set.Add(h.Id);
        foreach (var h in EnemyPicks) set.Add(h.Id);
        foreach (var h in BannedHeroes) set.Add(h.Id);
        return set;
    }

    public bool TryAddHero(ProtoHero hero, DraftSlotKind? targetOverride = null)
    {
        if (UsedHeroIds().Contains(hero.Id)) return false;
        var target = targetOverride ?? ActiveTarget;

        switch (target)
        {
            case DraftSlotKind.Ally when AlliedPicks.Count < 4:
                AlliedPicks.Add(hero);
                break;
            case DraftSlotKind.Enemy when EnemyPicks.Count < 5:
                EnemyPicks.Add(hero);
                break;
            case DraftSlotKind.Ban:
                BannedHeroes.Add(hero);
                break;
            default:
                return false;
        }

        SearchQuery = "";
        return true;
    }

    public void RemoveHero(string heroId)
    {
        AlliedPicks.RemoveAll(h => h.Id == heroId);
        EnemyPicks.RemoveAll(h => h.Id == heroId);
        BannedHeroes.RemoveAll(h => h.Id == heroId);
    }

    public void ToggleExclusion(string heroId)
    {
        if (!PersonalExclusions.Add(heroId))
            PersonalExclusions.Remove(heroId);
    }

    public void ToggleComfort(string heroId)
    {
        if (!ComfortPool.Add(heroId))
            ComfortPool.Remove(heroId);
    }

    public void ToggleTrait(PlaystyleTrait trait)
    {
        if (!SelectedTraits.Add(trait))
            SelectedTraits.Remove(trait);
    }

    public void LoadSampleDraft()
    {
        ClearDraft();
        EnemyPicks.Add(PrototypeDraftData.Heroes.First(h => h.Id == "phantom_assassin"));
        EnemyPicks.Add(PrototypeDraftData.Heroes.First(h => h.Id == "sniper"));
        AlliedPicks.Add(PrototypeDraftData.Heroes.First(h => h.Id == "crystal_maiden"));
        BannedHeroes.Add(PrototypeDraftData.Heroes.First(h => h.Id == "puck"));
    }

    public void ClearDraft()
    {
        AlliedPicks.Clear();
        EnemyPicks.Clear();
        BannedHeroes.Clear();
        SearchQuery = "";
    }

    public void ResetFilters()
    {
        SelectedPosition = Position.Any;
        SelectedAttribute = PrimaryAttribute.Any;
        SelectedTraits.Clear();
        MaxComplexity = 3;
        NoMicroOnly = false;
        ComfortPoolOnly = false;
    }

    public bool HasPositionOverlapWarning()
    {
        if (SelectedPosition == Position.Any) return false;
        return AlliedPicks.Any(a => a.PrimaryPosition == SelectedPosition);
    }

    public string? GetPositionOverlapHeroNames()
    {
        if (SelectedPosition == Position.Any) return null;
        var names = AlliedPicks.Where(a => a.PrimaryPosition == SelectedPosition).Select(a => a.Name).ToArray();
        return names.Length > 0 ? string.Join(", ", names) : null;
    }

    public (IReadOnlyList<ProtoRecommendation> Items, bool UsedNearMatchFallback, int StrictCount) GetRecommendations(int limit = 8)
    {
        var usedIds = UsedHeroIds();
        var strict = PrototypeDraftData.Heroes
            .Where(h => !usedIds.Contains(h.Id))
            .Where(h => !PersonalExclusions.Contains(h.Id))
            .Where(h => !ComfortPoolOnly || ComfortPool.Contains(h.Id))
            .Where(h => SelectedAttribute == PrimaryAttribute.Any || h.Attribute == SelectedAttribute)
            .Where(h => h.Complexity <= MaxComplexity)
            .Where(h => !NoMicroOnly || !h.HasMicro)
            .Where(h => SelectedPosition == Position.Any || h.PrimaryPosition == SelectedPosition || h.FlexPositions.Contains(SelectedPosition))
            .Where(h => SelectedTraits.Count == 0 || SelectedTraits.All(t => h.Traits.Contains(t)))
            .Select(h => ScoreHero(h, isFallback: false))
            .OrderByDescending(r => r.Score)
            .Take(limit)
            .ToList();

        if (strict.Count >= 3)
            return (strict, false, strict.Count);

        // <3 near-match fallback: keep Position & Draft Board & Exclusions, relax Traits/Attribute/Complexity
        var strictIds = strict.Select(s => s.Hero.Id).ToHashSet();
        var fallback = PrototypeDraftData.Heroes
            .Where(h => !usedIds.Contains(h.Id) && !strictIds.Contains(h.Id))
            .Where(h => !PersonalExclusions.Contains(h.Id))
            .Where(h => SelectedPosition == Position.Any || h.PrimaryPosition == SelectedPosition || h.FlexPositions.Contains(SelectedPosition))
            .Select(h => ScoreHero(h, isFallback: true))
            .OrderByDescending(r => r.Score)
            .Take(Math.Max(0, limit - strict.Count))
            .ToList();

        var combined = strict.Concat(fallback).ToList();
        return (combined, fallback.Count > 0, strict.Count);
    }

    private ProtoRecommendation ScoreHero(ProtoHero hero, bool isFallback)
    {
        var score = hero.BaseWinRate;
        var isFlex = SelectedPosition != Position.Any && hero.PrimaryPosition != SelectedPosition;
        if (isFlex) score -= 1.6;
        if (ComfortPool.Contains(hero.Id)) score += 0.6;

        double bestCounter = 0;
        ProtoHero? counteredEnemy = null;
        foreach (var enemy in EnemyPicks)
        {
            if (hero.CounterEdges.TryGetValue(enemy.Id, out var edge))
            {
                score += edge * 1.4;
                if (edge > bestCounter)
                {
                    bestCounter = edge;
                    counteredEnemy = enemy;
                }
            }
        }

        double bestSynergy = 0;
        ProtoHero? synergyAlly = null;
        foreach (var ally in AlliedPicks)
        {
            if (hero.SynergyEdges.TryGetValue(ally.Id, out var edge))
            {
                score += edge * 1.1;
                if (edge > bestSynergy)
                {
                    bestSynergy = edge;
                    synergyAlly = ally;
                }
            }
        }

        // Team-need balance bonus when allies lack frontline or hard CC
        string? needNote = null;
        if (AlliedPicks.Count > 0)
        {
            var allyHasHardCc = AlliedPicks.Any(a => a.Traits.Contains(PlaystyleTrait.HardCC));
            var allyHasFrontline = AlliedPicks.Any(a => a.Traits.Contains(PlaystyleTrait.Frontline));
            if (!allyHasHardCc && hero.Traits.Contains(PlaystyleTrait.HardCC))
            {
                score += 1.5;
                needNote = "adds Hard CC your draft lacks";
            }
            else if (!allyHasFrontline && hero.Traits.Contains(PlaystyleTrait.Frontline))
            {
                score += 1.4;
                needNote = "anchors Frontline your draft lacks";
            }
        }

        // Build concise 1-line Coaching Note
        string note;
        string badge;
        if (EnemyPicks.Count == 0 && AlliedPicks.Count == 0 && BannedHeroes.Count == 0)
        {
            note = $"Patch meta fit · {hero.DefaultHook}";
            badge = $"{hero.BaseWinRate:0.0}% WR";
        }
        else
        {
            var parts = new List<string>();
            if (counteredEnemy is not null)
                parts.Add($"Counters {counteredEnemy.Name} (+{bestCounter:0.1}%)");
            if (synergyAlly is not null)
                parts.Add($"Pairs with {synergyAlly.Name}");
            if (needNote is not null)
                parts.Add(needNote);
            if (parts.Count == 0)
                parts.Add(hero.DefaultHook);

            if (isFlex)
                parts.Add($"Flex {FormatPosition(SelectedPosition)}");
            if (SelectedPosition != Position.Any && AlliedPicks.Any(a => a.PrimaryPosition == SelectedPosition))
                parts.Add($"⚠ {FormatPosition(SelectedPosition)} overlap");

            note = string.Join(" · ", parts);
            badge = counteredEnemy is not null
                ? $"+{bestCounter:0.1}% vs {counteredEnemy.ShortCode}"
                : synergyAlly is not null
                    ? $"+{bestSynergy:0.1}% w/ {synergyAlly.ShortCode}"
                    : $"{hero.BaseWinRate:0.0}% WR";
        }

        if (isFallback)
            note = $"[Near-match] {note}";

        return new ProtoRecommendation(hero, score, isFlex, isFallback, note, badge);
    }

    public static string FormatPosition(Position pos) => pos switch
    {
        Position.Any => "Any",
        Position.Pos1 => "Pos 1",
        Position.Pos2 => "Pos 2",
        Position.Pos3 => "Pos 3",
        Position.Pos4 => "Pos 4",
        Position.Pos5 => "Pos 5",
        _ => "Any"
    };

    public static string FormatPositionLong(Position pos) => pos switch
    {
        Position.Any => "Any Position",
        Position.Pos1 => "Pos 1 (Carry)",
        Position.Pos2 => "Pos 2 (Mid)",
        Position.Pos3 => "Pos 3 (Offlane)",
        Position.Pos4 => "Pos 4 (Soft Sup)",
        Position.Pos5 => "Pos 5 (Hard Sup)",
        _ => "Any"
    };

    public static string AttributeColorClass(PrimaryAttribute attr) => attr switch
    {
        PrimaryAttribute.Strength => "border-gb-red text-gb-red",
        PrimaryAttribute.Agility => "border-gb-green text-gb-green",
        PrimaryAttribute.Intelligence => "border-gb-blue text-gb-blue",
        PrimaryAttribute.Universal => "border-gb-purple text-gb-purple",
        _ => "border-gb-border text-gb-muted"
    };

    public static string AttributeShort(PrimaryAttribute attr) => attr switch
    {
        PrimaryAttribute.Strength => "STR",
        PrimaryAttribute.Agility => "AGI",
        PrimaryAttribute.Intelligence => "INT",
        PrimaryAttribute.Universal => "UNI",
        _ => "ANY"
    };
}
