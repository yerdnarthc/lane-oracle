namespace LaneOracle.Web.Components;

public enum CaptureTargetKind
{
    Ally,
    Enemy,
    Ban,
}

public readonly record struct DraftCaptureTarget(CaptureTargetKind Kind, int SlotIndex = 0)
{
    public static DraftCaptureTarget Ally(int slotIndex) => new(CaptureTargetKind.Ally, slotIndex);

    public static DraftCaptureTarget Enemy(int slotIndex) => new(CaptureTargetKind.Enemy, slotIndex);

    public static DraftCaptureTarget Ban => new(CaptureTargetKind.Ban);

    public string DisplayLabel => Kind switch
    {
        CaptureTargetKind.Ally => $"Allied {SlotIndex + 1}",
        CaptureTargetKind.Enemy => $"Enemy {SlotIndex + 1}",
        CaptureTargetKind.Ban => "Banned Heroes",
        _ => string.Empty,
    };
}
