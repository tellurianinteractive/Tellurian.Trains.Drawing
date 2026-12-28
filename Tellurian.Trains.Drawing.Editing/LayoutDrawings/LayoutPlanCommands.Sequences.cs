using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The commands for several modules at a time (HP-6), each one change to undo. Modules that follow each other in a line
/// (<see cref="ModuleSequence"/>) are moved and turned around as one piece: the joints between them stay as they are, and the
/// branches from them go along. Modules in a module group are always moved and turned with all of it (HP-25).
/// </summary>
public static partial class LayoutPlanCommands
{
    /// <summary>Takes modules out of the layout, wherever they are in it, but not out of the collection (<see cref="TakeOut(int)"/>).</summary>
    public static IEditCommand<LayoutDrawing> TakeOut(IReadOnlyList<int> moduleIds) =>
        new EditCommand<LayoutDrawing>("Take out modules", plan => moduleIds.Aggregate(plan, (edited, id) => TakeOut(id).Apply(edited)));

    /// <summary>Turns a module around, with its module group when it is in one (<see cref="Flip(IReadOnlyList{int})"/>).</summary>
    public static IEditCommand<LayoutDrawing> Flip(int moduleId) => Flip([moduleId]);

    /// <summary>
    /// Turns a sequence of modules around as one piece, so that A B C becomes C B A with each module turned: what was joined before
    /// it is joined after it, and the other way round. One joined to nothing is turned half a turn where it stands. A single module in
    /// no group is turned so that its other end is joined to the one before it (HP-4).
    /// </summary>
    public static IEditCommand<LayoutDrawing> Flip(IReadOnlyList<int> moduleIds) => WithGroups("Flip modules", moduleIds, FlipOne, FlipSequence);

    private static EditCommand<LayoutDrawing> FlipSequence(IReadOnlyList<int> moduleIds) => Command("Flip modules", plan =>
    {
        if (ModuleSequence.Of(plan.Layout, moduleIds) is not { } sequence) return false;
        var (entrance, exit) = (sequence.Entrance, sequence.Exit);
        var joints = LayoutJoints.Of(plan.Layout);
        var (before, after) = (joints.At(entrance), joints.At(exit));
        // By itself, or a whole loop.
        if (before == after) return BoundsOf(plan, sequence.ModuleIds) is { } bounds && TurnGroup(plan, entrance.ModuleId, Angle.Half, bounds.Center);
        if (!joints.Exits(entrance.ModuleId).Contains(entrance) || !joints.Exits(exit.ModuleId).Contains(exit)) return false;
        LayoutJoint[] outer = [.. new[] { before, after }.OfType<LayoutJoint>()];
        foreach (var joint in outer) joints.Remove(joint);
        // When the group is placed by a module that turns, the rest stands by a neighbour instead.
        var turning = joints.Groups().First(g => g.Contains(entrance.ModuleId));
        var neighbour = (before?.Other(entrance) ?? after!.Other(exit)).ModuleId;
        var isAnchorTurning = AnchorOf(plan, entrance.ModuleId) is { } anchor && turning.Contains(anchor.ModuleId);
        ExitReference Turned(ExitReference end) => end == entrance ? exit : end == exit ? entrance : end;
        return Change(plan, edited =>
        {
            foreach (var joint in outer) edited.Remove(joint);
            return outer.All(j => edited.Add(Turned(j.First), Turned(j.Second), j.IsClosing));
        }, isAnchorTurning && !turning.Contains(neighbour) ? neighbour : null, OrderWith(plan, [.. sequence.ModuleIds.Reverse()], sequence.Line, sequence.Index));
    });

    /// <summary>Lets a module, with its module group, change places with the next one in its line, or the one before it (HP-3).</summary>
    public static IEditCommand<LayoutDrawing> MoveInLine(int moduleId, bool isForward) => MoveInLine([moduleId], isForward);

