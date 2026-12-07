using System.Security.Cryptography;
using System.Text;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.Core.Tests;

public sealed class SnapshotManifestTests
{
    [Fact]
    public void CheckedInSeedManifest_DeserializesAndMatchesSeedSnapshots()
    {
        var manifestPath = Path.Combine(AppContext.BaseDirectory, "TestData", "manifest.json");
        var heroesPath = Path.Combine(AppContext.BaseDirectory, "TestData", "meta-snapshot.json");
        var matchupsPath = Path.Combine(AppContext.BaseDirectory, "TestData", "matchups-snapshot.json");

        using var manifestStream = File.OpenRead(manifestPath);
        var manifest = MetaSnapshotJson.LoadManifest(manifestStream);

        using var heroesStream = File.OpenRead(heroesPath);
        var snapshot = MetaSnapshotJson.Load(heroesStream);

        var expectedHash = ComputeHash(ReadNormalizedBytes(heroesPath), ReadNormalizedBytes(matchupsPath));

        Assert.Equal(1, manifest.SchemaVersion);
        Assert.Equal(snapshot.Patch, manifest.Patch);
        Assert.Equal(snapshot.StatsWindow, manifest.StatsWindow);
        Assert.Equal(snapshot.SampleSize, manifest.SampleSize);
        Assert.Equal(expectedHash, manifest.SnapshotHash);
        Assert.Equal("meta-snapshot.json", manifest.HeroesFile);
        Assert.Equal("matchups-snapshot.json", manifest.MatchupsFile);
        Assert.Equal($"data/meta-snapshot.json?v={expectedHash}", manifest.GetHeroesUri());
        Assert.Equal($"data/matchups-snapshot.json?v={expectedHash}", manifest.GetMatchupsUri());
        Assert.False(manifest.IsEarlyMetaFallback);
    }

    [Theory]
    [InlineData("trailing-14d-fallback", true)]
    [InlineData("TRAILING-14D-FALLBACK", true)]
    [InlineData("patch", false)]
    [InlineData("7 days", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsEarlyMetaFallbackWindow_MatchesOnlyTrailingFallback(string? statsWindow, bool expected)
    {
        Assert.Equal(expected, SnapshotManifest.IsEarlyMetaFallbackWindow(statsWindow));
    }

    [Fact]
    public void BuildPayloadUri_NormalizesDataPrefixAndAppendsSnapshotHash()
    {
        var manifest = new SnapshotManifest
        {
            SnapshotHash = "abc123def456",
            HeroesFile = "heroes.abc123def456.json",
            MatchupsFile = "/data/matchups.abc123def456.json",
        };

        Assert.Equal("data/heroes.abc123def456.json?v=abc123def456", manifest.GetHeroesUri());
        Assert.Equal("data/matchups.abc123def456.json?v=abc123def456", manifest.GetMatchupsUri());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://evil.example/heroes.json")]
    [InlineData("//evil.example/heroes.json")]
    [InlineData("../secret.json")]
    [InlineData(@"data\heroes.json")]
    public void BuildPayloadUri_RejectsInvalidOrUnsafePaths(string fileName)
    {
        var manifest = new SnapshotManifest
        {
            SnapshotHash = "abc123",
            HeroesFile = fileName,
        };

        Assert.Throws<InvalidDataException>(() => manifest.GetHeroesUri());
    }

    private static byte[] ReadNormalizedBytes(string path) =>
        Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal));

    private static string ComputeHash(byte[] heroesBytes, byte[] matchupsBytes)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(heroesBytes);
        sha.AppendData(matchupsBytes);
        return Convert.ToHexStringLower(sha.GetHashAndReset())[..12];
    }
}
