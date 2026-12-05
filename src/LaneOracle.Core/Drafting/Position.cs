using System.Text.Json.Serialization;

namespace LaneOracle.Core.Drafting;

/// <summary>
/// One of the five ranked farm-priority and lane assignments a hero can fill.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<Position>))]
public enum Position
{
    Pos1,
    Pos2,
    Pos3,
    Pos4,
    Pos5,
}

public static class PositionExtensions
{
    public static string ToDisplayName(this Position position) => position switch
    {
        Position.Pos1 => "Pos 1 (Carry)",
        Position.Pos2 => "Pos 2 (Midlaner)",
        Position.Pos3 => "Pos 3 (Offlaner)",
        Position.Pos4 => "Pos 4 (Soft Support)",
        Position.Pos5 => "Pos 5 (Hard Support)",
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
    };

    public static string ToShortName(this Position position) => position switch
    {
        Position.Pos1 => "Pos 1",
        Position.Pos2 => "Pos 2",
        Position.Pos3 => "Pos 3",
        Position.Pos4 => "Pos 4",
        Position.Pos5 => "Pos 5",
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
    };
}
