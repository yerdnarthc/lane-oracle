using System.Text.Json.Serialization;

namespace LaneOracle.Core.Drafting;

/// <summary>
/// A hero's innate Dota 2 attribute class.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<PrimaryAttribute>))]
public enum PrimaryAttribute
{
    Strength,
    Agility,
    Intelligence,
    Universal,
}

public static class PrimaryAttributeExtensions
{
    public static string ToShortName(this PrimaryAttribute attribute) => attribute switch
    {
        PrimaryAttribute.Strength => "STR",
        PrimaryAttribute.Agility => "AGI",
        PrimaryAttribute.Intelligence => "INT",
        PrimaryAttribute.Universal => "UNI",
        _ => throw new ArgumentOutOfRangeException(nameof(attribute), attribute, null),
    };

    public static string ToDisplayName(this PrimaryAttribute attribute) => attribute.ToString();
}
