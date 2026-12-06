using LaneOracle.SnapshotSync;

return await SnapshotSyncCli.ExecuteAsync(args);

namespace LaneOracle.SnapshotSync
{
    public static class SnapshotSyncCli
    {
        public static async Task<int> ExecuteAsync(
            string[] args,
            TextWriter? stdout = null,
            TextWriter? stderr = null,
            CancellationToken cancellationToken = default)
        {
            var outWriter = stdout ?? Console.Out;
            var errWriter = stderr ?? Console.Error;

            try
            {
                var options = ParseArgs(args);

                using var httpClient = new HttpClient
                {
                    Timeout = TimeSpan.FromSeconds(30),
                };
                httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("LaneOracle-SnapshotSync/1.0");

                var pipeline = new SnapshotSyncPipeline(httpClient, options, log: outWriter);
                await pipeline.RunAsync(cancellationToken).ConfigureAwait(false);
                return 0;
            }
            catch (Exception ex) when (ex is CuratedMetadataException or UpstreamFetchException or InvalidOperationException)
            {
                errWriter.WriteLine($"ERROR: {ex.Message}");
                return 1;
            }
        }

        internal static SnapshotSyncOptions ParseArgs(string[] args)
        {
            var defaults = new SnapshotSyncOptions();
            var dataDir = defaults.DataOutputDirectory;
            var assetsDir = defaults.AssetsOutputDirectory;
            var curatedPath = ResolveDefaultCuratedPath(defaults.CuratedMetadataPath);
            var force = false;
            var validateOnly = false;

            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--data-dir" when i + 1 < args.Length:
                        dataDir = args[++i];
                        break;
                    case "--assets-dir" when i + 1 < args.Length:
                        assetsDir = args[++i];
                        break;
                    case "--curated" when i + 1 < args.Length:
                        curatedPath = args[++i];
                        break;
                    case "--force":
                        force = true;
                        break;
                    case "--validate-only":
                        validateOnly = true;
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown or incomplete argument: '{args[i]}'.");
                }
            }

            return defaults with
            {
                DataOutputDirectory = dataDir,
                AssetsOutputDirectory = assetsDir,
                CuratedMetadataPath = curatedPath,
                Force = force,
                ValidateOnly = validateOnly,
            };
        }

        private static string ResolveDefaultCuratedPath(string repoRelativePath)
        {
            if (File.Exists(repoRelativePath))
            {
                return repoRelativePath;
            }

            var binPath = Path.Combine(AppContext.BaseDirectory, "Data", "curated-heroes.json");
            return File.Exists(binPath) ? binPath : repoRelativePath;
        }
    }
}
