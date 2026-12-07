using System.Buffers;
using System.Text;
using System.Text.Json;

namespace LaneOracle.Core.Drafting;

/// <summary>
/// Persisted player filter criteria and Personal Hero Pool preferences (laneoracle.prefs.v1).
/// </summary>
public sealed record PlayerPreferences
{
    public const string StorageKey = "laneoracle.prefs.v1";

    public const int SchemaVersion = 1;

    private const int MinPositionValue = 0;
    private const int MaxPositionValue = 5;
    private const int MinAttributeValue = 0;
    private const int MaxAttributeValue = 4;
    private const int MinTraitValue = 0;
    private const int MaxTraitValue = 7;
    private const int MinComplexityValue = 1;
    private const int MaxComplexityValue = 3;

    public static PlayerPreferences Default { get; } = new();

    public HeroCriteria Criteria { get; init; } = HeroCriteria.Default;

    public PersonalHeroPool HeroPool { get; init; } = PersonalHeroPool.Default;

    public PlayerPreferences PruneUnknownHeroes(IReadOnlySet<int> validHeroIds)
    {
        ArgumentNullException.ThrowIfNull(validHeroIds);

        var prunedExcluded = HeroPool.ExcludedHeroIds
            .Where(validHeroIds.Contains)
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        var prunedComfort = HeroPool.ComfortHeroIds
            .Where(validHeroIds.Contains)
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        return this with
        {
            HeroPool = HeroPool with
            {
                ExcludedHeroIds = prunedExcluded,
                ComfortHeroIds = prunedComfort,
            },
        };
    }

    public string ToJson()
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", SchemaVersion);
            writer.WriteNumber("position", Criteria.DesiredPosition is { } pos ? (int)pos + 1 : 0);
            writer.WriteNumber("primaryAttribute", Criteria.DesiredAttribute is { } attr ? (int)attr + 1 : 0);

            writer.WriteStartArray("traits");
            foreach (var trait in Criteria.RequiredTraits.Distinct().OrderBy(t => (int)t))
            {
                writer.WriteNumberValue((int)trait);
            }

            writer.WriteEndArray();

            var maxComplexity = Criteria.MaxComplexity >= MaxComplexityValue
                ? MaxComplexityValue
                : Math.Clamp(Criteria.MaxComplexity, MinComplexityValue, MaxComplexityValue);
            writer.WriteNumber("maxComplexity", maxComplexity);
            writer.WriteBoolean("noMicroOnly", Criteria.NoMicroOnly);
            writer.WriteBoolean("comfortPoolOnly", HeroPool.ComfortPoolOnly);

            writer.WriteStartArray("excludedHeroIds");
            foreach (var id in HeroPool.ExcludedHeroIds.Distinct().OrderBy(id => id))
            {
                writer.WriteNumberValue(id);
            }

            writer.WriteEndArray();

            writer.WriteStartArray("comfortHeroIds");
            foreach (var id in HeroPool.ComfortHeroIds.Distinct().OrderBy(id => id))
            {
                writer.WriteNumberValue(id);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    public static PlayerPreferences FromJson(string? json, IReadOnlySet<int>? validHeroIds = null)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Default;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Default;
            }

            if (!TryGetStrictInt(root, "version", out var version) || version != SchemaVersion)
            {
                return Default;
            }

            if (!TryGetStrictInt(root, "position", out var positionValue)
                || positionValue < MinPositionValue
                || positionValue > MaxPositionValue)
            {
                return Default;
            }

            if (!TryGetStrictInt(root, "primaryAttribute", out var attributeValue)
                || attributeValue < MinAttributeValue
                || attributeValue > MaxAttributeValue)
            {
                return Default;
            }

            if (!TryGetStrictIntArray(root, "traits", out var traitValues))
            {
                return Default;
            }

            var traits = new List<PlaystyleTrait>(traitValues.Length);
            foreach (var traitValue in traitValues)
            {
                if (traitValue < MinTraitValue || traitValue > MaxTraitValue)
                {
                    return Default;
                }

                var trait = (PlaystyleTrait)traitValue;
                if (!traits.Contains(trait))
                {
                    traits.Add(trait);
                }
            }

            if (!TryGetStrictInt(root, "maxComplexity", out var maxComplexityValue)
                || maxComplexityValue < MinComplexityValue
                || maxComplexityValue > MaxComplexityValue)
            {
                return Default;
            }

            if (!TryGetStrictBool(root, "noMicroOnly", out var noMicroOnly))
            {
                return Default;
            }

            if (!TryGetStrictBool(root, "comfortPoolOnly", out var comfortPoolOnly))
            {
                return Default;
            }

            if (!TryGetStrictIntArray(root, "excludedHeroIds", out var excludedHeroIds))
            {
                return Default;
            }

            if (!TryGetStrictIntArray(root, "comfortHeroIds", out var comfortHeroIds))
            {
                return Default;
            }

            var preferences = new PlayerPreferences
            {
                Criteria = new HeroCriteria
                {
                    DesiredPosition = positionValue == 0 ? null : (Position)(positionValue - 1),
                    DesiredAttribute = attributeValue == 0 ? null : (PrimaryAttribute)(attributeValue - 1),
                    RequiredTraits = traits.OrderBy(t => (int)t).ToArray(),
                    MaxComplexity = maxComplexityValue >= MaxComplexityValue ? int.MaxValue : maxComplexityValue,
                    NoMicroOnly = noMicroOnly,
                },
                HeroPool = new PersonalHeroPool
                {
                    ComfortPoolOnly = comfortPoolOnly,
                    ExcludedHeroIds = excludedHeroIds.Distinct().OrderBy(id => id).ToArray(),
                    ComfortHeroIds = comfortHeroIds.Distinct().OrderBy(id => id).ToArray(),
                },
            };

            return validHeroIds is not null
                ? preferences.PruneUnknownHeroes(validHeroIds)
                : preferences;
        }
        catch (JsonException)
        {
            return Default;
        }
    }

    private static bool TryGetStrictInt(JsonElement root, string propertyName, out int value)
    {
        value = default;
        return root.TryGetProperty(propertyName, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out value);
    }

    private static bool TryGetStrictBool(JsonElement root, string propertyName, out bool value)
    {
        value = default;
        if (!root.TryGetProperty(propertyName, out var element))
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.True)
        {
            value = true;
            return true;
        }

        if (element.ValueKind == JsonValueKind.False)
        {
            value = false;
            return true;
        }

        return false;
    }

    private static bool TryGetStrictIntArray(JsonElement root, string propertyName, out int[] values)
    {
        values = Array.Empty<int>();
        if (!root.TryGetProperty(propertyName, out var element)
            || element.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var list = new List<int>(element.GetArrayLength());
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Number || !item.TryGetInt32(out var number))
            {
                return false;
            }

            list.Add(number);
        }

        values = list.ToArray();
        return true;
    }
}
