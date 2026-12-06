using System.Text.Json.Serialization;

namespace LaneOracle.SnapshotSync;

public sealed class UpstreamFetchException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed record PatchNotesListResponse
{
    [JsonPropertyName("patches")]
    public IReadOnlyList<PatchNoteEntry> Patches { get; init; } = Array.Empty<PatchNoteEntry>();
}

public sealed record PatchNoteEntry
{
    [JsonPropertyName("patch_number")]
    public string PatchNumber { get; init; } = string.Empty;

    [JsonPropertyName("patch_name")]
    public string PatchName { get; init; } = string.Empty;

    [JsonPropertyName("patch_timestamp")]
    public long PatchTimestamp { get; init; }
}

public sealed record ValveHeroListResponse
{
    [JsonPropertyName("result")]
    public ValveHeroListResult? Result { get; init; }
}

public sealed record ValveHeroListResult
{
    [JsonPropertyName("data")]
    public ValveHeroListData? Data { get; init; }
}

public sealed record ValveHeroListData
{
    [JsonPropertyName("heroes")]
    public IReadOnlyList<ValveHeroListItem> Heroes { get; init; } = Array.Empty<ValveHeroListItem>();
}

public sealed record ValveHeroListItem
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("name_loc")]
    public string NameLoc { get; init; } = string.Empty;

    [JsonPropertyName("primary_attr")]
    public int PrimaryAttr { get; init; }

    [JsonPropertyName("complexity")]
    public int Complexity { get; init; }
}

public sealed record ValveHeroDataResponse
{
    [JsonPropertyName("result")]
    public ValveHeroDataResult? Result { get; init; }
}

public sealed record ValveHeroDataResult
{
    [JsonPropertyName("data")]
    public ValveHeroDataContainer? Data { get; init; }
}

public sealed record ValveHeroDataContainer
{
    [JsonPropertyName("heroes")]
    public IReadOnlyList<ValveHeroDataItem> Heroes { get; init; } = Array.Empty<ValveHeroDataItem>();
}

public sealed record ValveHeroDataItem
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("abilities")]
    public IReadOnlyList<ValveAbilityItem> Abilities { get; init; } = Array.Empty<ValveAbilityItem>();
}

public sealed record ValveAbilityItem
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("name_loc")]
    public string NameLoc { get; init; } = string.Empty;

    [JsonPropertyName("desc_loc")]
    public string DescLoc { get; init; } = string.Empty;

    [JsonPropertyName("ability_is_innate")]
    public bool AbilityIsInnate { get; init; }
}

public sealed record DotaConstantsHero
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("localized_name")]
    public string LocalizedName { get; init; } = string.Empty;

    [JsonPropertyName("img")]
    public string Img { get; init; } = string.Empty;

    [JsonPropertyName("icon")]
    public string Icon { get; init; } = string.Empty;

    [JsonPropertyName("roles")]
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}

public sealed record OpenDotaHeroStat
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("1_pick")]
    public long HeraldPicks { get; init; }

    [JsonPropertyName("1_win")]
    public long HeraldWins { get; init; }

    [JsonPropertyName("2_pick")]
    public long GuardianPicks { get; init; }

    [JsonPropertyName("2_win")]
    public long GuardianWins { get; init; }

    [JsonPropertyName("3_pick")]
    public long CrusaderPicks { get; init; }

    [JsonPropertyName("3_win")]
    public long CrusaderWins { get; init; }

    [JsonPropertyName("4_pick")]
    public long ArchonPicks { get; init; }

    [JsonPropertyName("4_win")]
    public long ArchonWins { get; init; }

    [JsonPropertyName("5_pick")]
    public long LegendPicks { get; init; }

    [JsonPropertyName("5_win")]
    public long LegendWins { get; init; }

    [JsonPropertyName("6_pick")]
    public long AncientPicks { get; init; }

    [JsonPropertyName("6_win")]
    public long AncientWins { get; init; }

    public long TotalHeraldToAncientPicks =>
        HeraldPicks + GuardianPicks + CrusaderPicks + ArchonPicks + LegendPicks + AncientPicks;

    public long TotalHeraldToAncientWins =>
        HeraldWins + GuardianWins + CrusaderWins + ArchonWins + LegendWins + AncientWins;
}

public sealed record OpenDotaExplorerResponse<TRow>
{
    [JsonPropertyName("rows")]
    public IReadOnlyList<TRow> Rows { get; init; } = Array.Empty<TRow>();
}

public sealed record MatchCountRow
{
    [JsonPropertyName("match_count")]
    public long MatchCount { get; init; }
}

public sealed record PairwiseMatchRow
{
    [JsonPropertyName("hero_id")]
    public int HeroId { get; init; }

    [JsonPropertyName("other_hero_id")]
    public int OtherHeroId { get; init; }

    [JsonPropertyName("relation")]
    public string Relation { get; init; } = string.Empty;

    [JsonPropertyName("matches")]
    public long Matches { get; init; }

    [JsonPropertyName("wins")]
    public long Wins { get; init; }
}
