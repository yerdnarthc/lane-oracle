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
