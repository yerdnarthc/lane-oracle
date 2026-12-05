namespace LaneOracle.Core.Drafting;

/// <summary>
/// Hard filters applied to Candidate Heroes. The default criteria accept every hero.
/// </summary>
public sealed record HeroCriteria
{
    public static HeroCriteria Default { get; } = new();

    public Position? DesiredPosition { get; init; }

    public PrimaryAttribute? DesiredAttribute { get; init; }

    public IReadOnlyList<PlaystyleTrait> RequiredTraits { get; init; } = Array.Empty<PlaystyleTrait>();

    public int MaxComplexity { get; init; } = int.MaxValue;

    public bool NoMicroOnly { get; init; }
}
