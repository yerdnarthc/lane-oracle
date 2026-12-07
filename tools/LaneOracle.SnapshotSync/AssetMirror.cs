using System.Net;
using System.Security.Cryptography;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.SnapshotSync;

public sealed record AssetMirrorTarget(
    string RelativePath,
    string SourceUrl,
    bool AllowMissingOnNotFound = false);

public sealed record AssetMirrorPlan(
    IReadOnlyDictionary<string, AssetManifestEntry> Entries,
    IReadOnlyList<(string StagedFilePath, string DestinationPath)> StagedMoves,
    string StagingDirectory,
    int DownloadedCount,
    int SkippedCount,
    IReadOnlySet<string>? MissingRelativePaths = null) : IDisposable
{
    public void Commit()
    {
        foreach (var (stagedFilePath, destinationPath) in StagedMoves)
        {
            var destDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            File.Move(stagedFilePath, destinationPath, overwrite: true);
        }
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(StagingDirectory))
            {
                Directory.Delete(StagingDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best-effort temp cleanup.
        }
    }
}

/// <summary>
/// Incrementally mirrors hero portraits, minimap icons, and innate ability icons into a staging folder
/// before atomic commit, skipping missing-change files via ETag/Last-Modified and SHA-256 comparison.
/// </summary>
public sealed class AssetMirror(UpstreamSnapshotClient client, SnapshotSyncOptions options)
{
    public const long MaxCloudflarePagesFileBytes = 25L * 1024L * 1024L;
    public const int MaxCloudflarePagesFileCount = 20_000;

