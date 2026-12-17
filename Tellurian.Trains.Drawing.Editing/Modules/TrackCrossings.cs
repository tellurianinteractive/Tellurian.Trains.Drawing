using System.Runtime.CompilerServices;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The points where tracks drawn as polylines (<see cref="ModuleTrackPlan"/>) cross: where the lines of two tracks meet
/// and both go on, also as two tracks each split there, their parts going on straight. Where a track ends on another,
/// they meet as a turnout, not a crossing.
/// </summary>
public static class TrackCrossings
{
    /// <summary>The crossings of each drawing, worked out once: a drawing is replaced, not changed, when it is edited.</summary>
    private static readonly ConditionalWeakTable<ModuleDrawing, IReadOnlyList<TrackCrossing>> Found = [];

    /// <summary>The crossings of <paramref name="drawing"/>'s tracks, in order from left to right, then from bottom to top.</summary>
    public static IReadOnlyList<TrackCrossing> Of(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return Found.GetValue(drawing, Find);
    }

    /// <summary>The index of the crossing within <paramref name="tolerance"/> of <paramref name="point"/>, the nearest; null when there is none.</summary>
    public static int? Near(ModuleDrawing drawing, Point point, double tolerance)
    {
        var crossings = Of(drawing);
        int? nearest = null;
        for (var i = 0; i < crossings.Count; i++)
        {
            var distance = crossings[i].At.DistanceTo(point);
            if (distance <= tolerance && (nearest is not { } n || distance < crossings[n].At.DistanceTo(point))) nearest = i;
        }
        return nearest;
    }

    private static IReadOnlyList<TrackCrossing> Find(ModuleDrawing drawing)
    {
        var tracks = drawing.TrackElements.Where(ModuleTrackPlan.IsPolyline).Select(t => (t.Id, Points: ModuleTrackPlan.Points(t))).ToList();
        var crossings = new List<TrackCrossing>();
        for (var a = 0; a < tracks.Count; a++)
        {
            for (var b = a + 1; b < tracks.Count; b++)
            {
                var (first, second) = (tracks[a], tracks[b]);
                for (var i = 0; i + 1 < first.Points.Count; i++)
                {
                    for (var j = 0; j + 1 < second.Points.Count; j++)
                    {
                        if (Intersection(first.Points[i], first.Points[i + 1], second.Points[j], second.Points[j + 1]) is not { } at) continue;
                        // Where either track ends, they meet as a turnout.
                        if (IsEnd(first.Points, at) || IsEnd(second.Points, at)) continue;
                        if (crossings.Any(c => c.At.IsCloseTo(at, ModuleGeometry.CornerTolerance) && c.FirstTrack == first.Id && c.SecondTrack == second.Id)) continue;
                        crossings.Add(new(at, first.Id, second.Id, (first.Points[i + 1] - first.Points[i]).Direction, (second.Points[j + 1] - second.Points[j]).Direction));
                    }
                }
            }
        }
        // Where tracks end, two going on straight from each other are one track through the point, as a track split at a
        // slip: four such ends, two straight tracks, are a crossing too.
        foreach (var at in tracks.SelectMany(t => new[] { t.Points[0], t.Points[^1] }))
        {
            if (crossings.Exists(c => c.At.IsCloseTo(at, ModuleGeometry.CornerTolerance))) continue;
            if (Throughs([.. tracks.SelectMany(t => Arms(t.Id, t.Points, at))]) is [var first, var second])
                crossings.Add(new(at, first.Track, second.Track, first.Heading, second.Heading));
        }
        return [.. crossings.OrderBy(c => c.At.X).ThenBy(c => c.At.Y)];
    }

    /// <summary>Two directions are one track through a point when they are this close to opposite, degrees.</summary>
    private const double StraightOn = 1;

    /// <summary>The directions track <paramref name="id"/> leaves <paramref name="at"/> in: one from an end, two from a point or a line between them.</summary>
    private static IEnumerable<(int Track, Angle Heading)> Arms(int id, IReadOnlyList<Point> points, Point at)
    {
        for (var i = 0; i < points.Count; i++)
        {
            if (!points[i].IsCloseTo(at, ModuleGeometry.CornerTolerance)) continue;
            if (i > 0) yield return (id, (points[i - 1] - at).Direction);
            if (i < points.Count - 1) yield return (id, (points[i + 1] - at).Direction);
            yield break;
        }
        for (var i = 0; i + 1 < points.Count; i++)
        {
            if (!Measure.ClosestPointOnSegment(at, points[i], points[i + 1]).IsCloseTo(at, ModuleGeometry.CornerTolerance)) continue;
            var heading = (points[i + 1] - points[i]).Direction;
            yield return (id, heading);
            yield return (id, heading + Angle.Half);
            yield break;
        }
    }

    /// <summary>Four directions as two tracks through a point, at an angle to each other; none for other directions.</summary>
    private static IReadOnlyList<(int Track, Angle Heading)> Throughs(IReadOnlyList<(int Track, Angle Heading)> arms)
    {
        if (arms.Count != 4) return [];
        var opposite = Enumerable.Range(1, 3).Where(j => IsStraightOn(arms[0].Heading, arms[j].Heading)).ToList();
        if (opposite is not [var j]) return [];
        var others = Enumerable.Range(1, 3).Where(k => k != j).ToList();
        if (!IsStraightOn(arms[others[0]].Heading, arms[others[1]].Heading) || IsStraightOn(arms[0].Heading, arms[others[0]].Heading + Angle.Half)) return [];
        return [arms[0], arms[others[0]]];
    }

    private static bool IsStraightOn(Angle a, Angle b) => Math.Abs((a - b - Angle.Half).Signed.Degrees) <= StraightOn;

    private static bool IsEnd(IReadOnlyList<Point> points, Point at) =>
        points[0].IsCloseTo(at, ModuleGeometry.CornerTolerance) || points[^1].IsCloseTo(at, ModuleGeometry.CornerTolerance);

    /// <summary>Where the lines from <paramref name="a"/> to <paramref name="b"/> and from <paramref name="c"/> to <paramref name="d"/> meet, their ends included; null when they don't, or are parallel.</summary>
    private static Point? Intersection(Point a, Point b, Point c, Point d)
    {
        var (r, s) = (b - a, d - c);
        var cross = r.Cross(s);
        if (Math.Abs(cross) <= Tolerance.Collinear * r.Length * s.Length) return null;
        var t = (c - a).Cross(s) / cross;
        var u = (c - a).Cross(r) / cross;
        var (marginT, marginU) = (ModuleGeometry.CornerTolerance / r.Length, ModuleGeometry.CornerTolerance / s.Length);
        if (t < -marginT || t > 1 + marginT || u < -marginU || u > 1 + marginU) return null;
        return a + r * t;
    }
}
