using System.Text.Json;
using System.Text.Json.Serialization;
using LaneOracle.Core.Drafting;
using LaneOracle.Core.Snapshots;

namespace LaneOracle.SnapshotSync;

public sealed record CuratedHeroCatalog
{
    public int SchemaVersion { get; init; }

    public IReadOnlyList<CuratedHeroEntry> Heroes { get; init; } = Array.Empty<CuratedHeroEntry>();
}

public sealed record CuratedHeroEntry
{
    public int Id { get; init; }

    public string Slug { get; init; } = string.Empty;

    public HeroPositions Positions { get; init; } = new();

    public IReadOnlyList<PlaystyleTrait> Traits { get; init; } = Array.Empty<PlaystyleTrait>();

    public bool NoMicro { get; init; }

    public string CoachingHook { get; init; } = string.Empty;
}

internal sealed record CuratedHeroCatalogInput
{
    public int? SchemaVersion { get; init; }

    public IReadOnlyList<CuratedHeroEntryInput>? Heroes { get; init; }
}

internal sealed record CuratedHeroEntryInput
{
    public int? Id { get; init; }

    public string? Slug { get; init; }

    public CuratedPositionsInput? Positions { get; init; }

    public IReadOnlyList<PlaystyleTrait>? Traits { get; init; }

    public bool? NoMicro { get; init; }

    public string? CoachingHook { get; init; }
}

internal sealed record CuratedPositionsInput
{
    public Position? Primary { get; init; }

    public IReadOnlyList<Position>? Flex { get; init; }
}

public sealed class CuratedMetadataException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public static class CuratedMetadataLoader
{
    public const int MaxHookLength = 140;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static CuratedHeroCatalog LoadAndValidate(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            throw new CuratedMetadataException($"Curated hero metadata file not found: '{path}'.");
        }

        CuratedHeroCatalogInput input;
        try
        {
            using var stream = File.OpenRead(path);
            input = JsonSerializer.Deserialize<CuratedHeroCatalogInput>(stream, JsonOptions)
                ?? throw new CuratedMetadataException("Curated hero metadata JSON was null.");
        }
        catch (CuratedMetadataException)
        {
            throw;
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            throw new CuratedMetadataException($"Failed to parse curated hero metadata '{path}': {ex.Message}", ex);
        }

        if (input.SchemaVersion is not int schemaVersion)
        {
            throw new CuratedMetadataException("Curated metadata is missing required 'schemaVersion'.");
        }

        if (input.Heroes is null || input.Heroes.Count == 0)
        {
            throw new CuratedMetadataException("Curated metadata must contain at least one hero.");
        }

        var heroes = new List<CuratedHeroEntry>(input.Heroes.Count);
        foreach (var entry in input.Heroes)
        {
            if (entry.Id is not int heroId)
            {
                throw new CuratedMetadataException($"Curated hero '{entry.Slug ?? "<unknown>"}' is missing required 'id'.");
            }

            if (entry.Positions is null)
            {
                throw new CuratedMetadataException($"Curated hero {heroId} ({entry.Slug}) is missing required 'positions'.");
            }

            if (entry.Positions.Primary is not Position primary)
            {
                throw new CuratedMetadataException($"Curated hero {heroId} ({entry.Slug}) is missing required 'positions.primary'.");
            }

            if (entry.NoMicro is not bool noMicro)
            {
                throw new CuratedMetadataException($"Curated hero {heroId} ({entry.Slug}) is missing required 'noMicro'.");
            }

            heroes.Add(new CuratedHeroEntry
            {
                Id = heroId,
                Slug = entry.Slug ?? string.Empty,
                Positions = new HeroPositions
                {
                    Primary = primary,
                    Flex = entry.Positions.Flex ?? Array.Empty<Position>(),
                },
                Traits = entry.Traits ?? Array.Empty<PlaystyleTrait>(),
                NoMicro = noMicro,
                CoachingHook = entry.CoachingHook ?? string.Empty,
            });
        }

        var catalog = new CuratedHeroCatalog
        {
            SchemaVersion = schemaVersion,
            Heroes = heroes,
        };

