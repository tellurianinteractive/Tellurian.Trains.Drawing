using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>
/// The main path of an imported module with two end plates: the centre line from the first plate to the second, which
/// the module's measures are taken along (length, straight, radius, angle and width, <c>ModuleMeasurement</c>). Only the
/// simple shapes, whose measures the plates tell for sure: plates facing each other in line give a straight, and plates
/// at an angle, equally far from the corner a curve between them turns round, give one curve of one radius. Every other
/// shape (one or more than two plates, curves with straights or of several radii, plates out of line, a turn of more than
/// <see cref="ImportTolerances.MaxMainPathTurn"/>) gets none, and its measures stay unknown.
/// </summary>
internal static class MainPathFinder
{
    /// <summary>The main path from the first end plate to the second; null when the plates don't show it.</summary>
    public static SegmentPath? Find(IReadOnlyList<ModuleEndPlate> plates)
    {
        ArgumentNullException.ThrowIfNull(plates);
        if (plates.Count != 2) return null;
        var start = plates[0].Pose.Reversed();
        var end = plates[1].Pose;
        var turn = (end.Heading - start.Heading).Signed.Degrees;
        var chord = end.Position - start.Position;
        var builder = new PathBuilder(start);
        if (Math.Abs(turn) <= ImportTolerances.StraightAngle)
        {
            var along = start.Forward.Dot(chord);
            if (Math.Abs(start.Forward.Cross(chord)) > ImportTolerances.MainPathMismatch || along <= 0) return null;
            return builder.Straight(along).Build();
        }
        if (Math.Abs(turn) > ImportTolerances.MaxMainPathTurn) return null;
        // start + toCorner·forward(start) = end − fromCorner·forward(end): the corner the curve turns round.
        var sine = start.Forward.Cross(end.Forward);
        var toCorner = chord.Cross(end.Forward) / sine;
        var fromCorner = start.Forward.Cross(chord) / sine;
        if (toCorner <= 0 || fromCorner <= 0 || Math.Abs(toCorner - fromCorner) > ImportTolerances.MainPathMismatch) return null;
        var radius = (toCorner + fromCorner) / 2 / Math.Tan(Math.Abs(turn) / 2 * Math.PI / 180);
        return builder.Curve(radius, turn).Build();
    }
}
