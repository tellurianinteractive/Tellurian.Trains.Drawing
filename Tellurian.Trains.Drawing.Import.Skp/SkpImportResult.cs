namespace Tellurian.Trains.Drawing.Import.Skp;

/// <summary>The result of <see cref="SketchUpSession.Import"/>.</summary>
public sealed record SkpImportResult
{
    /// <summary>The module recognised in the file, with what the user should know about it.</summary>
    public required ModuleImportResult Import { get; init; }

    /// <summary>The SketchUp version the file was saved with; null when it couldn't be read.</summary>
    public string? SketchUpVersion { get; init; }

    /// <summary>
    /// How far the lowest and highest edge are apart, millimetres: 0 in a flat drawing. In a 3D model the edges below
    /// the top are seen from above too, which may disturb the recognition.
    /// </summary>
    public double Depth { get; init; }

    /// <summary>The file is of a later SketchUp version than the API, which may have left out what it doesn't know.</summary>
    public bool IsMoreRecentThanApi { get; init; }
}
