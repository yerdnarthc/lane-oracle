using System.Net.Http.Headers;
using LaneOracle.Core.Snapshots;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace LaneOracle.Web.Services;

public sealed record LoadedSnapshotBundle(
    SnapshotManifest Manifest,
    MetaSnapshot Snapshot,
    MatchupSnapshot Matchups);

/// <summary>
/// Loads the checked-in static snapshots via manifest.json with no-cache manifest revalidation
/// and ?v=&lt;snapshotHash&gt; cache-busting on hero and matchup payloads.
/// There are no runtime Dota 2 API calls.
/// </summary>
public sealed class MetaSnapshotClient(HttpClient http)
{
    public async Task<LoadedSnapshotBundle> LoadAsync(CancellationToken cancellationToken = default)
    {
        using var manifestRequest = new HttpRequestMessage(HttpMethod.Get, "data/manifest.json");
        manifestRequest.SetBrowserRequestCache(BrowserRequestCache.NoCache);
        manifestRequest.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

        using var manifestResponse = await http
            .SendAsync(manifestRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        manifestResponse.EnsureSuccessStatusCode();

        await using var manifestStream = await manifestResponse.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        var manifest = await MetaSnapshotJson.LoadManifestAsync(manifestStream, cancellationToken)
            .ConfigureAwait(false);

        var heroesTask = GetSnapshotAsync(manifest.GetHeroesUri(), cancellationToken);
        var matchupsTask = GetMatchupsAsync(manifest.GetMatchupsUri(), cancellationToken);
        await Task.WhenAll(heroesTask, matchupsTask).ConfigureAwait(false);

        return new LoadedSnapshotBundle(manifest, await heroesTask, await matchupsTask);
    }

    public Task<MetaSnapshot> GetAsync(CancellationToken cancellationToken = default) =>
        GetSnapshotAsync("data/meta-snapshot.json", cancellationToken);

    public Task<MatchupSnapshot> GetMatchupsAsync(CancellationToken cancellationToken = default) =>
        GetMatchupsAsync("data/matchups-snapshot.json", cancellationToken);

    private async Task<MetaSnapshot> GetSnapshotAsync(string uri, CancellationToken cancellationToken)
    {
        await using var stream = await http.GetStreamAsync(uri, cancellationToken).ConfigureAwait(false);
        return await MetaSnapshotJson.LoadAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    private async Task<MatchupSnapshot> GetMatchupsAsync(string uri, CancellationToken cancellationToken)
    {
        await using var stream = await http.GetStreamAsync(uri, cancellationToken).ConfigureAwait(false);
        return await MetaSnapshotJson.LoadMatchupsAsync(stream, cancellationToken).ConfigureAwait(false);
    }
}
