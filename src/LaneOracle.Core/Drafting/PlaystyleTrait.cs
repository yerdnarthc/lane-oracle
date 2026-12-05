using System.Text.Json.Serialization;

namespace LaneOracle.Core.Drafting;

/// <summary>
/// One of the eight functional kit capabilities used as a hard filter and team-need signal.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<PlaystyleTrait>))]
public enum PlaystyleTrait
{
    Initiator,
    Frontline,
    HardCC,
    Burst,
    Waveclear,
    Save,
    Pusher,
    Escape,
}

public static class PlaystyleTraitExtensions
{
    public static string ToDisplayName(this PlaystyleTrait trait) => trait switch
    {
        PlaystyleTrait.HardCC => "Hard CC",
        _ => trait.ToString(),
    };
}