    /// <summary>Lets a sequence of modules change places with the next module in its line, or the one before it (HP-3); with all of its module group, when it is in one.</summary>
    public static IEditCommand<LayoutDrawing> MoveInLine(IReadOnlyList<int> moduleIds, bool isForward) => new EditCommand<LayoutDrawing>("Move in line", plan =>
    {
        if (ModuleSequence.Of(plan.Layout, ModuleGrouping.WithGroups(plan.Layout, moduleIds)) is not { } sequence) return plan;
        var entries = sequence.Line.Entries;
        var next = isForward ? sequence.End : sequence.Index - 1;
        if (next < 0 || next >= entries.Count) return plan;
        var passed = ModuleSequence.Of(plan.Layout, ModuleGrouping.WithGroups(plan.Layout, [entries[next].ModuleId]))!;
        return Arrange(sequence.ModuleIds, sequence.Line.Id, isForward ? passed.End : passed.Index).Apply(plan);
    });

    /// <summary>Puts a module, placed or not, in a line (<see cref="Arrange(IReadOnlyList{int}, int, int)"/>).</summary>
    public static IEditCommand<LayoutDrawing> Arrange(int moduleId, int lineId, int index) => Arrange([moduleId], lineId, index);

    /// <summary>
    /// Puts a sequence of placed modules, or a single one that may be unplaced, in the line <paramref name="lineId"/> before the one that is
    /// number <paramref name="index"/> there, from 0, or last in it, in the same order and turned the same way (HP-3). Put between two
    /// modules of a group, modules in no group become part of it, while another group is put after it.
    /// </summary>
    public static IEditCommand<LayoutDrawing> Arrange(IReadOnlyList<int> moduleIds, int lineId, int index) => new EditCommand<LayoutDrawing>("Arrange", plan =>
    {
        var place = plan.Layout.FindLine(lineId) is { } line ? ModuleGrouping.PlaceFor(plan.Layout, moduleIds, line, index) : index;
        return WithGroups("Arrange", moduleIds, id => ArrangeOne(id, lineId, place), ids => Command("Arrange", edited =>
            ModuleSequence.Of(edited.Layout, ids) is { } sequence && edited.Layout.FindLine(lineId) is { } to && Arrange(edited, sequence, to, place))).Apply(plan);
    });

    /// <summary>Starts a branch with a module, placed or not (<see cref="StartBranch(IReadOnlyList{int}, ExitReference)"/>).</summary>
    public static IEditCommand<LayoutDrawing> StartBranch(int moduleId, ExitReference start) => StartBranch([moduleId], start);

    /// <summary>Starts a branch with a sequence of placed modules, or a single one that may be unplaced, at the free end <paramref name="start"/> (HP-19).</summary>
    public static IEditCommand<LayoutDrawing> StartBranch(IReadOnlyList<int> moduleIds, ExitReference start) => WithGroups("Start branch", moduleIds, id => StartBranchOne(id, start), ids => Command("Start branch", plan =>
        ModuleSequence.Of(plan.Layout, ids) is { } sequence && LayoutJoints.Of(plan.Layout).At(start) is null && Put(plan, sequence, start, isAfter: true, Without(plan, sequence.ModuleIds))));

    /// <summary>Starts a new line with a module, placed or not (<see cref="StartLine(IReadOnlyList{int}, Point)"/>).</summary>
    public static IEditCommand<LayoutDrawing> StartLine(int moduleId, Point centre) => StartLine([moduleId], centre);

    /// <summary>Makes a sequence of placed modules, or a single one that may be unplaced, a line of its own, with its middle at <paramref name="centre"/> or where there is room nearest to that.</summary>
    public static IEditCommand<LayoutDrawing> StartLine(IReadOnlyList<int> moduleIds, Point centre) => WithGroups("Start line", moduleIds, id => StartLineOne(id, centre), ids => StartLineSequence(ids, centre));

