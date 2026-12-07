namespace Tellurian.Trains.Drawing.Import;

/// <summary>What the import of a module drawing needs to know beyond the drawing.</summary>
public sealed record ImportOptions
{
    /// <summary>The import with the drawing taken to be in H0.</summary>
    public static ImportOptions Default { get; } = new();

    /// <summary>
    /// The scale of the module, as the denominator: 87 for H0 (<see cref="ImportTolerances.DefaultScale"/>). A circle is a
    /// turntable when it holds locomotives from <see cref="ImportTolerances.MinTurntableLocomotive"/> to
    /// <see cref="ImportTolerances.MaxTurntableLocomotive"/> at this scale, with a pit at most
    /// <see cref="ImportTolerances.TurntablePitMargin"/> times longer than the longest.
    /// </summary>
    public double Scale { get; init; } = ImportTolerances.DefaultScale;

    /// <summary>The smallest diameter of a turntable at <see cref="Scale"/>, mm.</summary>
    public double MinTurntableDiameter => ImportTolerances.MinTurntableLocomotive / Scale;

    /// <summary>The largest diameter of a turntable at <see cref="Scale"/>, mm: a pit somewhat longer than the longest locomotive.</summary>
    public double MaxTurntableDiameter => ImportTolerances.MaxTurntableLocomotive * ImportTolerances.TurntablePitMargin / Scale;
}
