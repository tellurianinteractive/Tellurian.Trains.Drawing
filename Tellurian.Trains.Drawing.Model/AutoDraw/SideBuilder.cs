using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>
/// Builds paths beside a main path from an <see cref="OffsetProfile"/>. Parts with a constant offset
/// are exact parallels (concentric arcs on curves); tapering parts are polylines.
/// </summary>
internal static class SideBuilder
{
    /// <summary>The largest arc angle between two polyline points of a tapering part, degrees.</summary>
    private const double MaxTaperStepDegrees = 2;

    /// <summary>The path beside <paramref name="main"/> from distance <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static SegmentPath Build(SegmentPath main, OffsetProfile profile, double from, double to)
    {
        var breaks = new List<double> { from };
        breaks.AddRange(profile.KnotDistances.Where(s => s > from + Tolerance.Length && s < to - Tolerance.Length));
        breaks.Add(to);

        var segments = new List<Segment>();
        for (var i = 1; i < breaks.Count; i++)
        {
            var (u, v) = (breaks[i - 1], breaks[i]);
            if (v - u < Tolerance.Length) continue;
            var (ou, ov) = (profile.At(u), profile.At(v));
            if (Math.Abs(ou - ov) < Tolerance.Length)
            {
                segments.AddRange(main.Between(u, v).Offset(ou).Segments);
            }
            else
            {
                var points = Samples(main, u, v).Select(s => Beside(main, s, profile.At(s))).ToList();
                for (var p = 1; p < points.Count; p++)
                {
                    if (!points[p - 1].IsCloseTo(points[p])) segments.Add(new LineSegment(points[p - 1], points[p]));
                }
            }
        }
        return new(segments);
    }

    /// <summary>The point at <paramref name="offset"/> to the left of <paramref name="main"/> at distance <paramref name="s"/>.</summary>
    public static Point Beside(SegmentPath main, double s, double offset)
    {
        var pose = main.PoseAt(s);
        return pose.Position + pose.Left * offset;
    }

    /// <summary>
    /// <paramref name="side"/> with each of its arcs made one straight line from where it starts to where it ends, as the
    /// side of a curve built with straight sides (<see cref="CurveSides.Straight"/>).
    /// </summary>
    public static SegmentPath Straightened(SegmentPath side) =>
        new(side.Segments.Select(s => s is ArcSegment ? new LineSegment(s.Start, s.End) : s));

    /// <summary>
    /// How far along the straightened <paramref name="side"/> a line square to the main path at <paramref name="pose"/>
    /// crosses it, as a section divider does; the nearest crossing to the main path, or the nearest end of the side when
    /// there is none.
    /// </summary>
    public static double Across(SegmentPath side, Pose pose)
    {
        var best = (Distance: double.NaN, Offset: double.PositiveInfinity);
        var start = 0.0;
        foreach (var segment in side.Segments)
        {
            var direction = segment.End - segment.Start;
            var denominator = pose.Left.Cross(direction);
            if (Math.Abs(denominator) > Tolerance.Length * Tolerance.Length)
            {
                var toStart = segment.Start - pose.Position;
                var offset = toStart.Cross(direction) / denominator;
                var along = toStart.Cross(pose.Left) / denominator;
                if (along >= -Tolerance.Length / segment.Length && along <= 1 + Tolerance.Length / segment.Length && Math.Abs(offset) < Math.Abs(best.Offset))
                    best = (start + Math.Clamp(along, 0, 1) * segment.Length, offset);
            }
            start += segment.Length;
        }
        return double.IsNaN(best.Distance) ? side.Project(pose.Position).Distance : best.Distance;
    }

    private static List<double> Samples(SegmentPath main, double from, double to)
    {
        var samples = new List<double> { from };
        var start = 0.0;
        foreach (var segment in main.Segments)
        {
            var end = start + segment.Length;
            var a = Math.Max(from, start);
            var b = Math.Min(to, end);
            if (b - a >= Tolerance.Length)
            {
                var steps = segment is ArcSegment arc
                    ? Math.Max(1, (int)Math.Ceiling(Math.Abs(arc.SweepDegrees) * (b - a) / arc.Length / MaxTaperStepDegrees))
                    : 1;
                for (var k = 1; k <= steps; k++) samples.Add(a + (b - a) * k / steps);
            }
            start = end;
        }
        return samples;
    }
}