    public async Task<AssetMirrorPlan> StageAsync(
        IReadOnlyList<AssetMirrorTarget> targets,
        string assetsRootDirectory,
        IReadOnlyDictionary<string, AssetManifestEntry>? previousEntries,
        CancellationToken cancellationToken = default,
        AssetMirrorTarget? fallbackOnMissing = null)
    {
        if (targets.Count >= MaxCloudflarePagesFileCount)
        {
            throw new InvalidOperationException(
                $"Asset mirror target count ({targets.Count}) exceeds Cloudflare Pages limit ({MaxCloudflarePagesFileCount}).");
        }

        Directory.CreateDirectory(assetsRootDirectory);
        var stagingDir = Path.Combine(
            assetsRootDirectory,
            ".staging-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stagingDir);

        var entries = new Dictionary<string, AssetManifestEntry>(StringComparer.Ordinal);
        var stagedMoves = new List<(string StagedFilePath, string DestinationPath)>();
        var downloaded = 0;
        var skipped = 0;

        try
        {
            using var gate = new SemaphoreSlim(8);
            var tasks = targets.Select(async target =>
            {
                await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    return await StageSingleAsync(
                            target,
                            assetsRootDirectory,
                            stagingDir,
                            previousEntries,
                            cancellationToken)
                        .ConfigureAwait(false);
                }
                finally
                {
                    gate.Release();
                }
            });

            var results = await Task.WhenAll(tasks).ConfigureAwait(false);
            var missingPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var result in results)
            {
                if (result.IsMissing)
                {
                    missingPaths.Add(result.NormalizedRelativePath);
                    continue;
                }

                entries[result.NormalizedRelativePath] = result.Entry!;
                if (result.StagedMove is { } move)
                {
                    stagedMoves.Add(move);
                    downloaded++;
                }
                else
                {
                    skipped++;
                }
            }

            if (missingPaths.Count > 0 && fallbackOnMissing is not null)
            {
                var fallbackResult = await StageSingleAsync(
                        fallbackOnMissing,
                        assetsRootDirectory,
                        stagingDir,
                        previousEntries,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (!fallbackResult.IsMissing && fallbackResult.Entry is not null)
                {
                    entries[fallbackResult.NormalizedRelativePath] = fallbackResult.Entry;
                    if (fallbackResult.StagedMove is { } move)
                    {
                        stagedMoves.Add(move);
                        downloaded++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }

            return new AssetMirrorPlan(entries, stagedMoves, stagingDir, downloaded, skipped, missingPaths);
        }
        catch
        {
            try
            {
                if (Directory.Exists(stagingDir))
                {
                    Directory.Delete(stagingDir, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best-effort temp cleanup.
            }

            throw;
        }
    }

    private sealed record StagedAssetResult(
        string NormalizedRelativePath,
        AssetManifestEntry? Entry,
        (string StagedFilePath, string DestinationPath)? StagedMove,
        bool IsMissing = false);

    private async Task<StagedAssetResult> StageSingleAsync(
        AssetMirrorTarget target,
        string assetsRootDirectory,
        string stagingDir,
        IReadOnlyDictionary<string, AssetManifestEntry>? previousEntries,
        CancellationToken cancellationToken)
    {
        var normalizedRel = target.RelativePath.Replace('\\', '/');
        var subPath = normalizedRel.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)
            ? normalizedRel["assets/".Length..]
            : normalizedRel;
        var destinationPath = Path.Combine(
            assetsRootDirectory,
            subPath.Replace('/', Path.DirectorySeparatorChar));

        AssetManifestEntry? previous = null;
        previousEntries?.TryGetValue(normalizedRel, out previous);

        var fileExists = File.Exists(destinationPath);

        using var response = await client.SendWithRetryAsync(() =>
        {
            var req = new HttpRequestMessage(HttpMethod.Get, target.SourceUrl);
            if (fileExists && previous is not null)
            {
                if (!string.IsNullOrWhiteSpace(previous.ETag))
                {
                    req.Headers.TryAddWithoutValidation("If-None-Match", previous.ETag);
                }

                if (!string.IsNullOrWhiteSpace(previous.LastModified))
                {
                    req.Headers.TryAddWithoutValidation("If-Modified-Since", previous.LastModified);
                }
            }

            return req;
        }, cancellationToken, allowNotFound: target.AllowMissingOnNotFound).ConfigureAwait(false);

        if (target.AllowMissingOnNotFound && response.StatusCode == HttpStatusCode.NotFound)
        {
            return new StagedAssetResult(normalizedRel, null, null, IsMissing: true);
        }

        if (response.StatusCode == HttpStatusCode.NotModified && fileExists && previous is not null)
        {
            return new StagedAssetResult(normalizedRel, previous, null);
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (bytes.LongLength > MaxCloudflarePagesFileBytes)
        {
            throw new UpstreamFetchException(
                $"Asset '{target.SourceUrl}' ({bytes.LongLength} bytes) exceeds Cloudflare Pages 25 MiB per-file limit.");
        }

        var sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var etag = response.Headers.ETag?.ToString();
        var lastModified = response.Content.Headers.LastModified?.ToString("R");

        string? existingSha256 = previous?.Sha256;
        if (fileExists && string.IsNullOrEmpty(existingSha256))
        {
            var existingBytes = await File.ReadAllBytesAsync(destinationPath, cancellationToken).ConfigureAwait(false);
            existingSha256 = Convert.ToHexStringLower(SHA256.HashData(existingBytes));
        }

        var isUnchanged = fileExists &&
            !string.IsNullOrEmpty(existingSha256) &&
            string.Equals(existingSha256, sha256, StringComparison.OrdinalIgnoreCase);

        var manifestEntry = new AssetManifestEntry
        {
            Sha256 = sha256,
            ETag = etag ?? (isUnchanged ? previous?.ETag : null),
            LastModified = lastModified ?? (isUnchanged ? previous?.LastModified : null),
        };

        if (isUnchanged)
        {
            return new StagedAssetResult(normalizedRel, manifestEntry, null);
        }

        var stagedPath = Path.Combine(stagingDir, Guid.NewGuid().ToString("N") + ".bin");
        await File.WriteAllBytesAsync(stagedPath, bytes, cancellationToken).ConfigureAwait(false);
        return new StagedAssetResult(normalizedRel, manifestEntry, (stagedPath, destinationPath));
    }

    public string ResolveSteamCdnUrl(string relativePath)
    {
        var trimmed = relativePath.Trim().TrimEnd('?');
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var baseUrl = options.SteamCdnBaseUrl.TrimEnd('/');
        var path = trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
        return baseUrl + path;
    }
}
