using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>A distance from the reference point of an anchor module to a wall or obstacle.</summary>
/// <param name="Element">The wall or obstacle.</param>
/// <param name="From">The reference point in the locality.</param>
/// <param name="To">The point measured to: straight out from a wall, also beyond its end, or the nearest point of an obstacle.</param>
/// <param name="Distance">The distance in mm; negative on the other side of the wall or inside the obstacle.</param>
public sealed record AnchorMeasure(LocalityElementReference Element, Point From, Point To, double Distance);

/// <summary>How the people setting up find where the anchor module goes (HP-21).</summary>
/// <param name="First">The distance to the first wall or obstacle.</param>
/// <param name="Second">The distance to the second.</param>
/// <param name="Angle">The angle between the module and the wall chosen for it, from -90° to 90°, 0 when they are parallel; null when none is.</param>
public sealed record AnchorSetup(AnchorMeasure First, AnchorMeasure Second, Angle? Angle);

/// <summary>Works out the measures of an anchor from its pose, and its pose from typed measures.</summary>
public static class AnchorMeasures
{
    private const int Iterations = 50;

    /// <summary>The step that the direction of a distance is worked out by, mm.</summary>
    private const double Step = 0.01;

    /// <summary>The least angle between two walls that a position can be measured from, degrees.</summary>
    private const double LeastAngle = 20;

    /// <summary>The least sine of the angle between two distances that give a position.</summary>
    private const double LeastDeterminant = 1e-3;

