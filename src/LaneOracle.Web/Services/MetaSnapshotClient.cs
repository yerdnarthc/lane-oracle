using LaneOracle.Core.Snapshots;

namespace LaneOracle.Web.Services;

/// <summary>
/// Loads the checked-in static snapshots (17-hero seed files until Issue #17 wires manifest.json loading).
/// There are no runtime Dota 2 API calls.
/// </summary>
public sealed class MetaSnapshotClient(HttpClient http)
{
    public async Task<MetaSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = await http.GetStreamAsync("data/meta-snapshot.json", cancellationToken);
        return await MetaSnapshotJson.LoadAsync(stream, cancellationToken);
    }

    public async Task<MatchupSnapshot> GetMatchupsAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = await http.GetStreamAsync("data/matchups-snapshot.json", cancellationToken);
        return await MetaSnapshotJson.LoadMatchupsAsync(stream, cancellationToken);
    }
}
