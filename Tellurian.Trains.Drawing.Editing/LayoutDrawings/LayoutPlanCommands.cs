using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The commands that place the modules of a layout drawing in its locality (HP-3 to HP-5, HP-19, HP-20). Modules are joined end
/// to end, never placed one by one: a group of joined modules stands where its anchor does. Whatever is changed, the modules
/// that aren't concerned stay where they are. A command that can't be done changes nothing.
/// </summary>
public static class LayoutPlanCommands
{
    /// <summary>Places a module joined to nothing, the start of a new group, whose anchor it is.</summary>
    public static IEditCommand<LayoutDrawing> Place(int moduleId, Pose pose) => Command("Place module", plan =>
    {
        if (plan.Layout.FindModule(moduleId) is not { Module.HasDrawing: true } || plan.Layout.FindEntry(moduleId) is not null) return false;
        var line = plan.Layout.Add(new Line { Entries = [new() { ModuleId = moduleId }] });
        plan.Anchors.Add(new() { LineId = line.Id, ModuleId = moduleId, Pose = pose });
        return true;
    });

    /// <summary>The step between the places tried for a new group, mm.</summary>
    private const double SpotStep = 500;

    /// <summary>How many steps away a place is looked for at most.</summary>
    private const int SpotSteps = 40;

    /// <summary>
    /// Places a module joined to nothing, lying as it is drawn, with its middle at <paramref name="centre"/>, or where there is room for
    /// it nearest to that, so that a new group isn't put on top of another.
    /// </summary>
    public static IEditCommand<LayoutDrawing> PlaceCentred(int moduleId, Point centre) => new EditCommand<LayoutDrawing>("Place module", plan =>
        plan.Layout.FindModule(moduleId) is null ? plan : Place(moduleId, new(Spot(plan, moduleId, centre) - CentreOf(plan, moduleId, Transform.Identity).AsVector, Angle.Zero)).Apply(plan));

    /// <summary>
    /// Joins a module that isn't placed to the free end <paramref name="target"/>: by its end <paramref name="exit"/>, or else by
    /// the one that fits best, which matters for end profiles that aren't symmetric.
    /// </summary>
    public static IEditCommand<LayoutDrawing> Append(ExitReference target, int moduleId, ExitPlace? exit = null) => Command("Join module", plan =>
    {
        if (plan.Layout.FindModule(moduleId) is not { Module.HasDrawing: true } || plan.Layout.FindEntry(moduleId) is not null) return false;
        var ends = exit is not null ? [ExitReference.To(moduleId, exit)] : LayoutFit.EndsByFit(plan.Layout, target, moduleId);
        return ends.Any(end => Change(plan, joints =>
        {
            joints.AddModule(moduleId);
            return joints.Add(target, end);
        }));
    });

    /// <summary>Puts a module that isn't placed between two joined ones, turned the way that fits best.</summary>
    public static IEditCommand<LayoutDrawing> Insert(ExitReference at, int moduleId) => Command("Insert module", plan =>
    {
        if (plan.Layout.FindModule(moduleId) is not { Module.HasDrawing: true } || plan.Layout.FindEntry(moduleId) is not null) return false;
        if (LayoutJoints.Of(plan.Layout).At(at) is not { } joint) return false;
        return LayoutFit.EndsByFit(plan.Layout, joint.First, moduleId).Any(end => Change(plan, joints =>
        {
            joints.Remove(joints.At(at)!);
            joints.AddModule(moduleId);
            var through = OtherEnd(joints, end);
            return joints.Add(joint.First, end) && through is not null && joints.Add(through, joint.Second, joint.IsClosing);
        }));
    });

    /// <summary>
    /// Joins two free ends of placed modules. When they are in different groups, the group of <paramref name="moving"/> moves so that they
    /// meet; in the same group they close a loop or rejoin a line, and nothing moves (HP-20). A locked group doesn't move: the
    /// other one does instead, and two locked ones aren't joined.
    /// </summary>
    public static IEditCommand<LayoutDrawing> Join(ExitReference moving, ExitReference stationary) => Command("Join", plan =>
    {
        var (movingAnchor, stationaryAnchor) = (AnchorOf(plan, moving.ModuleId), AnchorOf(plan, stationary.ModuleId));
        var isLocked = movingAnchor is { IsLocked: true } && movingAnchor != stationaryAnchor;
        if (isLocked && stationaryAnchor is { IsLocked: true }) return false;
        return Change(plan, joints => joints.Add(stationary, moving), fixedModule: isLocked ? moving.ModuleId : stationary.ModuleId);
    });

    /// <summary>Parts two joined ends; both stay where they are.</summary>
    public static IEditCommand<LayoutDrawing> Split(ExitReference at) => Command("Split", plan => Change(plan, joints =>
    {
        if (joints.At(at) is not { } joint) return false;
        joints.Remove(joint);
        return true;
    }));

