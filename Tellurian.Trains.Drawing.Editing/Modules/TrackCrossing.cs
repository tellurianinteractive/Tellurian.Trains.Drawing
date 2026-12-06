using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// A point where two tracks drawn as polylines cross, both going on (<see cref="TrackCrossings"/>): a flat crossing unless
/// it is marked as a single or double slip.
/// </summary>
/// <param name="At">Where the tracks cross.</param>
/// <param name="FirstTrack">The element id of one track.</param>
/// <param name="SecondTrack">The element id of the other track.</param>
/// <param name="FirstHeading">The direction of the first track there.</param>
/// <param name="SecondHeading">The direction of the second track there.</param>
public sealed record TrackCrossing(Point At, int FirstTrack, int SecondTrack, Angle FirstHeading, Angle SecondHeading)
{
    /// <summary>The angle between the tracks, 0–90 degrees.</summary>
    public double CrossingAngle
    {
        get
        {
            var difference = Math.Abs((SecondHeading - FirstHeading).Normalized.Degrees) % 180;
            return difference > 90 ? 180 - difference : difference;
        }
    }

    /// <summary>
    /// The directions into the two obtuse angles between the tracks, opposite each other: where the curve of a slip runs,
    /// letting a train turn from one track to the other (<see cref="CrossingSlips.ObtuseAngles"/>).
    /// </summary>
    public IReadOnlyList<Angle> ObtuseAngles => CrossingSlips.ObtuseAngles(FirstHeading, SecondHeading);
}
