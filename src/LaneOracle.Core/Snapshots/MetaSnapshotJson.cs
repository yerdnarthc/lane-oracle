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
}
