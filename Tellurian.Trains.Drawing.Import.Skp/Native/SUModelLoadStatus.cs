namespace Tellurian.Trains.Drawing.Import.Skp.Native;

/// <summary>How a model was opened (<c>SUModelLoadStatus</c>).</summary>
internal enum SUModelLoadStatus
{
    Success,
    /// <summary>The file is of a later SketchUp version than the API; what the API doesn't know may be missing.</summary>
    SuccessMoreRecent,
}