        Validate(catalog);
        return catalog;
    }

    public static void Validate(CuratedHeroCatalog catalog)
    {
        if (catalog.SchemaVersion != 1)
        {
            throw new CuratedMetadataException($"Unsupported curated metadata schemaVersion: {catalog.SchemaVersion}.");
        }

        if (catalog.Heroes is null || catalog.Heroes.Count == 0)
        {
            throw new CuratedMetadataException("Curated metadata must contain at least one hero.");
        }

        var seenIds = new HashSet<int>();
        var seenSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var hero in catalog.Heroes)
        {
            if (hero.Id <= 0)
            {
                throw new CuratedMetadataException($"Curated hero entry has invalid id {hero.Id}.");
            }

            if (!seenIds.Add(hero.Id))
            {
                throw new CuratedMetadataException($"Duplicate curated hero id {hero.Id}.");
            }

            if (string.IsNullOrWhiteSpace(hero.Slug))
            {
                throw new CuratedMetadataException($"Curated hero {hero.Id} is missing a slug.");
            }

            if (!seenSlugs.Add(hero.Slug))
            {
                throw new CuratedMetadataException($"Duplicate curated hero slug '{hero.Slug}'.");
            }

            if (hero.Positions is null || !Enum.IsDefined(hero.Positions.Primary))
            {
                throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) has an invalid primary Position.");
            }

            var seenFlex = new HashSet<Position>();
            foreach (var flex in hero.Positions.Flex ?? Array.Empty<Position>())
            {
                if (!Enum.IsDefined(flex))
                {
                    throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) has an invalid flex Position.");
                }

                if (flex == hero.Positions.Primary)
                {
                    throw new CuratedMetadataException(
                        $"Curated hero {hero.Id} ({hero.Slug}) repeats primary Position {flex} in flex.");
                }

                if (!seenFlex.Add(flex))
                {
                    throw new CuratedMetadataException(
                        $"Curated hero {hero.Id} ({hero.Slug}) has duplicate flex Position {flex}.");
                }
            }

            if (hero.Traits is null || hero.Traits.Count == 0)
            {
                throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) must have at least one PlaystyleTrait.");
            }

            var seenTraits = new HashSet<PlaystyleTrait>();
            foreach (var trait in hero.Traits)
            {
                if (!Enum.IsDefined(trait))
                {
                    throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) has an invalid PlaystyleTrait.");
                }

                if (!seenTraits.Add(trait))
                {
                    throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) has duplicate PlaystyleTrait {trait}.");
                }
            }

            if (string.IsNullOrWhiteSpace(hero.CoachingHook))
            {
                throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) is missing a coachingHook.");
            }

            if (hero.CoachingHook.Contains('\n') || hero.CoachingHook.Contains('\r'))
            {
                throw new CuratedMetadataException($"Curated hero {hero.Id} ({hero.Slug}) coachingHook must be a single line.");
            }

            if (hero.CoachingHook.Length > MaxHookLength)
            {
                throw new CuratedMetadataException(
                    $"Curated hero {hero.Id} ({hero.Slug}) coachingHook exceeds {MaxHookLength} characters.");
            }
        }
    }

    /// <summary>
    /// Auto-derives a safe fallback entry when Valve releases a brand-new hero absent from curated metadata.
    /// </summary>
    public static CuratedHeroEntry DeriveFallbackEntry(
        int heroId,
        string slug,
        int complexity,
        IReadOnlyList<string>? dotaConstantsRoles)
    {
        var roles = dotaConstantsRoles ?? Array.Empty<string>();
        var roleSet = new HashSet<string>(roles, StringComparer.OrdinalIgnoreCase);

        var primary = roleSet.Contains("Carry") ? Position.Pos1
            : roleSet.Contains("Support") ? Position.Pos5
            : roleSet.Contains("Durable") || roleSet.Contains("Initiator") ? Position.Pos3
            : roleSet.Contains("Nuker") ? Position.Pos2
            : Position.Pos3;

        var traits = new List<PlaystyleTrait>();
        if (roleSet.Contains("Initiator")) traits.Add(PlaystyleTrait.Initiator);
        if (roleSet.Contains("Durable")) traits.Add(PlaystyleTrait.Frontline);
        if (roleSet.Contains("Disabler")) traits.Add(PlaystyleTrait.HardCC);
        if (roleSet.Contains("Nuker")) traits.Add(PlaystyleTrait.Burst);
        if (roleSet.Contains("Pusher")) traits.Add(PlaystyleTrait.Pusher);
        if (roleSet.Contains("Escape")) traits.Add(PlaystyleTrait.Escape);

        if (traits.Count == 0)
        {
            traits.Add(PlaystyleTrait.Frontline);
        }

        return new CuratedHeroEntry
        {
            Id = heroId,
            Slug = slug,
            Positions = new HeroPositions { Primary = primary, Flex = Array.Empty<Position>() },
            Traits = traits,
            NoMicro = complexity < 3,
            CoachingHook = "New patch hero — review kit timings and lane fit before committing.",
        };
    }
}
