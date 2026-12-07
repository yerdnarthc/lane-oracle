using System.Security.Cryptography;
using System.Text.Json;
using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.SnapshotSync;

public sealed class SnapshotSyncPipeline(
    HttpClient httpClient,
    SnapshotSyncOptions options,
    TimeProvider? timeProvider = null,
    TextWriter? log = null)
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private readonly TextWriter _log = log ?? Console.Out;

    public async Task<SyncResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var warnings = new List<string>();

        // 1. Validate curated metadata first so malformed metadata always aborts without network or disk writes.
        var curatedCatalog = CuratedMetadataLoader.LoadAndValidate(options.CuratedMetadataPath);
        if (options.ValidateOnly)
        {
            _log.WriteLine($"Validated {curatedCatalog.Heroes.Count} curated heroes in '{options.CuratedMetadataPath}'.");
            return new SyncResult
            {
                Skipped = true,
                HeroCount = curatedCatalog.Heroes.Count,
                Warnings = warnings,
            };
        }

        var client = new UpstreamSnapshotClient(httpClient, options);
        var now = _timeProvider.GetUtcNow();

        // 2. Poll patchnoteslist first.
        var latestPatch = await client.GetLatestPatchAsync(cancellationToken).ConfigureAwait(false);
        var manifestPath = Path.Combine(options.DataOutputDirectory, "manifest.json");
        var existingManifest = TryLoadExistingManifest(manifestPath, warnings);

        // 3. Smart-skip unless patch changed, manifest is >= 24h old, files are missing, or forced.
        if (!options.Force && existingManifest is not null && CanSmartSkip(existingManifest, latestPatch.PatchNumber, now))
        {
            _log.WriteLine(
                $"Smart-skip: patch '{latestPatch.PatchNumber}' unchanged and manifest is {(now - existingManifest.GeneratedAt).TotalHours:F1}h old (< {options.SmartSkipMaxAge.TotalHours:F0}h).");
            return new SyncResult
            {
                Skipped = true,
                Patch = existingManifest.Patch,
                StatsWindow = existingManifest.StatsWindow,
                SampleSize = existingManifest.SampleSize,
                ManifestPath = manifestPath,
                HeroesPath = Path.Combine(options.DataOutputDirectory, existingManifest.HeroesFile),
                MatchupsPath = Path.Combine(options.DataOutputDirectory, existingManifest.MatchupsFile),
                Warnings = warnings,
            };
        }

        // 4. Fetch upstream hero & stat feeds.
        var valveHeroes = await client.GetValveHeroListAsync(cancellationToken).ConfigureAwait(false);
        var dotaConstants = await client.GetDotaConstantsHeroesAsync(cancellationToken).ConfigureAwait(false);
        var heroStats = await client.GetOpenDotaHeroStatsAsync(cancellationToken).ConfigureAwait(false);
        var statsById = heroStats.ToDictionary(s => s.Id);
        var curatedById = curatedCatalog.Heroes.ToDictionary(h => h.Id);

        var heroDataById = await FetchAllHeroDataAsync(client, valveHeroes, cancellationToken).ConfigureAwait(false);

        // 5. Determine post-patch vs trailing-14d-fallback window using bounded chunked counts.
        var nowUnix = now.ToUnixTimeSeconds();
        var fallbackStartUnix = now.AddDays(-options.FallbackWindowDays).ToUnixTimeSeconds();
        var pairwiseFloorUnix = now.AddDays(-options.MaxPairwiseWindowDays).ToUnixTimeSeconds();
        var postPatchCountStart = Math.Max(latestPatch.PatchTimestamp, fallbackStartUnix);
        var postPatchCount = await client.GetPublicMatchCountRangeAsync(
                postPatchCountStart,
                nowUnix,
                stopAtCount: options.PostPatchMatchFloor,
                cancellationToken)
            .ConfigureAwait(false);

        string statsWindow;
        long windowStartUnix;
        long sampleSize;

        if (postPatchCount >= options.PostPatchMatchFloor)
        {
            statsWindow = "patch";
            windowStartUnix = Math.Max(latestPatch.PatchTimestamp, pairwiseFloorUnix);
            sampleSize = postPatchCount;
        }
        else
        {
            statsWindow = "trailing-14d-fallback";
            windowStartUnix = Math.Max(fallbackStartUnix, pairwiseFloorUnix);
            sampleSize = await client.GetPublicMatchCountRangeAsync(
                    windowStartUnix,
                    nowUnix,
                    stopAtCount: null,
                    cancellationToken)
                .ConfigureAwait(false);
            var fallbackWarning =
                $"Post-patch Herald-Ancient matches ({postPatchCount}) below floor ({options.PostPatchMatchFloor}); using trailing-{options.FallbackWindowDays}d fallback ({sampleSize} matches).";
            warnings.Add(fallbackWarning);
            _log.WriteLine($"WARN: {fallbackWarning}");
        }

        // 6. Chunked explorer queries for pairwise matchup/synergy deltas.
        var pairwiseRows = await FetchPairwiseChunksAsync(client, windowStartUnix, nowUnix, cancellationToken)
            .ConfigureAwait(false);

        // 7. Assemble HeroSnapshot list, asset mirror targets, and baseline win rates.
        var assetMirror = new AssetMirror(client, options);
        var heroes = new List<HeroSnapshot>(valveHeroes.Count);
        var assetTargets = new List<AssetMirrorTarget>(valveHeroes.Count * 3);
        var baselineWinRates = new Dictionary<int, double>(valveHeroes.Count);
        var uncuratedFallbacks = 0;

        foreach (var valveHero in valveHeroes.OrderBy(h => h.Id))
        {
            var slug = StripHeroPrefix(valveHero.Name);
            dotaConstants.TryGetValue(valveHero.Id, out var dcHero);

            if (!curatedById.TryGetValue(valveHero.Id, out var curated))
            {
                curated = CuratedMetadataLoader.DeriveFallbackEntry(
                    valveHero.Id,
                    slug,
                    valveHero.Complexity,
                    dcHero?.Roles);
                uncuratedFallbacks++;
                var warning =
                    $"Hero {valveHero.Id} ({valveHero.NameLoc}) is missing from curated metadata; generated safe fallback entry.";
                warnings.Add(warning);
                _log.WriteLine($"WARN: {warning}");
            }

            var winRate = 50.0;
            long matches = 0;
            if (statsById.TryGetValue(valveHero.Id, out var stat) && stat.TotalHeraldToAncientPicks > 0)
            {
                matches = stat.TotalHeraldToAncientPicks;
                winRate = Math.Round((stat.TotalHeraldToAncientWins / (double)matches) * 100.0, 2, MidpointRounding.AwayFromZero);
            }

            baselineWinRates[valveHero.Id] = winRate;

            var portraitRel = $"assets/heroes/{slug}.png";
            var minimapRel = $"assets/minimap/{slug}.png";

            var portraitUrl = assetMirror.ResolveSteamCdnUrl(
                !string.IsNullOrWhiteSpace(dcHero?.Img)
                    ? dcHero.Img
                    : $"/apps/dota2/images/dota_react/heroes/{slug}.png");
            var minimapUrl = assetMirror.ResolveSteamCdnUrl(
                !string.IsNullOrWhiteSpace(dcHero?.Icon)
                    ? dcHero.Icon
                    : $"/apps/dota2/images/dota_react/heroes/icons/{slug}.png");

            assetTargets.Add(new AssetMirrorTarget(portraitRel, portraitUrl));
            assetTargets.Add(new AssetMirrorTarget(minimapRel, minimapUrl));

            heroDataById.TryGetValue(valveHero.Id, out var heroData);
            var innate = heroData?.Abilities.FirstOrDefault(a => a.AbilityIsInnate);
            var innateIconRel = string.Empty;
            if (innate is not null && !string.IsNullOrWhiteSpace(innate.Name))
            {
                innateIconRel = $"assets/innates/{slug}_{innate.Name}.png";
                var innateUrl = assetMirror.ResolveSteamCdnUrl(
                    $"/apps/dota2/images/dota_react/abilities/{innate.Name}.png");
                assetTargets.Add(new AssetMirrorTarget(innateIconRel, innateUrl, AllowMissingOnNotFound: true));
            }

            heroes.Add(new HeroSnapshot
            {
                Id = valveHero.Id,
                Slug = slug,
                Name = string.IsNullOrWhiteSpace(valveHero.NameLoc) ? (dcHero?.LocalizedName ?? slug) : valveHero.NameLoc,
                PrimaryAttribute = MapPrimaryAttribute(valveHero.PrimaryAttr),
                Positions = curated.Positions!,
                Traits = curated.Traits,
                Complexity = Math.Clamp(valveHero.Complexity, 1, 3),
                NoMicro = curated.NoMicro,
                Portrait = portraitRel,
                MinimapIcon = minimapRel,
                Meta = new HeroMetaStats
                {
                    WinRate = winRate,
                    Matches = matches,
                },
                InnateAbility = new InnateAbilityInfo
                {
                    Name = innate?.NameLoc ?? string.Empty,
                    Icon = innateIconRel,
                    Description = innate?.DescLoc ?? string.Empty,
                },
                CoachingHook = curated.CoachingHook,
            });
        }

        var matchupEntries = MatchupAggregator.Aggregate(pairwiseRows, baselineWinRates);

        // 8. Stage incremental asset downloads before committing anything.
        const string fallbackInnateIconRel = "assets/innates/innate_icon.png";
        var fallbackInnateTarget = new AssetMirrorTarget(
            fallbackInnateIconRel,
            assetMirror.ResolveSteamCdnUrl("/apps/dota2/images/dota_react/icons/innate_icon.png"));

        using var assetPlan = await assetMirror.StageAsync(
                assetTargets,
                options.AssetsOutputDirectory,
                existingManifest?.Assets,
                cancellationToken,
                fallbackOnMissing: fallbackInnateTarget)
            .ConfigureAwait(false);

        if (assetPlan.MissingRelativePaths is { Count: > 0 } missingPaths)
        {
            for (var i = 0; i < heroes.Count; i++)
            {
                if (missingPaths.Contains(heroes[i].InnateAbility.Icon))
                {
                    heroes[i] = heroes[i] with
                    {
                        InnateAbility = heroes[i].InnateAbility with { Icon = fallbackInnateIconRel },
                    };
                }
            }

            _log.WriteLine($"INFO: {missingPaths.Count} hero innate icons returned 404; mapped to fallback '{fallbackInnateIconRel}'.");
        }

        // 9. Serialize snapshots and compute content hash.
        var metaSnapshot = new MetaSnapshot
        {
            SchemaVersion = 1,
            Patch = latestPatch.PatchNumber,
            StatsWindow = statsWindow,
            SampleSize = sampleSize,
            GeneratedAt = now,
            Source = "Valve datafeed + dotaconstants + OpenDota Herald-Ancient (avg_rank_tier 10-69, lobby_type 7)",
            Heroes = heroes,
        };

        var matchupSnapshot = new MatchupSnapshot
        {
            SchemaVersion = 1,
            Patch = latestPatch.PatchNumber,
            StatsWindow = statsWindow,
            SampleSize = sampleSize,
            GeneratedAt = now,
            ShrinkageK = MatchupAggregator.DefaultShrinkageK,
            Heroes = matchupEntries,
        };

        var heroesBytes = MetaSnapshotJson.SerializeToUtf8Bytes(metaSnapshot);
        var matchupsBytes = MetaSnapshotJson.SerializeToUtf8Bytes(matchupSnapshot);
        var snapshotHash = ComputeSnapshotHash(heroesBytes, matchupsBytes);

        var heroesFileName = $"heroes.{snapshotHash}.json";
        var matchupsFileName = $"matchups.{snapshotHash}.json";

        var newManifest = new SnapshotManifest
        {
            SchemaVersion = 1,
            Patch = latestPatch.PatchNumber,
            PatchTimestamp = latestPatch.PatchTimestamp,
            StatsWindow = statsWindow,
            SampleSize = sampleSize,
            GeneratedAt = now,
            SnapshotHash = snapshotHash,
            HeroesFile = heroesFileName,
            MatchupsFile = matchupsFileName,
            AssetCount = assetPlan.Entries.Count,
            Assets = assetPlan.Entries,
        };

        var manifestBytes = MetaSnapshotJson.SerializeToUtf8Bytes(newManifest);

        // 10. Atomic commit: assets -> hashed snapshots -> manifest.json last -> clean up superseded hashed files.
        Directory.CreateDirectory(options.DataOutputDirectory);
        assetPlan.Commit();

        var heroesPath = Path.Combine(options.DataOutputDirectory, heroesFileName);
        var matchupsPath = Path.Combine(options.DataOutputDirectory, matchupsFileName);

        await WriteAtomicAsync(heroesPath, heroesBytes, cancellationToken).ConfigureAwait(false);
        await WriteAtomicAsync(matchupsPath, matchupsBytes, cancellationToken).ConfigureAwait(false);
        await WriteAtomicAsync(manifestPath, manifestBytes, cancellationToken).ConfigureAwait(false);

        CleanupSupersededHashedFiles(options.DataOutputDirectory, heroesFileName, matchupsFileName);

        _log.WriteLine(
            $"Synced patch {latestPatch.PatchNumber} ({statsWindow}, {sampleSize} matches): {heroes.Count} heroes, hash {snapshotHash}, assets +{assetPlan.DownloadedCount} / skipped {assetPlan.SkippedCount}.");

        return new SyncResult
        {
            Skipped = false,
            Patch = latestPatch.PatchNumber,
            StatsWindow = statsWindow,
            SampleSize = sampleSize,
            HeroCount = heroes.Count,
            UncuratedFallbackCount = uncuratedFallbacks,
            AssetsDownloaded = assetPlan.DownloadedCount,
            AssetsSkipped = assetPlan.SkippedCount,
            ManifestPath = manifestPath,
            HeroesPath = heroesPath,
            MatchupsPath = matchupsPath,
            Warnings = warnings,
        };
    }

    private bool CanSmartSkip(SnapshotManifest existing, string latestPatchNumber, DateTimeOffset now)
    {
        if (!string.Equals(existing.Patch, latestPatchNumber, StringComparison.Ordinal))
        {
            return false;
        }

        if (now - existing.GeneratedAt >= options.SmartSkipMaxAge)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(existing.HeroesFile) || string.IsNullOrWhiteSpace(existing.MatchupsFile))
        {
            return false;
        }

        return File.Exists(Path.Combine(options.DataOutputDirectory, existing.HeroesFile))
            && File.Exists(Path.Combine(options.DataOutputDirectory, existing.MatchupsFile));
    }

    private SnapshotManifest? TryLoadExistingManifest(string manifestPath, List<string> warnings)
    {
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(manifestPath);
            return MetaSnapshotJson.LoadManifest(stream);
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException)
        {
            var warning = $"Existing manifest '{manifestPath}' could not be read ({ex.Message}); proceeding with full rebuild.";
            warnings.Add(warning);
            _log.WriteLine($"WARN: {warning}");
            return null;
        }
    }

    private static async Task<Dictionary<int, ValveHeroDataItem?>> FetchAllHeroDataAsync(
        UpstreamSnapshotClient client,
        IReadOnlyList<ValveHeroListItem> valveHeroes,
        CancellationToken cancellationToken)
    {
        using var gate = new SemaphoreSlim(8);
        var tasks = valveHeroes.Select(async hero =>
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var data = await client.GetValveHeroDataAsync(hero.Id, cancellationToken).ConfigureAwait(false);
                return (hero.Id, Data: data);
            }
            finally
            {
                gate.Release();
            }
        });

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        return results.ToDictionary(r => r.Id, r => r.Data);
    }

    private async Task<List<PairwiseMatchRow>> FetchPairwiseChunksAsync(
        UpstreamSnapshotClient client,
        long windowStartUnix,
        long windowEndUnix,
        CancellationToken cancellationToken)
    {
        var chunkSeconds = Math.Max(60L, (long)options.ExplorerChunkDuration.TotalSeconds);
        var allRows = new List<PairwiseMatchRow>();

        if (windowEndUnix <= windowStartUnix)
        {
            var single = await client.GetPairwiseChunkAsync(windowStartUnix, windowStartUnix + chunkSeconds, cancellationToken)
                .ConfigureAwait(false);
            allRows.AddRange(single);
            return allRows;
        }

        for (var cursor = windowStartUnix; cursor < windowEndUnix; cursor += chunkSeconds)
        {
            var chunkEnd = Math.Min(cursor + chunkSeconds, windowEndUnix);
            var chunkRows = await client.GetPairwiseChunkAsync(cursor, chunkEnd, cancellationToken)
                .ConfigureAwait(false);
            allRows.AddRange(chunkRows);
        }

        return allRows;
    }

    private static string StripHeroPrefix(string name)
    {
        const string prefix = "npc_dota_hero_";
        return name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? name[prefix.Length..]
            : name;
    }

    private static PrimaryAttribute MapPrimaryAttribute(int valvePrimaryAttr) => valvePrimaryAttr switch
    {
        0 => PrimaryAttribute.Strength,
        1 => PrimaryAttribute.Agility,
        2 => PrimaryAttribute.Intelligence,
        3 => PrimaryAttribute.Universal,
        _ => PrimaryAttribute.Universal,
    };

    private static string ComputeSnapshotHash(byte[] heroesBytes, byte[] matchupsBytes)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(heroesBytes);
        sha.AppendData(matchupsBytes);
        return Convert.ToHexStringLower(sha.GetHashAndReset())[..12];
    }

    private static async Task WriteAtomicAsync(string destinationPath, byte[] bytes, CancellationToken cancellationToken)
    {
        var tempPath = destinationPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(tempPath, bytes, cancellationToken).ConfigureAwait(false);
            File.Move(tempPath, destinationPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static void CleanupSupersededHashedFiles(
        string dataDirectory,
        string activeHeroesFile,
        string activeMatchupsFile)
    {
        foreach (var file in Directory.EnumerateFiles(dataDirectory, "heroes.*.json"))
        {
            if (!string.Equals(Path.GetFileName(file), activeHeroesFile, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(file);
            }
        }

        foreach (var file in Directory.EnumerateFiles(dataDirectory, "matchups.*.json"))
        {
            if (!string.Equals(Path.GetFileName(file), activeMatchupsFile, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(file);
            }
        }
    }
}
