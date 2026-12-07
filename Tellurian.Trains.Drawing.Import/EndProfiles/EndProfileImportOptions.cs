namespace Tellurian.Trains.Drawing.Import.EndProfiles;

/// <summary>What the import of an end profile drawing needs to know beyond the drawing.</summary>
public sealed record EndProfileImportOptions
{
    /// <summary>The import with the end profile taken to be in H0.</summary>
    public static EndProfileImportOptions Default { get; } = new();

    /// <summary>The short name of the scale the end profile gets, e.g. "H0".</summary>
    public string Scale { get; init; } = "H0";

    /// <summary>
    /// The gauge of tracks whose rails aren't drawn, mm (<see cref="ImportTolerances.DefaultGauge"/>); it also sets how wide
    /// a track bed must be for a track, and how far apart tracks sharing one bed are (<see cref="TrackSpacing"/>).
    /// Drawn rails give their own gauge.
    /// </summary>
    public double Gauge { get; init; } = ImportTolerances.DefaultGauge;

    /// <summary>The distance between the centres of tracks sharing one track bed, mm.</summary>
    public double TrackSpacing => Gauge * ImportTolerances.TrackSpacingPerGauge;

    /// <summary>The narrowest track bed a track can stand on: the length of its sleepers, mm.</summary>
    public double MinTrackBedWidth => TrackCrossSection.SleeperLength(Gauge);
}
