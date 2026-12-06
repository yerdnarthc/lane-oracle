namespace LaneOracle.Core.Snapshots;

/// <summary>
/// Manifest describing the current content-hashed static snapshots and mirrored icon assets.
/// </summary>
public sealed record SnapshotManifest
{
    public int SchemaVersion { get; init; } = 1;

    public string Patch { get; init; } = string.Empty;

    public long PatchTimestamp { get; init; }

    public string StatsWindow { get; init; } = string.Empty;

    public long SampleSize { get; init; }

    public DateTimeOffset GeneratedAt { get; init; }

    public string SnapshotHash { get; init; } = string.Empty;

    public string HeroesFile { get; init; } = string.Empty;

    public string MatchupsFile { get; init; } = string.Empty;

    public int AssetCount { get; init; }

    public IReadOnlyDictionary<string, AssetManifestEntry> Assets { get; init; } =
        new Dictionary<string, AssetManifestEntry>(StringComparer.Ordinal);
}

/// <summary>
/// Integrity and HTTP cache metadata for one mirrored static icon file.
/// </summary>
public sealed record AssetManifestEntry
{
    public string Sha256 { get; init; } = string.Empty;

    public string? ETag { get; init; }

    public string? LastModified { get; init; }
}
