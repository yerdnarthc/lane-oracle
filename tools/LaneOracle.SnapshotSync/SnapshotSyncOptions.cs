namespace LaneOracle.SnapshotSync;

public sealed record SnapshotSyncOptions
{
    public string DataOutputDirectory { get; init; } = Path.Combine("src", "LaneOracle.Web", "wwwroot", "data");

    public string AssetsOutputDirectory { get; init; } = Path.Combine("src", "LaneOracle.Web", "wwwroot", "assets");

    public string CuratedMetadataPath { get; init; } = Path.Combine("tools", "LaneOracle.SnapshotSync", "Data", "curated-heroes.json");

    public bool Force { get; init; }

    public bool ValidateOnly { get; init; }

    public long PostPatchMatchFloor { get; init; } = 50_000;

    public int FallbackWindowDays { get; init; } = 14;

    public int MaxPairwiseWindowDays { get; init; } = 1;

    public TimeSpan SmartSkipMaxAge { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan ExplorerChunkDuration { get; init; } = TimeSpan.FromHours(6);

    public int MaxRetries { get; init; } = 4;

    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(250);

    public TimeSpan RateLimitRetryDelay { get; init; } = TimeSpan.FromSeconds(20);

    public TimeSpan RateLimitCooldown { get; init; } = TimeSpan.FromSeconds(61);

    public string PatchNotesListUrl { get; init; } = "https://www.dota2.com/datafeed/patchnoteslist";

    public string ValveHeroListUrl { get; init; } = "https://www.dota2.com/datafeed/herolist?language=english";

    public string ValveHeroDataBaseUrl { get; init; } = "https://www.dota2.com/datafeed/herodata";

    public string DotaConstantsHeroesUrl { get; init; } =
        "https://raw.githubusercontent.com/odota/dotaconstants/master/build/heroes.json";

    public string OpenDotaHeroStatsUrl { get; init; } = "https://api.opendota.com/api/heroStats";

    public string OpenDotaExplorerBaseUrl { get; init; } = "https://api.opendota.com/api/explorer";

    public string SteamCdnBaseUrl { get; init; } = "https://cdn.cloudflare.steamstatic.com";
}

public sealed record SyncResult
{
    public bool Skipped { get; init; }

    public string Patch { get; init; } = string.Empty;

    public string StatsWindow { get; init; } = string.Empty;

    public long SampleSize { get; init; }

    public int HeroCount { get; init; }

    public int UncuratedFallbackCount { get; init; }

    public int AssetsDownloaded { get; init; }

    public int AssetsSkipped { get; init; }

    public string? ManifestPath { get; init; }

    public string? HeroesPath { get; init; }

    public string? MatchupsPath { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
