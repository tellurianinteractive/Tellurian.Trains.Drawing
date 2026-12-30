namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// A part of a track marked to be made a station track (spec MD-8): between two distances in mm along track element
/// <paramref name="TrackId"/>, from its first point towards its last, <paramref name="From"/> before <paramref name="To"/>.
/// </summary>
public readonly record struct TrackPart(int TrackId, double From, double To)
{
    /// <summary>The length of the part, mm.</summary>
    public double Length => To - From;
}
