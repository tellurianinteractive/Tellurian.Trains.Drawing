using Tellurian.Trains.Drawing.Import.Dxf;

namespace Tellurian.Trains.Drawing.Import.Skp;

/// <summary>A SketchUp model read by <see cref="SkpReader"/>.</summary>
internal sealed record SkpDrawing
{
    /// <summary>The model's edges seen from above, millimetres.</summary>
    public required CadDrawing Drawing { get; init; }

    /// <summary>How far the lowest and highest edge are apart, millimetres; 0 in a flat drawing.</summary>
    public double Depth { get; init; }

    /// <summary>The file is of a later SketchUp version than the API, which may have left out what it doesn't know.</summary>
    public bool IsMoreRecentThanApi { get; init; }
}