    /// <summary>
    /// Takes a module out of the layout, but not out of the collection. The two it was between are joined, when there are
    /// two; what was joined to its other ends stays where it is.
    /// </summary>
    public static IEditCommand<LayoutDrawing> TakeOut(int moduleId) => Command("Take out module", plan =>
    {
        var neighbours = LayoutJoints.Of(plan.Layout).Of(moduleId);
        var isBetween = neighbours.Count == 2 && neighbours.All(j => !(j.First.ModuleId == moduleId && j.Second.ModuleId == moduleId));
        return isBetween && Change(plan, joints => Out(joints, closeUp: true)) || Change(plan, joints => Out(joints, closeUp: false));

        bool Out(LayoutJoints joints, bool closeUp)
        {
            if (!joints.Members.Contains(moduleId)) return false;
            joints.RemoveModule(moduleId);
            if (!closeUp) return true;
            ExitReference Neighbour(LayoutJoint joint) => joint.First.ModuleId == moduleId ? joint.Second : joint.First;
            return joints.Add(Neighbour(neighbours[0]), Neighbour(neighbours[1]), neighbours.Any(n => n.IsClosing));
        }
    });

    /// <summary>
    /// Turns a module around, so that its first left end is joined where its first right end was and the other way round (HP-4).
    /// One joined to nothing is turned half a turn where it stands.
    /// </summary>
    public static IEditCommand<LayoutDrawing> Flip(int moduleId) => Command("Flip module", plan =>
    {
        var before = LayoutJoints.Of(plan.Layout);
        if (!before.Members.Contains(moduleId)) return false;
        var neighbours = before.Of(moduleId);
        if (neighbours.Count == 0) return PlacementsOf(plan, before).TryGetValue(moduleId, out var alone) && TurnGroup(plan, moduleId, Angle.Half, CentreOf(plan, moduleId, alone));
        var (left, right) = (ExitReference.To(moduleId, ExitPlace.Left), ExitReference.To(moduleId, ExitPlace.Right));
        var exits = before.Exits(moduleId);
        if (!exits.Contains(left) || !exits.Contains(right)) return false;
        ExitReference Turned(ExitReference exit) => exit == left ? right : exit == right ? left : exit;
        // The anchor itself turns against a neighbour that stands still; any other module against the rest of the group.
        var isAnchor = plan.Anchors.Any(a => a.ModuleId == moduleId);
        var neighbour = neighbours[0].First.ModuleId == moduleId ? neighbours[0].Second : neighbours[0].First;
        return Change(plan, joints =>
        {
            foreach (var joint in neighbours) joints.Remove(joint);
            return neighbours.All(j => joints.Add(Turned(j.First), Turned(j.Second), j.IsClosing));
        }, fixedModule: isAnchor && neighbour.ModuleId != moduleId ? neighbour.ModuleId : null);
    });

    /// <summary>Lets a module change places with the next one in its line, or the one before it (HP-3).</summary>
    public static IEditCommand<LayoutDrawing> MoveInLine(int moduleId, bool isForward) => Command("Move in line", plan =>
    {
        if (plan.Layout.LineOf(moduleId) is not { } line) return false;
        var index = line.Entries.FindIndex(e => e.ModuleId == moduleId);
        var first = isForward ? index : index - 1;
        if (first < 0 || first + 1 >= line.Entries.Count) return false;
        var (a, b) = (line.Entries[first], line.Entries[first + 1]);
        var (aIn, aOut, bIn, bOut) = (ExitReference.To(a.ModuleId, a.Entry), ExitReference.To(a.ModuleId, a.Exit), ExitReference.To(b.ModuleId, b.Entry), ExitReference.To(b.ModuleId, b.Exit));
        return Change(plan, joints =>
        {
            var (previous, next) = (joints.At(aIn), joints.At(bOut));
            var (before, after) = (previous?.Other(aIn), next?.Other(bOut));
            foreach (var joint in new[] { previous, joints.At(aOut), next }.OfType<LayoutJoint>().Distinct().ToList()) joints.Remove(joint);
            return (before is null || joints.Add(before, bIn, previous!.IsClosing))
                && joints.Add(bOut, aIn)
                && (after is null || joints.Add(aOut, after, next!.IsClosing));
        });
    });

    /// <summary>Moves the group of a module by <paramref name="offset"/>, unless it is locked.</summary>
    public static IEditCommand<LayoutDrawing> MoveGroup(int moduleId, Vector offset) =>
        Command("Move", plan => MoveGroup(plan, moduleId, new Transform(Angle.Zero, offset)));

