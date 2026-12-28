using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The commands that place the modules of a layout drawing in its locality (HP-3 to HP-5, HP-19, HP-20). Modules are joined end
/// to end, never placed one by one: a group of joined modules stands where its anchor does. Whatever is changed, the modules
/// that aren't concerned stay where they are. A command that can't be done changes nothing.
/// </summary>
public static partial class LayoutPlanCommands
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
    private static IEditCommand<LayoutDrawing> FlipOne(int moduleId) => Command("Flip module", plan =>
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

    /// <summary>
    /// Puts a module, placed or not, in the line <paramref name="lineId"/> before the one that is number <paramref name="index"/> there, from 0, or
    /// last in it (HP-3). How the ends fit doesn't matter: that is only marked. A placed module is taken from where it was, where the line
    /// closes up, keeps the way it is turned and takes the branches from it along; one that isn't placed is turned the way that fits best.
    /// </summary>
    private static IEditCommand<LayoutDrawing> ArrangeOne(int moduleId, int lineId, int index) => Command("Arrange", plan =>
        plan.Layout.Lines.FirstOrDefault(l => l.Id == lineId) is { } line && Arrange(plan, moduleId, line, index));

    /// <summary>Starts a branch with a module, placed or not, at the free end <paramref name="start"/> (HP-19).</summary>
    private static IEditCommand<LayoutDrawing> StartBranchOne(int moduleId, ExitReference start) => Command("Start branch", plan =>
        LayoutJoints.Of(plan.Layout).At(start) is null && Put(plan, moduleId, start, isAfter: true, Without(plan, moduleId)));

    /// <summary>Starts a new line with a module, placed or not, with its middle at <paramref name="centre"/> or where there is room nearest to that.</summary>
    private static IEditCommand<LayoutDrawing> StartLineOne(int moduleId, Point centre) => new EditCommand<LayoutDrawing>("Start line", plan =>
        plan.Layout.FindEntry(moduleId) is null ? PlaceCentred(moduleId, centre).Apply(plan) : Command("Start line", edited =>
        {
            var entry = edited.Layout.FindEntry(moduleId)!;
            if (!Change(edited, joints => TakeFromLine(joints, entry)) || AnchorOf(edited, moduleId) is not { } anchor) return false;
            anchor.IsLocked = false;
            var at = PlacementsOf(edited, LayoutJoints.Of(edited.Layout))[moduleId];
            return MoveGroup(edited, moduleId, new Transform(Angle.Zero, Spot(edited, moduleId, centre) - CentreOf(edited, moduleId, at)));
        }).Apply(plan));

    /// <summary>
    /// Joins a placed module to the free end <paramref name="to"/> instead of where it is joined now (HP-19), or parts it from that when null.
    /// What is joined to it on the other side follows along. It keeps the end it is joined by when that is possible; the anchor of a group,
    /// which is joined to nothing, is joined by the end that fits best, and brings its group.
    /// </summary>
    public static IEditCommand<LayoutDrawing> Attach(int moduleId, ExitReference? to) => new EditCommand<LayoutDrawing>("Join to", plan =>
    {
        var now = LayoutAttachments.Of(plan).Find(moduleId);
        if (to is null) return now is null ? plan : Split(now.By).Apply(plan);
        var free = LayoutJoints.Of(plan.Layout).FreeExits(moduleId);
        var ends = LayoutFit.EndsByFit(plan.Layout, to, moduleId).Where(e => e == now?.By || free.Contains(e)).OrderByDescending(e => e == now?.By).ThenByDescending(e => e.Number == 1);
        foreach (var end in ends)
        {
            var joined = now is null ? Join(end, to).Apply(plan) : Command("Join to", edited => Change(edited, joints =>
            {
                joints.Remove(joints.At(now.By)!);
                // Not to what follows the module itself.
                return !joints.Groups().First(g => g.Contains(moduleId)).Contains(to.ModuleId) && joints.Add(to, end);
            })).Apply(plan);
            if (!ReferenceEquals(joined, plan)) return joined;
        }
        return plan;
    });

    private static bool Arrange(LayoutDrawing plan, int moduleId, Line line, int index)
    {
        var entries = line.Entries;
        var own = entries.FindIndex(e => e.ModuleId == moduleId);
        if (index < 0 || index > entries.Count || own >= 0 && (index == own || index == own + 1)) return false;
        var (at, isAfter) = EndBefore(plan, line, index);
        return Put(plan, moduleId, at, isAfter, OrderWith(plan, [moduleId], line, own >= 0 && own < index ? index - 1 : index));
    }

    /// <summary>The end that what is put before number <paramref name="index"/> in a line is joined to, and whether it comes after that end in the line, rather than before it.</summary>
    private static (ExitReference At, bool IsAfter) EndBefore(LayoutDrawing plan, Line line, int index)
    {
        var entries = line.Entries;
        var at = index > 0 ? ExitReference.To(entries[index - 1].ModuleId, entries[index - 1].Exit) : line.StartAt ?? ExitReference.To(entries[0].ModuleId, entries[0].Entry);
        var joints = LayoutJoints.Of(plan.Layout);
        // A module without that end is joined by another one that is free, e.g. the only one it has, or one of several on the same side.
        if (!joints.Exits(at.ModuleId).Contains(at) && joints.FreeExits(at.ModuleId).OrderByDescending(e => e.Number == 1).FirstOrDefault() is { } free) at = free;
        return (at, index > 0 || line.StartAt is not null);
    }

    /// <summary>The order of the lines with <paramref name="moduleIds"/> taken from where they are and put at <paramref name="place"/> in <paramref name="line"/>, counted without them.</summary>
    private static List<LineOrder> OrderWith(LayoutDrawing plan, IReadOnlyList<int> moduleIds, Line line, int place)
    {
        var wanted = Without(plan, moduleIds).ToList();
        var number = plan.Layout.Lines.ToList().IndexOf(line);
        wanted[number] = wanted[number] with { ModuleIds = [.. wanted[number].ModuleIds.Take(place), .. moduleIds, .. wanted[number].ModuleIds.Skip(place)] };
        return wanted;
    }

    /// <summary>The order of the lines without some modules.</summary>
    private static IReadOnlyList<LineOrder> Without(LayoutDrawing plan, params IReadOnlyList<int> moduleIds) =>
        [.. LineOrder.Of(plan.Layout).Select(l => l with { ModuleIds = [.. l.ModuleIds.Where(m => !moduleIds.Contains(m))] })];

    /// <summary>Joins a module to the end <paramref name="at"/>, between it and what is joined there, if anything.</summary>
    /// <param name="plan">The layout drawing, which is changed.</param>
    /// <param name="moduleId">The module, placed or not.</param>
    /// <param name="at">The end.</param>
    /// <param name="isAfter">Whether the module comes after that end in its line, rather than before it.</param>
    /// <param name="wanted">The order of the lines afterwards.</param>
    private static bool Put(LayoutDrawing plan, int moduleId, ExitReference at, bool isAfter, IReadOnlyList<LineOrder> wanted)
    {
        if (at.ModuleId == moduleId || plan.Layout.FindModule(moduleId) is not { Module.HasDrawing: true }) return false;
        var entry = plan.Layout.FindEntry(moduleId);
        var ends = LayoutFit.EndsByFit(plan.Layout, at, moduleId).OrderByDescending(e => e.Number == 1).ToList();
        if (entry is not null)
        {
            var same = ExitReference.To(moduleId, isAfter ? entry.Entry : entry.Exit);
            ends = [.. ends.OrderByDescending(e => e == same)];
        }
        // The group it is put in is kept standing by its anchor, unless that is what is moved.
        var standing = AnchorOf(plan, at.ModuleId) is { } anchor && anchor.ModuleId != moduleId ? anchor.ModuleId : at.ModuleId;
        return ends.Any(end => Change(plan, joints =>
        {
            if (entry is null) joints.AddModule(moduleId);
            else if (!TakeFromLine(joints, entry)) return false;
            // Not in a branch from the module itself.
            if (joints.Groups().First(g => g.Contains(moduleId)).Contains(at.ModuleId)) return false;
            if (joints.At(at) is not { } joint) return joints.Add(at, end);
            var next = joint.Other(at);
            joints.Remove(joint);
            var through = joints.FreeExits(moduleId).Where(e => e != end).OrderByDescending(e => e.Number == 1).FirstOrDefault();
            return through is not null && joints.Add(at, end) && joints.Add(through, next, joint.IsClosing);
        }, standing, wanted));
    }

    /// <summary>Parts a module from the ones before and after it in its line, which are joined to each other instead; branches from it stay joined to it.</summary>
    /// <returns>False when there are none.</returns>
    private static bool TakeFromLine(LayoutJoints joints, LineEntry entry) =>
        TakeFromLine(joints, ExitReference.To(entry.ModuleId, entry.Entry), ExitReference.To(entry.ModuleId, entry.Exit));

    /// <summary>Parts what is between the ends <paramref name="entrance"/> and <paramref name="exit"/> from the modules before and after it, which are joined to each other instead.</summary>
    /// <returns>False when there are none.</returns>
    private static bool TakeFromLine(LayoutJoints joints, ExitReference entrance, ExitReference exit)
    {
        var (before, after) = (joints.At(entrance), joints.At(exit));
        if (before is null && after is null) return false;
        if (before is not null) joints.Remove(before);
        if (after is not null) joints.Remove(after);
        if (before?.Other(entrance) is { } previous && after?.Other(exit) is { } next && previous.ModuleId != next.ModuleId) joints.Add(previous, next, before.IsClosing || after.IsClosing);
        return true;
    }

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

    /// <summary>Puts the floating label of a module at <paramref name="position"/>, its centre in the module's coordinates (HP-9).</summary>
    public static IEditCommand<LayoutDrawing> PlaceLabel(int moduleId, Point position) =>
        Command("Move label", plan => ChangeModule(plan, moduleId, placed => placed.WithLabel(placed.LabelPlacement, position)));

    /// <summary>Chooses how a module's name is written (HP-9); a label put by hand is then placed anew.</summary>
    public static IEditCommand<LayoutDrawing> SetLabelPlacement(int moduleId, ModuleLabelPlacement placement) =>
        Command("Change label", plan => ChangeModule(plan, moduleId, placed => placed.WithLabel(placement, null)));

    /// <summary>Gives the person who brings a module to the meeting (HP-26), placed or not; nobody when <paramref name="name"/> is blank.</summary>
    public static IEditCommand<LayoutDrawing> SetResponsiblePerson(int moduleId, string? name) =>
        Command("Change responsible person", plan => ChangeModule(plan, moduleId, placed => placed.WithResponsiblePerson(name)));

    /// <summary>Puts a changed copy of a placed module in the edited plan, which shares its placed modules with the one before.</summary>
    private static bool ChangeModule(LayoutDrawing plan, int moduleId, Func<PlacedModule, PlacedModule> change)
    {
        if (plan.Layout.FindModule(moduleId) is not { } placed) return false;
        var changed = change(placed);
        plan.Layout.Modules = [.. plan.Layout.Modules.Select(m => m.Id == moduleId ? changed : m)];
        return true;
    }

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
        new(description, plan => plan.EditedPlan() is var edited && change(edited) ? Freed(edited) : plan);

    private static LayoutDrawing Freed(LayoutDrawing plan)
    {
        FreeUnplaced(plan);
        ModuleGrouping.Restore(plan.Layout, takesInBetween: true);
        return plan;
    }

    /// <summary>
    /// Takes every module that is in a line but can't be placed, since nothing places its group or an end it is joined by is gone from
    /// its drawing, out of the lines, so that it is among the modules not in the layout. A module is either placed in the layout or not
    /// in it, never in between. The other modules stay where they are. True when one was taken out.
    /// </summary>
    public static bool FreeUnplaced(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var joints = LayoutJoints.Of(plan.Layout);
        var placed = PlacementsOf(plan, joints);
        var lost = joints.Members.Where(m => !placed.ContainsKey(m)).ToList();
        return lost.Count > 0 && Change(plan, edited =>
        {
            foreach (var id in lost) edited.RemoveModule(id);
            return true;
        });
    }

    /// <summary>
    /// <paramref name="after"/>, or a copy of it with the modules that can't be placed taken out of the lines (<see cref="FreeUnplaced"/>) and the module groups as they can be (<see cref="ModuleGrouping.Restore"/>):
    /// for an editor, after any change.
    /// </summary>
    public static LayoutDrawing WithoutUnplaced(LayoutDrawing before, LayoutDrawing after)
    {
        ArgumentNullException.ThrowIfNull(after);
        var edited = after.EditedPlan();
        var isFreed = FreeUnplaced(edited);
        return ModuleGrouping.Restore(edited.Layout) || isFreed ? edited : after;
    }

    /// <summary>
    /// Changes the joints of <paramref name="plan"/>, and keeps what isn't concerned standing: the group of <paramref name="fixedModule"/>
    /// is placed by that module, and any other by its anchor, or by its first module that was placed when it has none.
    /// </summary>
    private static bool Change(LayoutDrawing plan, Func<LayoutJoints, bool> change, int? fixedModule = null, IReadOnlyList<LineOrder>? wanted = null)
    {
        var joints = LayoutJoints.Of(plan.Layout);
        var before = PlacementsOf(plan, joints);
        var anchors = plan.Anchors.ToList();
        var fixedAnchor = fixedModule is int id ? AnchorOf(plan, id) : null;
        if (!change(joints) || !joints.TryWriteTo(plan.Layout, wanted)) return false;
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
    private static Point Spot(LayoutDrawing plan, int moduleId, Point wanted) =>
        LayoutShapes.OutlineOf(plan.Layout.FindModule(moduleId)!.Module, plan.Layout.FindEndProfile)?.Bounds is { } size ? Spot(plan, size, [], wanted) : wanted;

    /// <summary>The place nearest to <paramref name="wanted"/> with room for something as large as <paramref name="size"/>, where the modules <paramref name="moving"/> aren't in the way.</summary>
    private static Point Spot(LayoutDrawing plan, BoundingBox size, IReadOnlyList<int> moving, Point wanted)
    {
        var taken = LayoutScene.Of(plan).Modules.Where(m => m.Outline is not null && !moving.Contains(m.Id)).Select(m => m.Outline!.Bounds.Inflated(SpotStep / 2)).ToList();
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
