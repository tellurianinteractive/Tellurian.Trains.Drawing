namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>What skp2module does.</summary>
internal enum ConverterMode
{
    /// <summary>Converts SketchUp files on disk.</summary>
    Files,

    /// <summary>Downloads the SketchUp drawings of the Registry's modules and converts them.</summary>
    Registry,

    /// <summary>Auto-draws the Registry's line modules without drawings from their measures.</summary>
    AutoDraw,

    /// <summary>Uploads module drawings to the Registry.</summary>
    Upload,
}