    /// <summary>Turns the group of a module by <paramref name="angle"/> around <paramref name="centre"/>, unless it is locked.</summary>
    public static IEditCommand<LayoutDrawing> TurnGroup(int moduleId, Angle angle, Point centre) =>
        Command("Turn", plan => TurnGroup(plan, moduleId, angle, centre));

    /// <summary>Moves the group of a module so that the point <paramref name="reference"/> of the module is at <paramref name="position"/>.</summary>
    public static IEditCommand<LayoutDrawing> PlaceAt(int moduleId, AnchorReferencePoint reference, Point position) => Command("Move", plan =>
        PlacementsOf(plan, LayoutJoints.Of(plan.Layout)).TryGetValue(moduleId, out var placement)
        && ReferencePoints.PositionOf(plan.Layout, moduleId, reference) is { } point
        && MoveGroup(plan, moduleId, new Transform(Angle.Zero, position - placement.Apply(point))));

    /// <summary>Turns the group of a module so that the module is turned <paramref name="heading"/> in the locality, around the point <paramref name="reference"/> of it.</summary>
    public static IEditCommand<LayoutDrawing> TurnTo(int moduleId, AnchorReferencePoint reference, Angle heading) => Command("Turn", plan =>
        PlacementsOf(plan, LayoutJoints.Of(plan.Layout)).TryGetValue(moduleId, out var placement)
        && ReferencePoints.PositionOf(plan.Layout, moduleId, reference) is { } point
        && TurnGroup(plan, moduleId, heading - placement.Rotation, placement.Apply(point)));

    /// <summary>Makes a module the anchor of its group: the one the group is placed by, also when others are taken out. Nothing moves.</summary>
    public static IEditCommand<LayoutDrawing> SetAnchor(int moduleId) => Command("Set anchor", plan =>
    {
        if (AnchorOf(plan, moduleId) is not { } anchor || anchor.ModuleId == moduleId || !PlacementsOf(plan, LayoutJoints.Of(plan.Layout)).TryGetValue(moduleId, out var placement)) return false;
        anchor.ModuleId = moduleId;
        anchor.Pose = PoseOf(placement);
        anchor.Dimensions = null;
        return true;
    });

    /// <summary>Changes the anchor of a module's group: locks it, or how it is measured from the walls.</summary>
    public static IEditCommand<LayoutDrawing> ChangeAnchor(int moduleId, Action<Anchor> change) => Command("Change anchor", plan =>
    {
        if (AnchorOf(plan, moduleId) is not { } anchor) return false;
        change(anchor);
        return true;
    });

    /// <summary>Changes what is decided for a placed module: its leg adjustment and note (HP-13).</summary>
    public static IEditCommand<LayoutDrawing> ChangeEntry(int moduleId, Action<LineEntry> change) => Command("Change placement", plan =>
    {
        if (plan.Layout.FindEntry(moduleId) is not { } entry) return false;
        change(entry);
        return true;
    });

    /// <summary>Changes what is decided for the joint at <paramref name="at"/> (HP-11): the join method and the clamps.</summary>
    public static IEditCommand<LayoutDrawing> ChangeJoint(ExitReference at, Action<Joint> change) => Command("Change joint", plan =>
    {
        if (LayoutJoints.Of(plan.Layout).At(at) is not { } joint) return false;
        var decision = plan.Layout.FindJoint(joint.First, joint.Second);
        if (decision is null) plan.Layout.Joints.Add(decision = new() { First = joint.First, Second = joint.Second });
        change(decision);
        return true;
    });

    /// <summary>The anchor of the group that the module <paramref name="moduleId"/> is in.</summary>
    public static Anchor? AnchorOf(LayoutDrawing plan, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Layout.MainLines.FirstOrDefault(l => plan.Layout.GroupOf(l).Any(g => g.Entries.Any(e => e.ModuleId == moduleId))) is { } line ? plan.FindAnchor(line.Id) : null;
    }

