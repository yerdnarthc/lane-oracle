using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;
using LaneOracle.SnapshotSync;

namespace LaneOracle.Core.Tests;

public sealed class SnapshotSyncPipelineTests : IDisposable
{
    private readonly string _rootDir;
    private readonly string _dataDir;
    private readonly string _assetsDir;
    private readonly string _curatedPath;

    public SnapshotSyncPipelineTests()
    {
        _rootDir = Path.Combine(Path.GetTempPath(), "laneoracle-sync-tests-" + Guid.NewGuid().ToString("N"));
        _dataDir = Path.Combine(_rootDir, "data");
        _assetsDir = Path.Combine(_rootDir, "assets");
        _curatedPath = Path.Combine(_rootDir, "curated.json");
        Directory.CreateDirectory(_rootDir);

        WriteValidCuratedFile(_curatedPath);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_rootDir))
            {
                Directory.Delete(_rootDir, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup.
        }
    }

    [Fact]
    public async Task SmartSkip_SkipsRebuildWhenPatchUnchangedAndManifestUnder24HoursOld()
    {
        var ct = TestContext.Current.CancellationToken;
        var start = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(start);
        var handler = new StubUpstreamHandler(postPatchMatches: 60_000, patchNumber: "7.42a", patchTimestamp: start.AddDays(-2).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);
        var pipeline = new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null);

        var first = await pipeline.RunAsync(ct);
        Assert.False(first.Skipped);
        Assert.Equal("7.42a", first.Patch);

        // Advance 6 hours (< 24h) with same patch: must poll ONLY patchnoteslist and skip.
        handler.ResetRequestLog();
        clock.Advance(TimeSpan.FromHours(6));

        var second = await pipeline.RunAsync(ct);
        Assert.True(second.Skipped);
        Assert.Single(handler.RequestedUrls);
        Assert.Contains("patchnoteslist", handler.RequestedUrls[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SmartSkip_RebuildsWhenPatchChangesOrManifestIsAtLeast24HoursOldOrForced()
    {
        var ct = TestContext.Current.CancellationToken;
        var start = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(start);
        var handler = new StubUpstreamHandler(postPatchMatches: 60_000, patchNumber: "7.42a", patchTimestamp: start.AddDays(-2).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);
        var pipeline = new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null);

        var first = await pipeline.RunAsync(ct);
        var firstHeroesFile = Path.GetFileName(first.HeroesPath)!;

        // 1. Advance exactly 24h -> must rebuild.
        clock.Advance(TimeSpan.FromHours(24));
        var aged = await pipeline.RunAsync(ct);
        Assert.False(aged.Skipped);

        // 2. Same time, Force = true -> must rebuild.
        var forcedPipeline = new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null);
        var forced = await forcedPipeline.RunAsync(ct);
        Assert.False(forced.Skipped);

        // 3. Patch number changes -> must rebuild and clean up old hashed snapshots.
        handler.PatchNumber = "7.42b";
        handler.PatchTimestamp = clock.GetUtcNow().AddHours(-2).ToUnixTimeSeconds();
        var newPatch = await pipeline.RunAsync(ct);
        Assert.False(newPatch.Skipped);
        Assert.Equal("7.42b", newPatch.Patch);

        var heroesFiles = Directory.GetFiles(_dataDir, "heroes.*.json").Select(Path.GetFileName).ToArray();
        Assert.Single(heroesFiles);
        Assert.NotEqual(firstHeroesFile, heroesFiles[0]);
    }

    [Fact]
    public async Task MatchCountFloor_UsesTrailing14dFallbackBelow50kAndPatchAtOrAbove50k()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 12_345,
            fallbackMatches: 88_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddHours(-12).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);
        var pipeline = new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null);

        var fallbackResult = await pipeline.RunAsync(ct);
        Assert.Equal("trailing-14d-fallback", fallbackResult.StatsWindow);
        Assert.Equal(88_000, fallbackResult.SampleSize);
        Assert.Contains(fallbackResult.Warnings, w => w.Contains("trailing-14d", StringComparison.OrdinalIgnoreCase));

        await using (var manifestStream = File.OpenRead(fallbackResult.ManifestPath!))
        {
            var manifest = await MetaSnapshotJson.LoadManifestAsync(manifestStream, ct);
            Assert.Equal("trailing-14d-fallback", manifest.StatsWindow);
        }

        // Now post-patch matches reach 50,000 -> switches to "patch".
        handler.PostPatchMatches = 50_000;
        var forcedPipeline = new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null);
        var patchResult = await forcedPipeline.RunAsync(ct);

        Assert.Equal("patch", patchResult.StatsWindow);
        Assert.Equal(50_000, patchResult.SampleSize);
    }

    [Fact]
    public async Task MatchupAggregation_AppliesEmpiricalBayesSmoothingWithK200()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        // Hero 2 (Axe): 55% WR (550/1000). Hero 42 (Wraith King): 50% WR (500/1000).
        // Axe vs WK: 200 matches, 130 wins -> actual = 65%, expected = 55 + (50 - 50) = 55%, rawDelta = +10.0
        // smoothedDelta = 10.0 * (200 / (200 + 200)) = +5.0
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);
        var pipeline = new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null);

        var result = await pipeline.RunAsync(ct);
        await using var matchupStream = File.OpenRead(result.MatchupsPath!);
        var matchups = await MetaSnapshotJson.LoadMatchupsAsync(matchupStream, ct);

        Assert.Equal(200, matchups.ShrinkageK);
        var axeEntry = Assert.Single(matchups.Heroes, h => h.HeroId == 2);
        var vsWk = Assert.Single(axeEntry.Vs, e => e.OtherHeroId == 42);
        Assert.Equal(200, vsWk.Matches);
        Assert.Equal(130, vsWk.Wins);
        Assert.Equal(10.0, vsWk.RawDelta);
        Assert.Equal(5.0, vsWk.SmoothedDelta);
    }

    [Fact]
    public async Task UncuratedNewHero_ProducesSafeAutoDerivedFallbackWithWarning()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds(),
            includeUncuratedHero999: true);

        using var http = new HttpClient(handler);
        var pipeline = new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null);

        var result = await pipeline.RunAsync(ct);
        Assert.Equal(3, result.HeroCount);
        Assert.Equal(1, result.UncuratedFallbackCount);
        Assert.Contains(result.Warnings, w => w.Contains("999", StringComparison.Ordinal));

        await using var heroesStream = File.OpenRead(result.HeroesPath!);
        var snapshot = await MetaSnapshotJson.LoadAsync(heroesStream, ct);
        var newHero = Assert.Single(snapshot.Heroes, h => h.Id == 999);
        Assert.Equal("new_hero", newHero.Slug);
        Assert.Equal(Position.Pos1, newHero.Positions.Primary);
        Assert.NotEmpty(newHero.Traits);
        Assert.False(string.IsNullOrWhiteSpace(newHero.CoachingHook));
    }

    [Fact]
    public async Task IncrementalAssetMirroring_SkipsUnchanged304AndUpdatesChangedIcons()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);

        // First run: 2 heroes * 3 icons = 6 downloaded, 0 skipped.
        var first = await new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null).RunAsync(ct);
        Assert.Equal(6, first.AssetsDownloaded);
        Assert.Equal(0, first.AssetsSkipped);
        Assert.True(File.Exists(Path.Combine(_assetsDir, "heroes", "axe.png")));
        Assert.True(File.Exists(Path.Combine(_assetsDir, "minimap", "axe.png")));
        Assert.True(File.Exists(Path.Combine(_assetsDir, "innates", "axe_axe_one_man_army.png")));

        // Second run (forced): update only axe portrait bytes/ETag; other 5 icons return 304 Not Modified.
        var updatedBytes = Encoding.UTF8.GetBytes("UPDATED-AXE-PORTRAIT-PNG");
        handler.OverrideAsset("/apps/dota2/images/dota_react/heroes/axe.png", updatedBytes, "\"v2\"");

        var second = await new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null).RunAsync(ct);
        Assert.Equal(1, second.AssetsDownloaded);
        Assert.Equal(5, second.AssetsSkipped);
        Assert.Equal(updatedBytes, await File.ReadAllBytesAsync(Path.Combine(_assetsDir, "heroes", "axe.png"), ct));
    }

    [Fact]
    public async Task AbortWithoutClobber_PreservesExistingSnapshotsOnMalformedCuratedOrUpstreamFailure()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);
        var first = await new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null).RunAsync(ct);

        var originalManifestBytes = await File.ReadAllBytesAsync(first.ManifestPath!, ct);
        var originalHeroesBytes = await File.ReadAllBytesAsync(first.HeroesPath!, ct);
        var originalAssetBytes = await File.ReadAllBytesAsync(Path.Combine(_assetsDir, "heroes", "axe.png"), ct);

        // Case 1: Persistent upstream HTTP 500 after retries -> aborts without clobbering.
        handler.FailHeroStatsWith500 = true;
        await Assert.ThrowsAsync<UpstreamFetchException>(
            () => new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null).RunAsync(ct));

        Assert.Equal(originalManifestBytes, await File.ReadAllBytesAsync(first.ManifestPath!, ct));
        Assert.Equal(originalHeroesBytes, await File.ReadAllBytesAsync(first.HeroesPath!, ct));
        Assert.Equal(originalAssetBytes, await File.ReadAllBytesAsync(Path.Combine(_assetsDir, "heroes", "axe.png"), ct));

        // Case 2: Malformed curated metadata -> aborts without clobbering.
        handler.FailHeroStatsWith500 = false;
        await File.WriteAllTextAsync(_curatedPath, "{ malformed json", ct);
        await Assert.ThrowsAsync<CuratedMetadataException>(
            () => new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null).RunAsync(ct));

        Assert.Equal(originalManifestBytes, await File.ReadAllBytesAsync(first.ManifestPath!, ct));
        Assert.Equal(originalHeroesBytes, await File.ReadAllBytesAsync(first.HeroesPath!, ct));
        Assert.Equal(originalAssetBytes, await File.ReadAllBytesAsync(Path.Combine(_assetsDir, "heroes", "axe.png"), ct));
    }

    [Theory]
    [InlineData("--bogus")]
    [InlineData("--curated")]
    public async Task CliExecute_InvalidArgs_ReturnsExitCodeOneWithErrorMessage(string arg)
    {
        var ct = TestContext.Current.CancellationToken;
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();

        var exitCode = await SnapshotSyncCli.ExecuteAsync([arg], stdout, stderr, ct);

        Assert.Equal(1, exitCode);
        Assert.Contains("ERROR:", stderr.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CorruptExistingManifest_LogsWarningAndRebuildsCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds());

        Directory.CreateDirectory(_dataDir);
        await File.WriteAllTextAsync(Path.Combine(_dataDir, "manifest.json"), "{ corrupt manifest", ct);

        using var http = new HttpClient(handler);
        var result = await new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null).RunAsync(ct);

        Assert.False(result.Skipped);
        Assert.Contains(result.Warnings, w => w.Contains("could not be read", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task TransientTimeout_RetriesAndSucceeds_AndPersistentTimeoutAbortsWithoutClobber()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds())
        {
            HeroStatsTimeoutsRemaining = 1,
        };

        using var http = new HttpClient(handler);
        var first = await new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null).RunAsync(ct);
        Assert.False(first.Skipped);
        Assert.Equal(0, handler.HeroStatsTimeoutsRemaining);

        var originalManifestBytes = await File.ReadAllBytesAsync(first.ManifestPath!, ct);

        handler.HeroStatsTimeoutsRemaining = 10;
        await Assert.ThrowsAsync<UpstreamFetchException>(
            () => new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null).RunAsync(ct));

        Assert.Equal(originalManifestBytes, await File.ReadAllBytesAsync(first.ManifestPath!, ct));
    }

    [Fact]
    public async Task AssetMirror_DropsStaleETagOnChangedBytesWithoutETag_AndSkipsOnDiskHashWithoutManifest()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddDays(-1).ToUnixTimeSeconds());

        using var http = new HttpClient(handler);

        // First run seeds all 6 icons with ETags.
        var first = await new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null).RunAsync(ct);
        Assert.Equal(6, first.AssetsDownloaded);
        Assert.Empty(Directory.GetDirectories(_assetsDir, ".staging-*"));

        // Second run: axe portrait changes bytes with NO ETag header -> stale ETag must be cleared.
        var updatedBytes = Encoding.UTF8.GetBytes("NEW-BYTES-NO-ETAG");
        handler.OverrideAsset("/apps/dota2/images/dota_react/heroes/axe.png", updatedBytes, etag: null);

        var second = await new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null).RunAsync(ct);
        Assert.Equal(1, second.AssetsDownloaded);
        Assert.Equal(5, second.AssetsSkipped);
        Assert.Empty(Directory.GetDirectories(_assetsDir, ".staging-*"));

        await using (var manifestStream = File.OpenRead(second.ManifestPath!))
        {
            var manifest = await MetaSnapshotJson.LoadManifestAsync(manifestStream, ct);
            Assert.Null(manifest.Assets["assets/heroes/axe.png"].ETag);
        }

        // Third run: delete manifest.json -> on-disk SHA-256 comparison skips all 6 unchanged icons.
        File.Delete(second.ManifestPath!);
        var third = await new SnapshotSyncPipeline(http, CreateOptions(force: true), clock, TextWriter.Null).RunAsync(ct);
        Assert.Equal(0, third.AssetsDownloaded);
        Assert.Equal(6, third.AssetsSkipped);
        Assert.Empty(Directory.GetDirectories(_assetsDir, ".staging-*"));
    }

    [Fact]
    public void ComputeRetryDelay_HonorsRetryAfterDeltaAndDateAndCapsAt60Seconds()
    {
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var baseDelay = TimeSpan.FromMilliseconds(250);

        Assert.Equal(
            TimeSpan.FromMilliseconds(500),
            UpstreamSnapshotClient.ComputeRetryDelay(attempt: 2, baseDelay, retryAfter: null, now));

        Assert.Equal(
            TimeSpan.FromSeconds(5),
            UpstreamSnapshotClient.ComputeRetryDelay(attempt: 1, baseDelay, new RetryConditionHeaderValue(TimeSpan.FromSeconds(5)), now));

        Assert.Equal(
            TimeSpan.FromSeconds(12),
            UpstreamSnapshotClient.ComputeRetryDelay(attempt: 1, baseDelay, new RetryConditionHeaderValue(now.AddSeconds(12)), now));

        Assert.Equal(
            TimeSpan.FromSeconds(60),
            UpstreamSnapshotClient.ComputeRetryDelay(attempt: 1, baseDelay, new RetryConditionHeaderValue(TimeSpan.FromSeconds(180)), now));

        Assert.Equal(
            TimeSpan.Zero,
            UpstreamSnapshotClient.ComputeRetryDelay(attempt: 1, TimeSpan.Zero, new RetryConditionHeaderValue(TimeSpan.FromSeconds(5)), now));
    }

    [Fact]
    public async Task GetPublicMatchCountRangeAsync_ChunksBoundsAndStopsAtFloor()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var nowUnix = now.ToUnixTimeSeconds();
        var startUnix = now.AddHours(-18).ToUnixTimeSeconds();
        var seenSql = new List<string>();

        var client = new UpstreamSnapshotClient(
            new HttpClient(new StubCountHandler(seenSql, perChunkCount: 30_000)),
            CreateOptions() with { ExplorerChunkDuration = TimeSpan.FromHours(6) });

        var count = await client.GetPublicMatchCountRangeAsync(startUnix, nowUnix, stopAtCount: 50_000, ct);

        Assert.Equal(60_000, count);
        Assert.Equal(2, seenSql.Count);
        Assert.Contains($"start_time >= {now.AddHours(-6).ToUnixTimeSeconds()} AND start_time < {nowUnix}", seenSql[0]);
        Assert.Contains($"start_time >= {now.AddHours(-12).ToUnixTimeSeconds()} AND start_time < {now.AddHours(-6).ToUnixTimeSeconds()}", seenSql[1]);
    }

    [Fact]
    public async Task MissingInnateIcon_FallsBackToGenericInnateIcon()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var handler = new StubUpstreamHandler(
            postPatchMatches: 60_000,
            patchNumber: "7.42a",
            patchTimestamp: now.AddHours(-6).ToUnixTimeSeconds());
        handler.RemoveAsset("/apps/dota2/images/dota_react/abilities/axe_one_man_army.png");
        handler.OverrideAsset("/apps/dota2/images/dota_react/icons/innate_icon.png", Encoding.UTF8.GetBytes("generic-innate"), "\"innate-fallback-v1\"");

        using var http = new HttpClient(handler);
        var result = await new SnapshotSyncPipeline(http, CreateOptions(), clock, TextWriter.Null).RunAsync(ct);

        Assert.True(File.Exists(Path.Combine(_assetsDir, "innates", "innate_icon.png")));
        await using var stream = File.OpenRead(result.HeroesPath!);
        var snapshot = await MetaSnapshotJson.LoadAsync(stream, ct);
        var axe = snapshot.Heroes.Single(h => h.Id == 2);
        Assert.Equal("assets/innates/innate_icon.png", axe.InnateAbility.Icon);
    }

    [Fact]
    public async Task SendWithRetryAsync_RetriesHttp429WithoutRetryAfterAndParsesRemainingHeader()
    {
        var ct = TestContext.Current.CancellationToken;
        var attempts = 0;
        var handler = new StubRateLimitHandler(() =>
        {
            attempts++;
            var msg = attempts == 1
                ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") };
            msg.Headers.TryAddWithoutValidation("X-Rate-Limit-Remaining-Minute", attempts == 1 ? "0" : "50");
            return msg;
        });

        var client = new UpstreamSnapshotClient(new HttpClient(handler), CreateOptions());
        using var response = await client.SendWithRetryAsync(
            () => new HttpRequestMessage(HttpMethod.Get, "https://api.opendota.com/api/heroStats"),
            ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, attempts);
    }

    [Fact]
    public void ComputeRetryDelay_UsesRateLimitBaseDelayWhenRetryAfterAbsent()
    {
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var rateLimitBase = new SnapshotSyncOptions().RateLimitRetryDelay;

        Assert.Equal(TimeSpan.FromSeconds(20), UpstreamSnapshotClient.ComputeRetryDelay(1, rateLimitBase, null, now));
        Assert.Equal(TimeSpan.FromSeconds(40), UpstreamSnapshotClient.ComputeRetryDelay(2, rateLimitBase, null, now));
        Assert.Equal(TimeSpan.FromSeconds(60), UpstreamSnapshotClient.ComputeRetryDelay(3, rateLimitBase, null, now));
    }

    private SnapshotSyncOptions CreateOptions(bool force = false) => new()
    {
        DataOutputDirectory = _dataDir,
        AssetsOutputDirectory = _assetsDir,
        CuratedMetadataPath = _curatedPath,
        Force = force,
        MaxPairwiseWindowDays = 1,
        ExplorerChunkDuration = TimeSpan.FromHours(24),
        RetryDelay = TimeSpan.Zero,
        MaxRetries = 2,
    };

    private static void WriteValidCuratedFile(string path)
    {
        var json = """
        {
          "schemaVersion": 1,
          "heroes": [
            {
              "id": 2,
              "slug": "axe",
              "positions": { "primary": "Pos3", "flex": [] },
              "traits": ["Initiator", "Frontline", "HardCC"],
              "noMicro": true,
              "coachingHook": "Blink Call locks down elusive cores through BKB."
            },
            {
              "id": 42,
              "slug": "skeleton_king",
              "positions": { "primary": "Pos1", "flex": ["Pos3"] },
              "traits": ["Initiator", "Frontline", "Pusher"],
              "noMicro": true,
              "coachingHook": "Resilient frontliner who re-enters fights."
            }
          ]
        }
        """;
        File.WriteAllText(path, json);
    }

    private sealed class FixedTimeProvider(DateTimeOffset current) : TimeProvider
    {
        private DateTimeOffset _current = current;

        public override DateTimeOffset GetUtcNow() => _current;

        public void Advance(TimeSpan delta) => _current = _current.Add(delta);
    }

    private sealed class StubCountHandler(List<string> seenSql, long perChunkCount) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            seenSql.Add(Uri.UnescapeDataString(request.RequestUri!.Query));
            var json = JsonSerializer.Serialize(new { rows = new[] { new { match_count = perChunkCount } } });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class StubRateLimitHandler(Func<HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder());
    }

    private sealed class StubUpstreamHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, (byte[] Bytes, string? ETag)> _assets = new(StringComparer.OrdinalIgnoreCase);

        public StubUpstreamHandler(
            long postPatchMatches,
            string patchNumber,
            long patchTimestamp,
            long fallbackMatches = 75_000,
            bool includeUncuratedHero999 = false)
        {
            PostPatchMatches = postPatchMatches;
            FallbackMatches = fallbackMatches;
            PatchNumber = patchNumber;
            PatchTimestamp = patchTimestamp;
            IncludeUncuratedHero999 = includeUncuratedHero999;

            SeedDefaultAsset("/apps/dota2/images/dota_react/heroes/axe.png", "axe-portrait");
            SeedDefaultAsset("/apps/dota2/images/dota_react/heroes/icons/axe.png", "axe-minimap");
            SeedDefaultAsset("/apps/dota2/images/dota_react/abilities/axe_one_man_army.png", "axe-innate");
            SeedDefaultAsset("/apps/dota2/images/dota_react/heroes/skeleton_king.png", "wk-portrait");
            SeedDefaultAsset("/apps/dota2/images/dota_react/heroes/icons/skeleton_king.png", "wk-minimap");
            SeedDefaultAsset("/apps/dota2/images/dota_react/abilities/skeleton_king_vampiric_spirit.png", "wk-innate");
            SeedDefaultAsset("/apps/dota2/images/dota_react/heroes/new_hero.png", "new-portrait");
            SeedDefaultAsset("/apps/dota2/images/dota_react/heroes/icons/new_hero.png", "new-minimap");
        }

        public long PostPatchMatches { get; set; }
        public long FallbackMatches { get; set; }
        public string PatchNumber { get; set; }
        public long PatchTimestamp { get; set; }
        public bool IncludeUncuratedHero999 { get; set; }
        public bool FailHeroStatsWith500 { get; set; }
        public int HeroStatsTimeoutsRemaining { get; set; }
        public List<string> RequestedUrls { get; } = new();

        public void ResetRequestLog() => RequestedUrls.Clear();

        public void OverrideAsset(string path, byte[] bytes, string? etag) => _assets[path] = (bytes, etag);

        public void RemoveAsset(string path) => _assets.Remove(path);

        private void SeedDefaultAsset(string path, string content) =>
            _assets[path] = (Encoding.UTF8.GetBytes(content), $"\"{content}-v1\"");

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            RequestedUrls.Add(url);

            if (url.Contains("patchnoteslist", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(JsonResponse(new
                {
                    patches = new[]
                    {
                        new { patch_number = PatchNumber, patch_name = PatchNumber, patch_timestamp = PatchTimestamp },
                    },
                }));
            }

            if (url.Contains("herolist", StringComparison.OrdinalIgnoreCase))
            {
                var heroes = new List<object>
                {
                    new { id = 2, name = "npc_dota_hero_axe", name_loc = "Axe", primary_attr = 0, complexity = 1 },
                    new { id = 42, name = "npc_dota_hero_skeleton_king", name_loc = "Wraith King", primary_attr = 0, complexity = 1 },
                };
                if (IncludeUncuratedHero999)
                {
                    heroes.Add(new { id = 999, name = "npc_dota_hero_new_hero", name_loc = "New Hero", primary_attr = 1, complexity = 2 });
                }

                return Task.FromResult(JsonResponse(new { result = new { data = new { heroes } } }));
            }

            if (url.Contains("herodata", StringComparison.OrdinalIgnoreCase))
            {
                if (url.Contains("hero_id=2", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(JsonResponse(new
                    {
                        result = new
                        {
                            data = new
                            {
                                heroes = new[]
                                {
                                    new
                                    {
                                        id = 2,
                                        name = "npc_dota_hero_axe",
                                        abilities = new[]
                                        {
                                            new
                                            {
                                                name = "axe_one_man_army",
                                                name_loc = "One Man Army",
                                                desc_loc = "Axe gains Strength when away from allies.",
                                                ability_is_innate = true,
                                            },
                                        },
                                    },
                                },
                            },
                        },
                    }));
                }

                if (url.Contains("hero_id=42", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(JsonResponse(new
                    {
                        result = new
                        {
                            data = new
                            {
                                heroes = new[]
                                {
                                    new
                                    {
                                        id = 42,
                                        name = "npc_dota_hero_skeleton_king",
                                        abilities = new[]
                                        {
                                            new
                                            {
                                                name = "skeleton_king_vampiric_spirit",
                                                name_loc = "Vampiric Spirit",
                                                desc_loc = "Grants Wraith King Lifesteal.",
                                                ability_is_innate = true,
                                            },
                                        },
                                    },
                                },
                            },
                        },
                    }));
                }

                return Task.FromResult(JsonResponse(new
                {
                    result = new
                    {
                        data = new
                        {
                            heroes = new[]
                            {
                                new { id = 999, name = "npc_dota_hero_new_hero", abilities = Array.Empty<object>() },
                            },
                        },
                    },
                }));
            }

            if (url.Contains("dotaconstants", StringComparison.OrdinalIgnoreCase))
            {
                var dict = new Dictionary<string, object>
                {
                    ["2"] = new
                    {
                        id = 2,
                        name = "npc_dota_hero_axe",
                        localized_name = "Axe",
                        img = "/apps/dota2/images/dota_react/heroes/axe.png?",
                        icon = "/apps/dota2/images/dota_react/heroes/icons/axe.png?",
                        roles = new[] { "Initiator", "Durable", "Disabler" },
                    },
                    ["42"] = new
                    {
                        id = 42,
                        name = "npc_dota_hero_skeleton_king",
                        localized_name = "Wraith King",
                        img = "/apps/dota2/images/dota_react/heroes/skeleton_king.png?",
                        icon = "/apps/dota2/images/dota_react/heroes/icons/skeleton_king.png?",
                        roles = new[] { "Carry", "Durable" },
                    },
                };
                if (IncludeUncuratedHero999)
                {
                    dict["999"] = new
                    {
                        id = 999,
                        name = "npc_dota_hero_new_hero",
                        localized_name = "New Hero",
                        img = "/apps/dota2/images/dota_react/heroes/new_hero.png?",
                        icon = "/apps/dota2/images/dota_react/heroes/icons/new_hero.png?",
                        roles = new[] { "Carry", "Escape" },
                    };
                }

                return Task.FromResult(JsonResponse(dict));
            }

            if (url.Contains("/api/heroStats", StringComparison.OrdinalIgnoreCase))
            {
                if (HeroStatsTimeoutsRemaining > 0)
                {
                    HeroStatsTimeoutsRemaining--;
                    throw new TaskCanceledException("Simulated HttpClient timeout.");
                }

                if (FailHeroStatsWith500)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
                }

                return Task.FromResult(JsonResponse(new object[]
                {
                    new Dictionary<string, object> { ["id"] = 2, ["1_pick"] = 1000, ["1_win"] = 550 },
                    new Dictionary<string, object> { ["id"] = 42, ["1_pick"] = 1000, ["1_win"] = 500 },
                    new Dictionary<string, object> { ["id"] = 999, ["1_pick"] = 1000, ["1_win"] = 520 },
                }));
            }

            if (url.Contains("/api/explorer", StringComparison.OrdinalIgnoreCase))
            {
                var decoded = Uri.UnescapeDataString(url);
                if (decoded.Contains("AS match_count", StringComparison.OrdinalIgnoreCase))
                {
                    var isPostPatchQuery = decoded.Contains($"start_time >= {PatchTimestamp}", StringComparison.Ordinal);
                    var count = isPostPatchQuery ? PostPatchMatches : FallbackMatches;
                    return Task.FromResult(JsonResponse(new { rows = new[] { new { match_count = count } } }));
                }

                return Task.FromResult(JsonResponse(new
                {
                    rows = new[]
                    {
                        new { hero_id = 2, other_hero_id = 42, relation = "vs", matches = 200, wins = 130 },
                    },
                }));
            }

            var path = request.RequestUri.AbsolutePath;
            if (_assets.TryGetValue(path, out var asset))
            {
                if (asset.ETag is not null &&
                    request.Headers.IfNoneMatch.Any(tag => string.Equals(tag.Tag, asset.ETag, StringComparison.Ordinal)))
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotModified));
                }

                var msg = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(asset.Bytes),
                };
                if (asset.ETag is not null)
                {
                    msg.Headers.ETag = new EntityTagHeaderValue(asset.ETag);
                }

                return Task.FromResult(msg);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static HttpResponseMessage JsonResponse(object payload) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"),
        };
    }
}
