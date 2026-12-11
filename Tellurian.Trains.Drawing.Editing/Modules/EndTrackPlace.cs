using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>Which of an end's tracks, as the drawing shows it.</summary>
public enum EndTrackPosition
{
    /// <summary>The end has one track.</summary>
    Only,
    Upper,
    Lower,
    Left,
    Right,

    /// <summary>The middle one of three tracks.</summary>
    Middle,

    /// <summary>One of four or more tracks, counted from the top or from the left (<see cref="EndTrackPlace.Number"/>).</summary>
    Numbered,
}

/// <summary>
/// An end profile track of a module named for the reader: the end's label and which of its tracks, as the drawing shows
/// them, e.g. "end B, upper track" (<see cref="Of"/>).
/// </summary>
/// <param name="End">The label of the exit, e.g. "B".</param>
/// <param name="Position">Which of the end's tracks.</param>
/// <param name="Number">The track's number, counted from 1 at the top, or at the left on an end plate running across the drawing.</param>
public sealed record EndTrackPlace(string End, EndTrackPosition Position, int Number)
{
    /// <summary>
    /// The end profile track of <paramref name="drawing"/> at <paramref name="at"/>, within the corner tolerance; null when
    /// there is none. On an end plate running up and down in the drawing the tracks are upper and lower, on one running
    /// across it left and right.
    /// </summary>
    public static EndTrackPlace? Of(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles, Point at)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        foreach (var exit in drawing.Exits)
        {
            if (exit.EndProfileFrom(endProfiles) is not { } profile) continue;
            var positions = ModuleGeometry.TrackPositions(exit, profile).Select(p => p.Position).ToList();
            if (!positions.Any(p => p.IsCloseTo(at, ModuleGeometry.CornerTolerance))) continue;

            var forward = exit.Pose.Forward;
            var isUpAndDown = Math.Abs(forward.X) >= Math.Abs(forward.Y);
            var ordered = isUpAndDown ? positions.OrderByDescending(p => p.Y).ToList() : positions.OrderBy(p => p.X).ToList();
            var index = ordered.FindIndex(p => p.IsCloseTo(at, ModuleGeometry.CornerTolerance));
            return new(exit.Label, PositionOf(index, ordered.Count, isUpAndDown), index + 1);
        }
        return null;
    }

    private static EndTrackPosition PositionOf(int index, int count, bool isUpAndDown) => count switch
    {
        1 => EndTrackPosition.Only,
        > 3 => EndTrackPosition.Numbered,
        _ when index == 0 => isUpAndDown ? EndTrackPosition.Upper : EndTrackPosition.Left,
        _ when index == count - 1 => isUpAndDown ? EndTrackPosition.Lower : EndTrackPosition.Right,
        _ => EndTrackPosition.Middle,
    };
}
