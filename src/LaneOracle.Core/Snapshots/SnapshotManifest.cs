using System.Text.Json.Serialization;

namespace LaneOracle.Core.Snapshots;

/// <summary>
/// Manifest describing the current content-hashed static snapshots and mirrored icon assets.
/// </summary>
public sealed record SnapshotManifest
{
    public const string TrailingFallbackStatsWindow = "trailing-14d-fallback";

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

    [JsonIgnore]
    public bool IsEarlyMetaFallback => IsEarlyMetaFallbackWindow(StatsWindow);

    public static bool IsEarlyMetaFallbackWindow(string? statsWindow) =>
        string.Equals(statsWindow, TrailingFallbackStatsWindow, StringComparison.OrdinalIgnoreCase);

    public string GetHeroesUri() => BuildPayloadUri(HeroesFile);

    public string GetMatchupsUri() => BuildPayloadUri(MatchupsFile);

    private string BuildPayloadUri(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new InvalidDataException("Snapshot manifest is missing a payload file path.");
        }

        var trimmed = fileName.Trim();
        if (trimmed.StartsWith("//", StringComparison.Ordinal)
            || Uri.TryCreate(trimmed, UriKind.Absolute, out _)
            || trimmed.Contains("..", StringComparison.Ordinal)
            || trimmed.Contains('\\', StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Snapshot manifest payload path '{fileName}' is invalid.");
        }

        var normalized = trimmed.TrimStart('/');
        if (!normalized.StartsWith("data/", StringComparison.OrdinalIgnoreCase))
        {
            normalized = $"data/{normalized}";
        }

        if (string.IsNullOrWhiteSpace(SnapshotHash))
        {
            return normalized;
        }

        var separator = normalized.Contains('?', StringComparison.Ordinal) ? "&v=" : "?v=";
        return $"{normalized}{separator}{Uri.EscapeDataString(SnapshotHash.Trim())}";
    }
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