    private static EditCommand<LayoutDrawing> StartLineSequence(IReadOnlyList<int> moduleIds, Point centre) => Command("Start line", plan =>
    {
        if (ModuleSequence.Of(plan.Layout, moduleIds) is not { } sequence) return false;
        var first = sequence.ModuleIds[0];
        if (!Change(plan, joints => TakeFromLine(joints, sequence.Entrance, sequence.Exit)) || AnchorOf(plan, first) is not { } anchor) return false;
        anchor.IsLocked = false;
        var moving = LayoutJoints.Of(plan.Layout).Groups().First(g => g.Contains(first));
        return BoundsOf(plan, moving) is not { } bounds || MoveGroup(plan, first, new Transform(Angle.Zero, Spot(plan, bounds, moving, centre) - bounds.Center));
    });

    /// <summary>The command <paramref name="one"/> for a single module in no group, else <paramref name="several"/> for the modules with all of the module groups they are in, which are never divided.</summary>
    private static EditCommand<LayoutDrawing> WithGroups(string description, IReadOnlyList<int> moduleIds, Func<int, IEditCommand<LayoutDrawing>> one, Func<IReadOnlyList<int>, IEditCommand<LayoutDrawing>> several) =>
        new(description, plan => (ModuleGrouping.WithGroups(plan.Layout, moduleIds) is var all && all is [var only] ? one(only) : several(all)).Apply(plan));

    private static bool Arrange(LayoutDrawing plan, ModuleSequence sequence, Line line, int index)
    {
        var isSameLine = line.Id == sequence.Line.Id;
        if (index < 0 || index > line.Entries.Count || isSameLine && index >= sequence.Index && index <= sequence.End) return false;
        var (at, isAfter) = EndBefore(plan, line, index);
        return Put(plan, sequence, at, isAfter, OrderWith(plan, sequence.ModuleIds, line, isSameLine && index > sequence.End ? index - sequence.ModuleIds.Count : index));
    }

    /// <summary>Joins a sequence to the end <paramref name="at"/>, between it and what is joined there, if anything; turned around only when it can't be joined the way it is.</summary>
    private static bool Put(LayoutDrawing plan, ModuleSequence sequence, ExitReference at, bool isAfter, IReadOnlyList<LineOrder> wanted)
    {
        var (entrance, exit) = (sequence.Entrance, sequence.Exit);
        var taken = LayoutJoints.Of(plan.Layout);
        TakeFromLine(taken, entrance, exit);
        var moving = taken.Groups().First(g => g.Contains(entrance.ModuleId));
        // Not in a branch from the modules themselves.
        if (moving.Contains(at.ModuleId)) return false;
        var standing = AnchorOf(plan, at.ModuleId) is { } anchor && !moving.Contains(anchor.ModuleId) ? anchor.ModuleId : at.ModuleId;
        var (near, far) = isAfter ? (entrance, exit) : (exit, entrance);
        return JoinedBy(near, far) || JoinedBy(far, near);

        bool JoinedBy(ExitReference end, ExitReference through) => Change(plan, joints =>
        {
            TakeFromLine(joints, entrance, exit);
            if (joints.At(at) is not { } joint) return joints.Add(at, end);
            var next = joint.Other(at);
            joints.Remove(joint);
            return joints.Add(at, end) && joints.Add(through, next, joint.IsClosing);
        }, standing, wanted);
    }

    /// <summary>The area that placed modules take up; null when none of them has an outline.</summary>
    private static BoundingBox? BoundsOf(LayoutDrawing plan, IReadOnlyList<int> moduleIds) =>
        LayoutScene.Of(plan).Modules.Where(m => moduleIds.Contains(m.Id)).Select(m => m.Outline?.Bounds).OfType<BoundingBox>().ToList() is { Count: > 0 } boxes
            ? boxes.Aggregate((a, b) => a.Union(b)) : null;
}