    /// <summary>Where every placed module stands: from its group's anchor along the joints.</summary>
    public static IReadOnlyDictionary<int, Transform> PlacementsOf(LayoutDrawing plan, LayoutJoints joints)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(joints);
        var placements = new Dictionary<int, Transform>();
        foreach (var anchor in plan.Anchors.Where(a => joints.Members.Contains(a.ModuleId) && !placements.ContainsKey(a.ModuleId)))
            foreach (var (module, placement) in joints.Placements(anchor.ModuleId, Transform.FromPose(anchor.Pose))) placements.TryAdd(module, placement);
        return placements;
    }

    private static EditCommand<LayoutDrawing> Command(string description, Func<LayoutDrawing, bool> change) =>
        new(description, plan => plan.EditedPlan() is var edited && change(edited) ? edited : plan);

    /// <summary>
    /// Changes the joints of <paramref name="plan"/>, and keeps what isn't concerned standing: the group of <paramref name="fixedModule"/>
    /// is placed by that module, and any other by its anchor, or by its first module that was placed when it has none.
    /// </summary>
    private static bool Change(LayoutDrawing plan, Func<LayoutJoints, bool> change, int? fixedModule = null)
    {
        var joints = LayoutJoints.Of(plan.Layout);
        var before = PlacementsOf(plan, joints);
        var anchors = plan.Anchors.ToList();
        var fixedAnchor = fixedModule is int id ? AnchorOf(plan, id) : null;
        if (!change(joints) || !joints.TryWriteTo(plan.Layout)) return false;
        plan.Layout.Joints = [.. plan.Layout.Joints.Where(d => joints.All.Any(j => d.Connects(j.First, j.Second)))];
        plan.Anchors = [];
        foreach (var line in plan.Layout.MainLines)
        {
            var group = plan.Layout.GroupOf(line).SelectMany(l => l.Entries).Select(e => e.ModuleId).ToList();
            var former = fixedAnchor is not null && group.Contains(fixedModule!.Value) && group.Contains(fixedAnchor.ModuleId) ? fixedAnchor
                : anchors.Where(a => group.Contains(a.ModuleId)).OrderByDescending(a => a.IsLocked).FirstOrDefault();
            var still = new[] { fixedModule, former?.ModuleId }.Concat(group.Cast<int?>()).FirstOrDefault(m => m is int module && group.Contains(module) && before.ContainsKey(module));
            if (still is not int standing) continue;
            var placement = before[standing];
            var anchor = former?.Copy() ?? new Anchor { ModuleId = standing };
            anchor.LineId = line.Id;
            anchor.Pose = PoseOf(joints.Placements(standing, placement).GetValueOrDefault(anchor.ModuleId, placement));
            plan.Anchors.Add(anchor);
        }
        return true;
    }

    private static bool MoveGroup(LayoutDrawing plan, int moduleId, Transform movement)
    {
        if (AnchorOf(plan, moduleId) is not { IsLocked: false } anchor || movement.IsCloseTo(Transform.Identity)) return false;
        anchor.Pose = movement.Apply(anchor.Pose);
        return true;
    }

    private static bool TurnGroup(LayoutDrawing plan, int moduleId, Angle angle, Point centre) =>
        MoveGroup(plan, moduleId, new Transform(Angle.Zero, -centre.AsVector).Then(new Transform(angle, centre.AsVector)));

    private static Pose PoseOf(Transform placement)
    {
        var pose = placement.Apply(Pose.Origin);
        return pose with { Heading = pose.Heading.Normalized };
    }

    /// <summary>The place nearest to <paramref name="wanted"/> with room for the module; <paramref name="wanted"/> itself when there is none.</summary>
    private static Point Spot(LayoutDrawing plan, int moduleId, Point wanted)
    {
        if (LayoutShapes.OutlineOf(plan.Layout.FindModule(moduleId)!.Module, plan.Layout.FindEndProfile)?.Bounds is not { } size) return wanted;
        var taken = LayoutScene.Of(plan).Modules.Where(m => m.Outline is not null).Select(m => m.Outline!.Bounds.Inflated(SpotStep / 2)).ToList();
        var walls = plan.Locality.Outline.ToPath().Bounds;
        bool IsFree(Point at)
        {
            var box = new BoundingBox(at, at).Including(at + (size.Min - size.Center)).Including(at + (size.Max - size.Center));
            return walls.Contains(box.Min) && walls.Contains(box.Max) && !taken.Any(t => t.Intersects(box));
        }
        var steps = Enumerable.Range(-SpotSteps, 2 * SpotSteps + 1).ToList();
        return steps.SelectMany(x => steps.Select(y => new Vector(x * SpotStep, y * SpotStep))).OrderBy(v => v.LengthSquared)
            .Select(v => wanted + v).Cast<Point?>().FirstOrDefault(p => IsFree(p!.Value)) ?? wanted;
    }

    private static Point CentreOf(LayoutDrawing plan, int moduleId, Transform placement) =>
        placement.Apply(LayoutShapes.OutlineOf(plan.Layout.FindModule(moduleId)!.Module, plan.Layout.FindEndProfile)?.Bounds.Center ?? Point.Origin);

    /// <summary>The end of a module that a line goes on from when it comes in by <paramref name="end"/>: its first end on the other side, or else any other.</summary>
    private static ExitReference? OtherEnd(LayoutJoints joints, ExitReference end) =>
        joints.Exits(end.ModuleId).Where(e => e != end).OrderByDescending(e => e.Number == 1 && e.Side is ExitSide.Left or ExitSide.Right).FirstOrDefault();
}
