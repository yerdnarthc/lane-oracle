using System.Text.Json.Serialization;

namespace LaneOracle.Core.Snapshots;

/// <summary>
/// Source-generated serializer metadata so snapshot loading stays safe under IL trimming.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    WriteIndented = true)]
[JsonSerializable(typeof(MetaSnapshot))]
[JsonSerializable(typeof(MatchupSnapshot))]
[JsonSerializable(typeof(SnapshotManifest))]
public sealed partial class SnapshotJsonContext : JsonSerializerContext
{
}