    /// <summary>The measures of <paramref name="anchor"/>; null when it has none, or what they refer to is gone.</summary>
    public static AnchorSetup? Of(LayoutDrawing plan, Anchor anchor)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(anchor);
        if (anchor.Dimensions is not { } dimensions || PointOf(plan, anchor, dimensions.ReferencePoint) is not { } point) return null;
        if (Measured(plan.Locality, dimensions.First, point) is not { } first || Measured(plan.Locality, dimensions.Second, point) is not { } second) return null;
        return new(first, second, dimensions.AngleWall is int wall && DirectionOf(plan.Locality, wall) is { } direction ? ToWall(anchor.Pose.Heading - direction) : null);
    }

    /// <summary>
    /// Measures to start from: from the corner of an end nearest to a wall, to that wall and the nearest one at an angle to it.
    /// Null when the module has no ends or the locality no such walls.
    /// </summary>
    public static AnchorDimensions? Suggested(LayoutDrawing plan, Anchor anchor)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(anchor);
        var references = ReferencePoints.Of(plan.Layout, anchor.ModuleId);
        var corners = references.Where(r => r.Kind == ReferencePointKind.PlateCorner).ToList();
        var walls = Enumerable.Range(0, plan.Locality.WallCount).Where(w => DirectionOf(plan.Locality, w) is not null).ToList();
        var measures = (corners.Count > 0 ? corners : references)
            .SelectMany(r => walls.Select(w => (Reference: r, Wall: w, Distance: Math.Abs(Measured(plan.Locality, LocalityElementReference.Wall(w), PointOf(plan, anchor, r)!.Value)!.Distance))))
            .OrderBy(m => Math.Round(m.Distance)).ToList();
        if (measures.Count == 0) return null;
        var first = measures[0];
        return measures.Where(m => m.Reference == first.Reference && IsAtAngle(plan.Locality, first.Wall, m.Wall)).Select(m => (int?)m.Wall).FirstOrDefault() is int second
            ? new() { ReferencePoint = first.Reference, First = LocalityElementReference.Wall(first.Wall), Second = LocalityElementReference.Wall(second), AngleWall = first.Wall }
            : null;
    }

    /// <summary>
    /// Moves the anchor of the group of <paramref name="moduleId"/>, and the group with it, so that its distances are those
    /// given. Nothing is changed when there is no such place, as when both are measured to parallel walls, or the anchor is locked.
    /// </summary>
    public static IEditCommand<LayoutDrawing> SetDistances(int moduleId, double first, double second) => Changed(moduleId, (plan, anchor, dimensions, point) =>
        Solve(plan.Locality, dimensions, point, first, second) is { } position ? anchor.Pose with { Position = anchor.Pose.Position + (position - point) } : null);

    /// <summary>Turns the group of <paramref name="moduleId"/> around the reference point, so that the anchor module is at <paramref name="angle"/> to the wall its angle is given to, the way round that turns it least.</summary>
    public static IEditCommand<LayoutDrawing> SetAngle(int moduleId, Angle angle) => Changed(moduleId, (plan, anchor, dimensions, point) =>
    {
        if (dimensions.AngleWall is not int wall || DirectionOf(plan.Locality, wall) is not { } direction) return null;
        var heading = new[] { direction + angle, direction + angle + Angle.Half }.MinBy(h => Math.Round(Math.Abs((h - anchor.Pose.Heading).Signed.Degrees), 3)).Normalized;
        return new(point + (anchor.Pose.Position - point).Rotated(heading - anchor.Pose.Heading), heading);
    });

    private static Angle ToWall(Angle turned)
    {
        var signed = turned.Signed.Degrees;
        return new(signed > Angle.Quarter.Degrees + Tolerance.Angle ? signed - Angle.Half.Degrees : signed <= -Angle.Quarter.Degrees + Tolerance.Angle ? signed + Angle.Half.Degrees : signed);
    }

    /// <summary>The direction of a straight wall; null for one that is bent or has no length.</summary>
    public static Angle? DirectionOf(LocalityDrawing locality, int wall)
    {
        ArgumentNullException.ThrowIfNull(locality);
        return wall >= 0 && wall < locality.WallCount && locality.Wall(wall) is LineSegment { HasLength: true } segment ? (segment.End - segment.Start).Direction : null;
    }

    private static EditCommand<LayoutDrawing> Changed(int moduleId, Func<LayoutDrawing, Anchor, AnchorDimensions, Point, Pose?> change) => new("Measures", plan =>
    {
        var edited = plan.EditedPlan();
        if (LayoutPlanCommands.AnchorOf(edited, moduleId) is not { IsLocked: false, Dimensions: { } dimensions } anchor) return plan;
        if (PointOf(edited, anchor, dimensions.ReferencePoint) is not { } point || change(edited, anchor, dimensions, point) is not { } pose) return plan;
        anchor.Pose = pose;
        return edited;
    });

    private static Point? PointOf(LayoutDrawing plan, Anchor anchor, AnchorReferencePoint reference) =>
        ReferencePoints.PositionOf(plan.Layout, anchor.ModuleId, reference) is { } point ? Transform.FromPose(anchor.Pose).Apply(point) : null;

    private static bool IsAtAngle(LocalityDrawing locality, int first, int second)
    {
        var between = Math.Abs((DirectionOf(locality, first)!.Value - DirectionOf(locality, second)!.Value).Signed.Degrees);
        return Math.Min(between, Angle.Half.Degrees - between) >= LeastAngle;
    }

    private static AnchorMeasure? Measured(LocalityDrawing locality, LocalityElementReference element, Point point)
    {
        if (element.Kind == LocalityElementKind.Obstacle)
        {
            if (element.ObstacleId is not int id || locality.FindObstacle(id) is not { } obstacle) return null;
            var area = obstacle.Area.Tessellate();
            var closest = area.Edges().Select(e => Measure.ClosestPointOnSegment(point, e.Start, e.End)).MinBy(p => p.DistanceTo(point));
            return new(element, point, closest, area.Contains(point) ? -closest.DistanceTo(point) : closest.DistanceTo(point));
        }
        if (element.WallIndex is not int wall || wall < 0 || wall >= locality.WallCount || locality.Wall(wall) is not { HasLength: true } segment) return null;
        var walls = locality.Outline.Tessellate();
        if (DirectionOf(locality, wall) is { } direction)
        {
            var inward = Vector.FromAngle(direction + (walls.IsCounterClockwise ? Angle.Quarter : -Angle.Quarter));
            var distance = (point - segment.Start).Dot(inward);
            return new(element, point, point - inward * distance, distance);
        }
        var nearest = segment.PointAt(segment.ClosestDistance(point));
        return new(element, point, nearest, (walls.Contains(point) ? 1 : -1) * nearest.DistanceTo(point));
    }

    /// <summary>The point at the two distances, from <paramref name="start"/> by Newton's method; exact at once for straight walls.</summary>
    private static Point? Solve(LocalityDrawing locality, AnchorDimensions dimensions, Point start, double first, double second)
    {
        (double First, double Second)? Error(Point p) =>
            Measured(locality, dimensions.First, p) is { } a && Measured(locality, dimensions.Second, p) is { } b ? (a.Distance - first, b.Distance - second) : null;
        var point = start;
        for (var i = 0; i < Iterations; i++)
        {
            if (Error(point) is not { } error || Error(point + new Vector(Step, 0)) is not { } right || Error(point + new Vector(0, Step)) is not { } up) return null;
            if (Math.Abs(error.First) < Tolerance.Length && Math.Abs(error.Second) < Tolerance.Length) return point;
            var (fx, fy) = ((right.First - error.First) / Step, (up.First - error.First) / Step);
            var (gx, gy) = ((right.Second - error.Second) / Step, (up.Second - error.Second) / Step);
            var determinant = fx * gy - fy * gx;
            if (Math.Abs(determinant) < LeastDeterminant) return null;
            point += new Vector((fy * error.Second - gy * error.First) / determinant, (gx * error.First - fx * error.Second) / determinant);
        }
        return null;
    }
}
