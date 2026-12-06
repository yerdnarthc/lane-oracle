using System.Net;
using System.Text.Json;

namespace LaneOracle.SnapshotSync;

public sealed class UpstreamSnapshotClient(HttpClient httpClient, SnapshotSyncOptions options)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
    };

    public async Task<PatchNoteEntry> GetLatestPatchAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetJsonAsync<PatchNotesListResponse>(options.PatchNotesListUrl, cancellationToken)
            .ConfigureAwait(false);

        if (response.Patches is null || response.Patches.Count == 0)
        {
            throw new UpstreamFetchException("Valve patchnoteslist returned no patches.");
        }

        var latest = response.Patches[0];
        foreach (var patch in response.Patches)
        {
            if (patch.PatchTimestamp >= latest.PatchTimestamp)
            {
                latest = patch;
            }
        }

        if (string.IsNullOrWhiteSpace(latest.PatchNumber))
        {
            throw new UpstreamFetchException("Valve patchnoteslist latest entry had an empty patch_number.");
        }

        return latest;
    }

    public async Task<IReadOnlyList<ValveHeroListItem>> GetValveHeroListAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetJsonAsync<ValveHeroListResponse>(options.ValveHeroListUrl, cancellationToken)
            .ConfigureAwait(false);

        var heroes = response.Result?.Data?.Heroes;
        if (heroes is null || heroes.Count == 0)
        {
            throw new UpstreamFetchException("Valve herolist returned no heroes.");
        }

        return heroes;
    }

    public async Task<ValveHeroDataItem?> GetValveHeroDataAsync(int heroId, CancellationToken cancellationToken = default)
    {
        var url = $"{options.ValveHeroDataBaseUrl}?language=english&hero_id={heroId}";
        var response = await GetJsonAsync<ValveHeroDataResponse>(url, cancellationToken).ConfigureAwait(false);
        return response.Result?.Data?.Heroes.FirstOrDefault();
    }

    public async Task<IReadOnlyDictionary<int, DotaConstantsHero>> GetDotaConstantsHeroesAsync(
        CancellationToken cancellationToken = default)
    {
        var raw = await GetJsonAsync<Dictionary<string, DotaConstantsHero>>(
                options.DotaConstantsHeroesUrl,
                cancellationToken)
            .ConfigureAwait(false);

        var byId = new Dictionary<int, DotaConstantsHero>(raw.Count);
        foreach (var entry in raw.Values)
        {
            if (entry.Id > 0)
            {
                byId[entry.Id] = entry;
            }
        }

        return byId;
    }

    public async Task<IReadOnlyList<OpenDotaHeroStat>> GetOpenDotaHeroStatsAsync(
        CancellationToken cancellationToken = default)
    {
        var stats = await GetJsonAsync<List<OpenDotaHeroStat>>(options.OpenDotaHeroStatsUrl, cancellationToken)
            .ConfigureAwait(false);

        if (stats.Count == 0)
        {
            throw new UpstreamFetchException("OpenDota heroStats returned no heroes.");
        }

        return stats;
    }

    public async Task<long> GetPublicMatchCountSinceAsync(
        long startTimeUnix,
        CancellationToken cancellationToken = default)
    {
        var sql =
            $"SELECT COUNT(*)::bigint AS match_count FROM public_matches " +
            $"WHERE lobby_type = 7 AND avg_rank_tier BETWEEN 10 AND 69 AND start_time >= {startTimeUnix}";
        var url = $"{options.OpenDotaExplorerBaseUrl}?sql={Uri.EscapeDataString(sql)}";

        var response = await GetJsonAsync<OpenDotaExplorerResponse<MatchCountRow>>(url, cancellationToken)
            .ConfigureAwait(false);

        return response.Rows.FirstOrDefault()?.MatchCount ?? 0;
    }

    public async Task<IReadOnlyList<PairwiseMatchRow>> GetPairwiseChunkAsync(
        long chunkStartUnix,
        long chunkEndUnix,
        CancellationToken cancellationToken = default)
    {
        var sql =
            "WITH m AS (" +
            "  SELECT radiant_win, radiant_team, dire_team FROM public_matches " +
            $"  WHERE lobby_type = 7 AND avg_rank_tier BETWEEN 10 AND 69 AND start_time >= {chunkStartUnix} AND start_time < {chunkEndUnix}" +
            "), vs_pairs AS (" +
            "  SELECT r AS hero_id, d AS other_hero_id, 'vs' AS relation, COUNT(*)::bigint AS matches, SUM(CASE WHEN m.radiant_win THEN 1 ELSE 0 END)::bigint AS wins " +
            "  FROM m, unnest(m.radiant_team) r, unnest(m.dire_team) d GROUP BY r, d " +
            "  UNION ALL " +
            "  SELECT d AS hero_id, r AS other_hero_id, 'vs' AS relation, COUNT(*)::bigint AS matches, SUM(CASE WHEN NOT m.radiant_win THEN 1 ELSE 0 END)::bigint AS wins " +
            "  FROM m, unnest(m.radiant_team) r, unnest(m.dire_team) d GROUP BY d, r" +
            "), with_pairs AS (" +
            "  SELECT a AS hero_id, b AS other_hero_id, 'with' AS relation, COUNT(*)::bigint AS matches, SUM(CASE WHEN m.radiant_win THEN 1 ELSE 0 END)::bigint AS wins " +
            "  FROM m, unnest(m.radiant_team) a, unnest(m.radiant_team) b WHERE a <> b GROUP BY a, b " +
            "  UNION ALL " +
            "  SELECT a AS hero_id, b AS other_hero_id, 'with' AS relation, COUNT(*)::bigint AS matches, SUM(CASE WHEN NOT m.radiant_win THEN 1 ELSE 0 END)::bigint AS wins " +
            "  FROM m, unnest(m.dire_team) a, unnest(m.dire_team) b WHERE a <> b GROUP BY a, b" +
            ") SELECT hero_id, other_hero_id, relation, SUM(matches)::bigint AS matches, SUM(wins)::bigint AS wins " +
            "FROM (SELECT * FROM vs_pairs UNION ALL SELECT * FROM with_pairs) all_pairs " +
            "GROUP BY hero_id, other_hero_id, relation";

        var url = $"{options.OpenDotaExplorerBaseUrl}?sql={Uri.EscapeDataString(sql)}";
        var response = await GetJsonAsync<OpenDotaExplorerResponse<PairwiseMatchRow>>(url, cancellationToken)
            .ConfigureAwait(false);

        return response.Rows;
    }

    public async Task<HttpResponseMessage> SendWithRetryAsync(
        Func<HttpRequestMessage> requestFactory,
        CancellationToken cancellationToken = default)
    {
        var maxAttempts = Math.Max(1, options.MaxRetries + 1);
        Exception? lastException = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var request = requestFactory();
            try
            {
                var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotModified)
                {
                    return response;
                }

                var statusCode = (int)response.StatusCode;
                var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests || statusCode >= 500;
                response.Dispose();

                lastException = new UpstreamFetchException(
                    $"Upstream request to '{request.RequestUri}' failed with HTTP {statusCode}.");

                if (!isTransient || attempt == maxAttempts)
                {
                    throw lastException;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                lastException = new UpstreamFetchException(
                    $"Upstream request to '{request.RequestUri}' failed: {ex.Message}", ex);
                if (attempt == maxAttempts)
                {
                    throw lastException;
                }
            }

            if (options.RetryDelay > TimeSpan.Zero)
            {
                var backoff = TimeSpan.FromMilliseconds(options.RetryDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
                await Task.Delay(backoff, cancellationToken).ConfigureAwait(false);
            }
        }

        throw lastException ?? new UpstreamFetchException("Upstream request failed after retries.");
    }

    private async Task<T> GetJsonAsync<T>(string url, CancellationToken cancellationToken)
    {
        using var response = await SendWithRetryAsync(
                () => new HttpRequestMessage(HttpMethod.Get, url),
                cancellationToken)
            .ConfigureAwait(false);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var result = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            return result ?? throw new UpstreamFetchException($"Upstream endpoint '{url}' returned null JSON.");
        }
        catch (JsonException ex)
        {
            throw new UpstreamFetchException($"Upstream endpoint '{url}' returned invalid JSON: {ex.Message}", ex);
        }
    }
}
