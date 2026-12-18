using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// Checks how the modules of a layout drawing stand: that the joints fit, that joined modules have legs enough to stand, that
/// no module stands on another or on something in the locality, and that there is room to pass between them.
/// </summary>
public static class LayoutCheck
{
    /// <summary>The least area that counts as standing on something, mm²: joined modules touch along their end plates, and drawings are rounded.</summary>
    public const double LeastOverlap = 1000;

    /// <summary>How near the middle of an aisle a module can be and still be what fills it, mm.</summary>
    private const double Beside = 5;

    /// <summary>Everything found in <paramref name="plan"/>, errors first.</summary>
    public static IReadOnlyList<LayoutFinding> Findings(LayoutDrawing plan, LayoutScene scene)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        var bodies = scene.Modules.Where(m => m.Outline is not null).Select(Body.Of).ToList();
        return [.. Joints(plan, scene).Concat(InLocality(plan.Locality, bodies)).Concat(InZones(plan, bodies)).Concat(BetweenModules(plan, scene, bodies)).Concat(plan.WalkingPathFindings()).OrderByDescending(f => f.IsError)];
    }

    /// <summary>The least width of an aisle in <paramref name="plan"/>, mm: its own, or the locality's, or the standard's; null when it isn't checked.</summary>
    public static double? LeastAisle(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Settings.IsClearanceChecked ? plan.Clearance : null;
    }

    /// <summary>The modules that <paramref name="findings"/> say can't stand where they do, as opposed to how they are joined.</summary>
    public static IReadOnlySet<int> Misplaced(IEnumerable<LayoutFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);
        return findings.Where(f => f.IsError && f.Exit is null).SelectMany(f => new[] { f.ModuleId, f.OtherModuleId }).OfType<int>().ToHashSet();
    }

    /// <summary>A module and the spaces for its operators where they stand.</summary>
    private sealed record Body(int Id, Polyline Outline, IReadOnlyList<Polyline> Spaces)
    {
        public static Body Of(SceneModule module) =>
            new(module.Id, module.Outline!, [.. module.Placed.Module.Drawing.OperatorSpaces.Select(s => s.Area.Tessellate(Tolerance.AreaChord).Placed(module.Placement))]);

        public BoundingBox Bounds { get; } = Spaces.Aggregate(Outline.Bounds, (box, s) => box.Union(s.Bounds));
    }

    private static IEnumerable<LayoutFinding> Joints(LayoutDrawing plan, LayoutScene scene)
    {
        foreach (var joint in scene.Joints)
        {
            var check = joint.Check;
            LayoutFinding Found(LayoutFindingCode code, double? value = null, double? angle = null) =>
                new(code, check.First.ModuleId, joint.Pose.Position, check.Second.ModuleId, check.First, Value: value, Angle: angle, OtherExit: check.Second);
            if (check.Marker == JointMarker.Incompatible) yield return Found(LayoutFindingCode.JointDoesNotFit);
            if (check.Marker == JointMarker.TracksNotAligned) yield return Found(LayoutFindingCode.JointTracksDoNotAlign);
            if (check.Marker == JointMarker.FitsWithMismatch) yield return Found(LayoutFindingCode.JointHasMismatch);
            if (check.Marker == JointMarker.FitsWithClamps) yield return Found(LayoutFindingCode.JointNeedsClamps);
            if (scene.Find(check.First.ModuleId) is { } first && scene.Find(check.Second.ModuleId) is { } second
                && ModuleLegs.TooFewTogether(first.Placed.Module, second.Placed.Module))
                yield return Found(LayoutFindingCode.TooFewLegs);
            if (check.HeightStep is double step && Math.Abs(step) > plan.Settings.Height) yield return Found(LayoutFindingCode.HeightStep, step);
            if (joint.Closure is { IsWithin: false } closure) yield return Found(LayoutFindingCode.ClosureGap, closure.Gap.Distance, Math.Abs(closure.Gap.Dθ.Signed.Degrees));
        }
        foreach (var exit in scene.Connections.MissingExits)
            yield return new(LayoutFindingCode.ExitNotDrawn, exit.ModuleId, scene.Find(exit.ModuleId)?.Placement.Apply(Point.Origin) ?? plan.Locality.Outline.Start, Exit: exit);
    }

    private static IEnumerable<LayoutFinding> InLocality(LocalityDrawing locality, IReadOnlyList<Body> bodies)
    {
        var walls = locality.Outline.Tessellate(Tolerance.AreaChord);
        var obstacles = locality.Obstacles.Select(o => o.Area.Tessellate(Tolerance.AreaChord)).ToList();
        var doors = locality.Doors.Select(d => d.KeepFreeZone().Tessellate(Tolerance.AreaChord)).ToList();
        var zones = locality.NoGoZones.Select(z => z.Area.Tessellate(Tolerance.AreaChord)).ToList();
        foreach (var body in bodies)
        {
            if (IsOutside(body.Outline, walls)) yield return new(LayoutFindingCode.OutsideWalls, body.Id, body.Outline.Bounds.Center);
            foreach (var (code, areas) in new[] { (LayoutFindingCode.OnObstacle, obstacles), (LayoutFindingCode.InDoorZone, doors), (LayoutFindingCode.InNoGoZone, zones) })
                for (var i = 0; i < areas.Count; i++)
                    if (Overlap(body.Outline, areas[i])) yield return new(code, body.Id, areas[i].Bounds.Center, Item: i);
            if (body.Spaces.FirstOrDefault(s => IsOutside(s, walls)) is { } outside) yield return new(LayoutFindingCode.OperatorSpaceOutsideWalls, body.Id, outside.Bounds.Center);
            for (var i = 0; i < obstacles.Count; i++)
                if (body.Spaces.Any(s => Overlap(s, obstacles[i]))) yield return new(LayoutFindingCode.OperatorSpaceOnObstacle, body.Id, obstacles[i].Bounds.Center, Item: i);
        }
    }

    /// <summary>The modules that stand in the layout drawing's zones for the meeting: in a reserved area, or where visitors are permitted.</summary>
    private static IEnumerable<LayoutFinding> InZones(LayoutDrawing plan, IReadOnlyList<Body> bodies)
    {
        var zones = plan.Zones().Select(z => (z.Reference, Outline: z.Area.Tessellate(Tolerance.AreaChord))).ToList();
        foreach (var body in bodies)
            foreach (var (zone, outline) in zones)
                if (Overlap(body.Outline, outline))
                    yield return new(zone.Kind == ZoneKind.Reserved ? LayoutFindingCode.InReservedArea : LayoutFindingCode.InPublicArea, body.Id, outline.Bounds.Center, Item: zone.Id);
    }

    private static IEnumerable<LayoutFinding> BetweenModules(LayoutDrawing plan, LayoutScene scene, IReadOnlyList<Body> bodies)
    {
        var least = LeastAisle(plan);
        var margin = least ?? 0;
        // Two modules with at most two aisles of layout between them have a notch there, not a way through.
        var near = bodies.ToDictionary(b => b.Id, b => Near(scene, b.Id, 2 * margin));
        for (var i = 0; i < bodies.Count; i++)
            for (var j = i + 1; j < bodies.Count; j++)
            {
                var (a, b) = (bodies[i], bodies[j]);
                if (Measure.BoxDistance(a.Bounds, b.Bounds) > margin) continue;
                var isNear = near[a.Id].Contains(b.Id);
                if (Overlap(a.Outline, b.Outline))
                    yield return new(LayoutFindingCode.ModulesOverlap, a.Id, Between(a.Outline, b.Outline).From, b.Id);
                else if (b.Spaces.FirstOrDefault(s => Overlap(a.Outline, s)) is { } onA)
                    yield return new(LayoutFindingCode.OperatorSpaceOnModule, a.Id, onA.Bounds.Center, b.Id);
                else if (a.Spaces.FirstOrDefault(s => Overlap(b.Outline, s)) is { } onB)
                    yield return new(LayoutFindingCode.OperatorSpaceOnModule, b.Id, onB.Bounds.Center, a.Id);
                else if (!isNear && a.Spaces.FirstOrDefault(s => b.Spaces.Any(t => Overlap(s, t))) is { } shared)
                    yield return new(LayoutFindingCode.OperatorSpacesOverlap, a.Id, shared.Bounds.Center, b.Id);
                else if (!isNear && least is double aisle)
                {
                    // An aisle is measured between the modules themselves, not their operator spaces (decided 2026-12-17).
                    var (from, to) = Between(a.Outline, b.Outline);
                    var width = from.DistanceTo(to);
                    var middle = Point.Lerp(from, to, 0.5);
                    if (width < aisle && !bodies.Any(c => c.Id != a.Id && c.Id != b.Id && IsAt(c.Outline, middle)))
                        yield return new(LayoutFindingCode.NarrowAisle, a.Id, from, b.Id, Value: width, To: to);
                }
            }
    }

    /// <summary>The modules that <paramref name="moduleId"/> is joined to, directly or by way of others over a length of at most <paramref name="length"/> mm.</summary>
    private static HashSet<int> Near(LayoutScene scene, int moduleId, double length)
    {
        var reached = new HashSet<int> { moduleId };
        var ways = new PriorityQueue<ExitReference, double>(scene.Connections.Of(moduleId).Select(j => (j.First.ModuleId == moduleId ? j.Second : j.First, 0.0)));
        while (ways.TryDequeue(out var entry, out var travelled))
        {
            if (!reached.Add(entry.ModuleId) || scene.Connections.PoseOf(entry) is not { } from) continue;
            foreach (var joint in scene.Connections.Of(entry.ModuleId))
            {
                var exit = joint.First.ModuleId == entry.ModuleId ? joint.First : joint.Second;
                if (exit == entry || scene.Connections.PoseOf(exit) is not { } to) continue;
                var total = travelled + from.Position.DistanceTo(to.Position);
                if (total <= length) ways.Enqueue(joint.Other(exit), total);
            }
        }
        return reached;
    }

    private static bool IsAt(Polyline outline, Point point) =>
        outline.Bounds.Inflated(Beside).Contains(point) && (outline.Contains(point) || Measure.PointToPolyline(point, outline) <= Beside);

    private static bool Overlap(Polyline a, Polyline b) =>
        a.Bounds.Intersects(b.Bounds)
        && (Measure.Intersects(a, b) || a.Contains(b.Points[0]) || b.Contains(a.Points[0]))
        && Common(a, b) > LeastOverlap;

    private static bool IsOutside(Polyline shape, Polyline walls) =>
        (!walls.Contains(shape.Points[0]) || Measure.Intersects(shape, walls)) && Math.Abs(shape.SignedArea) - Common(shape, walls) > LeastOverlap;

    private static double Common(Polyline a, Polyline b) => Math.Abs(a.SignedArea) + Math.Abs(b.SignedArea) - AreaMeasure.Union([a, b]);

    /// <summary>The closest points of two outlines.</summary>
    private static (Point From, Point To) Between(Polyline a, Polyline b)
    {
        var best = (From: a.Points[0], To: b.Points[0]);
        var least = double.PositiveInfinity;
        void Try(Point from, Point to)
        {
            var distance = from.DistanceTo(to);
            if (distance >= least) return;
            least = distance;
            best = (from, to);
        }
        foreach (var (a1, a2) in a.Edges())
        {
            if (Measure.BoxDistance(BoundingBox.FromPoints([a1, a2]), b.Bounds) >= least) continue;
            foreach (var (b1, b2) in b.Edges())
            {
                if (Measure.SegmentIntersection(a1, a2, b1, b2) is { } common) return (common, common);
                Try(a1, Measure.ClosestPointOnSegment(a1, b1, b2));
                Try(a2, Measure.ClosestPointOnSegment(a2, b1, b2));
                Try(Measure.ClosestPointOnSegment(b1, a1, a2), b1);
                Try(Measure.ClosestPointOnSegment(b2, a1, a2), b2);
            }
        }
        return best;
    }
}
