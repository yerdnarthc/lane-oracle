using System.Text.Json;

namespace LaneOracle.Core.Snapshots;

public static class MetaSnapshotJson
{
    public static MetaSnapshot Load(Stream stream) =>
        JsonSerializer.Deserialize(stream, SnapshotJsonContext.Default.MetaSnapshot)
        ?? throw new InvalidDataException("The meta snapshot payload was empty.");

    public static async Task<MetaSnapshot> LoadAsync(
        Stream stream,
        CancellationToken cancellationToken = default) =>
        await JsonSerializer.DeserializeAsync(stream, SnapshotJsonContext.Default.MetaSnapshot, cancellationToken)
            .ConfigureAwait(false)
        ?? throw new InvalidDataException("The meta snapshot payload was empty.");

    public static MatchupSnapshot LoadMatchups(Stream stream) =>
        JsonSerializer.Deserialize(stream, SnapshotJsonContext.Default.MatchupSnapshot)
        ?? throw new InvalidDataException("The matchup snapshot payload was empty.");

    public static async Task<MatchupSnapshot> LoadMatchupsAsync(
        Stream stream,
        CancellationToken cancellationToken = default) =>
        await JsonSerializer.DeserializeAsync(stream, SnapshotJsonContext.Default.MatchupSnapshot, cancellationToken)
            .ConfigureAwait(false)
        ?? throw new InvalidDataException("The matchup snapshot payload was empty.");

    public static SnapshotManifest LoadManifest(Stream stream) =>
        JsonSerializer.Deserialize(stream, SnapshotJsonContext.Default.SnapshotManifest)
        ?? throw new InvalidDataException("The snapshot manifest payload was empty.");

    public static async Task<SnapshotManifest> LoadManifestAsync(
        Stream stream,
        CancellationToken cancellationToken = default) =>
        await JsonSerializer.DeserializeAsync(stream, SnapshotJsonContext.Default.SnapshotManifest, cancellationToken)
            .ConfigureAwait(false)
        ?? throw new InvalidDataException("The snapshot manifest payload was empty.");

    public static byte[] SerializeToUtf8Bytes(MetaSnapshot snapshot) =>
        JsonSerializer.SerializeToUtf8Bytes(snapshot, SnapshotJsonContext.Default.MetaSnapshot);

    public static byte[] SerializeToUtf8Bytes(MatchupSnapshot snapshot) =>
        JsonSerializer.SerializeToUtf8Bytes(snapshot, SnapshotJsonContext.Default.MatchupSnapshot);

    public static byte[] SerializeToUtf8Bytes(SnapshotManifest manifest) =>
        JsonSerializer.SerializeToUtf8Bytes(manifest, SnapshotJsonContext.Default.SnapshotManifest);
}
