using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>A module where it stands in the locality.</summary>
/// <param name="Placed">The module with its id in the layout.</param>
/// <param name="Placement">From the module's coordinates to the locality's.</param>
/// <param name="Outline">Its baseboard in the locality; null when it can't be told.</param>
/// <param name="Group">The id of the main line of the connected group it is in.</param>
public sealed record SceneModule(PlacedModule Placed, Transform Placement, Polyline? Outline, int Group)
{
    /// <summary>The module's id in the layout.</summary>
    public int Id => Placed.Id;
}

/// <summary>A module group where it is in the locality (HP-25).</summary>
/// <param name="Group">The group.</param>
/// <param name="Modules">Its modules, in the order of their line.</param>
/// <param name="Label">Its name in a label beside it, with a line to its middle module.</param>
public sealed record SceneModuleGroup(ModuleGroup Group, IReadOnlyList<SceneModule> Modules, SceneLabel Label);

/// <summary>An end that nothing is joined to, with its pose in the locality, facing out of the module.</summary>
public sealed record SceneEnd(ExitReference Exit, Pose Pose, int Group);

/// <summary>A joint where it is in the locality.</summary>
/// <param name="Check">How it fits.</param>
/// <param name="Pose">The pose of its first end.</param>
/// <param name="Other">The pose of its second end: in the same place, unless the joint closes a loop or rejoining line with a gap.</param>
/// <param name="Closure">The gap, for a joint that closes a loop or rejoining line.</param>
public sealed record SceneJoint(JointCheck Check, Pose Pose, Pose Other, ClosureCheck? Closure)
{
    /// <summary>Whether the ends are too far apart, or too much turned from each other, to be joined.</summary>
    public bool IsApart => Closure is { IsWithin: false };

    /// <summary>How it is marked: as it fits, or as one that doesn't when its ends don't meet, however well their end profiles match.</summary>
    public JointMarker Marker => IsApart ? JointMarker.Incompatible : Check.Marker;
}

/// <summary>A group being moved so that one of its free ends meets a free end of another group.</summary>
/// <param name="Moving">The end of the moving group.</param>
/// <param name="Stationary">The end it meets.</param>
/// <param name="Movement">The movement of the whole group that makes them meet exactly.</param>
public sealed record LayoutSnap(ExitReference Moving, ExitReference Stationary, Transform Movement);

/// <summary>What a layout drawing shows in its locality: the placed modules, their free ends and their joints, worked out once for each version of it.</summary>
public sealed class LayoutScene
{
    /// <summary>How much a moved group is turned at most to meet another, degrees.</summary>
    private const double LargestSnapTurn = 45;

    private LayoutScene(IReadOnlyList<SceneModule> modules, IReadOnlyList<SceneEnd> freeEnds, IReadOnlyList<SceneJoint> joints, LayoutJoints connections, IReadOnlyList<SceneLabel> labels, IReadOnlyList<SceneModuleGroup> moduleGroups)
    {
        Modules = modules;
        Labels = labels;
        ModuleGroups = moduleGroups;
        FreeEnds = freeEnds;
        Joints = joints;
        Connections = connections;
    }

    /// <summary>The modules that are placed.</summary>
    public IReadOnlyList<SceneModule> Modules { get; }

    /// <summary>The floating labels of the modules whose names aren't written on them (HP-9).</summary>
    public IReadOnlyList<SceneLabel> Labels { get; }

    /// <summary>The module groups, with their names (HP-25).</summary>
    public IReadOnlyList<SceneModuleGroup> ModuleGroups { get; }

    /// <summary>The module group whose name is at <paramref name="point"/>.</summary>
    public SceneModuleGroup? ModuleGroupAt(Point point) => ModuleGroups.LastOrDefault(g => g.Label.Box.Contains(point));

    /// <summary>The floating label of the module with <paramref name="moduleId"/>; null when its name is written on it.</summary>
    public SceneLabel? LabelOf(int moduleId) => Labels.FirstOrDefault(l => l.ModuleId == moduleId);

    /// <summary>The floating label at <paramref name="point"/>; the one drawn last when they overlap.</summary>
    public SceneLabel? LabelAt(Point point) => Labels.LastOrDefault(l => l.Box.Contains(point));

    /// <summary>Their ends that nothing is joined to.</summary>
    public IReadOnlyList<SceneEnd> FreeEnds { get; }

    /// <summary>Every joint between them.</summary>
    public IReadOnlyList<SceneJoint> Joints { get; }

    /// <summary>Which ends are joined.</summary>
    public LayoutJoints Connections { get; }

    /// <summary>The bounds of everything placed.</summary>
    public BoundingBox Bounds => Modules.Where(m => m.Outline is not null).Aggregate(BoundingBox.Empty, (box, m) => box.Union(m.Outline!.Bounds));

    /// <summary>The scene of <paramref name="plan"/>.</summary>
    public static LayoutScene Of(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var connections = LayoutJoints.Of(plan.Layout);
        var groups = plan.Layout.MainLines.SelectMany(l => plan.Layout.GroupOf(l).SelectMany(g => g.Entries).Select(e => (e.ModuleId, l.Id)))
            .DistinctBy(g => g.ModuleId).ToDictionary(g => g.ModuleId, g => g.Id);
        var placements = LayoutPlanCommands.PlacementsOf(plan, connections);
        var modules = plan.Layout.Modules.Where(m => placements.ContainsKey(m.Id)).Select(m =>
            new SceneModule(m, placements[m.Id], LayoutShapes.OutlineOf(m.Module, plan.Layout.FindEndProfile)?.Placed(placements[m.Id]), groups.GetValueOrDefault(m.Id))).ToList();
        Pose? PoseOf(ExitReference exit) => placements.TryGetValue(exit.ModuleId, out var at) && connections.PoseOf(exit) is { } pose ? at.Apply(pose) : null;
        var (labels, moduleGroups) = LayoutLabels.WithGroups(plan, modules);
        return new(
            modules,
            [.. modules.SelectMany(m => connections.FreeExits(m.Id).Select(e => PoseOf(e) is { } pose ? new SceneEnd(e, pose, m.Group) : null).OfType<SceneEnd>())],
            [.. connections.All.Select(j => PoseOf(j.First) is { } first && PoseOf(j.Second) is { } second ? Joint(plan, j, first, second) : null).OfType<SceneJoint>()],
            connections,
            labels,
            moduleGroups);
    }

    /// <summary>
    /// A joint as the shared model works it out (<c>plan.Placement().Joints</c> and <c>Closures</c>), but with the fit of its ends
    /// remembered (<see cref="LayoutFit"/>): comparing every end profile again at each change would take too long.
    /// </summary>
    private static SceneJoint? Joint(LayoutDrawing plan, LayoutJoint joint, Pose first, Pose second)
    {
        if (LayoutFit.Check(plan.Layout, joint.First, joint.Second) is not { } check) return null;
        double LegsOf(ExitReference exit) => plan.Layout.FindEntry(exit.ModuleId)?.LegAdjustment ?? 0;
        var gap = Join.Gap(first, second);
        return new(
            check with
            {
                LineId = plan.Layout.LineOf(joint.Second.ModuleId)?.Id ?? 0,
                IsClosing = joint.IsClosing,
                Decision = plan.Layout.FindJoint(joint.First, joint.Second),
                HeightStep = check.HeightStep + LegsOf(joint.Second) - LegsOf(joint.First),
            },
            first,
            second,
            joint.IsClosing ? new(joint.First, joint.Second, gap, gap.IsWithin(plan.Settings.JointGap, plan.Settings.JointAngle)) : null);
    }

    /// <summary>The placed module with <paramref name="moduleId"/>.</summary>
    public SceneModule? Find(int moduleId) => Modules.FirstOrDefault(m => m.Id == moduleId);

    /// <summary>The free end <paramref name="exit"/>; null when it is joined or not placed.</summary>
    public SceneEnd? FindFreeEnd(ExitReference? exit) => exit is null ? null : FreeEnds.FirstOrDefault(e => e.Exit == exit);

    /// <summary>The joint of <paramref name="exit"/>.</summary>
    public SceneJoint? FindJoint(ExitReference? exit) => exit is null ? null : Joints.FirstOrDefault(j => j.Check.First == exit || j.Check.Second == exit);

    /// <summary>The module at <paramref name="point"/>, the smallest when several overlap, so that each can be picked.</summary>
    public SceneModule? ModuleAt(Point point) =>
        Modules.Where(m => m.Outline is { } o && o.Bounds.Contains(point) && o.Contains(point)).MinBy(m => Math.Abs(m.Outline!.SignedArea));

    /// <summary>
    /// The end to go on from after <paramref name="added"/> is joined, so that a line is built without pointing: its first free
    /// right end, or any other free end of it, or else the free end nearest to it in its group.
    /// </summary>
    public SceneEnd? NextEnd(int added)
    {
        var own = FreeEnds.Where(e => e.Exit.ModuleId == added).OrderBy(e => e.Exit.Number).ThenByDescending(e => e.Exit.Side == ExitSide.Right).FirstOrDefault();
        if (own is not null || Find(added) is not { } module) return own;
        var position = module.Placement.Apply(Point.Origin);
        return FreeEnds.Where(e => e.Group == module.Group).MinBy(e => e.Pose.Position.DistanceTo(position));
    }

    /// <summary>
    /// The free end of another group that a free end of <paramref name="group"/> comes near to when the group is moved by
    /// <paramref name="offset"/>, and that faces it, give or take 45°; null when there is none within <paramref name="tolerance"/> mm.
    /// </summary>
    public LayoutSnap? Snap(int group, Vector offset, double tolerance)
    {
        var moving = FreeEnds.Where(e => e.Group == group).ToList();
        var nearest = FreeEnds.Where(e => e.Group != group)
            .SelectMany(s => moving.Select(m => (Moving: m, Stationary: s, Distance: (m.Pose.Position + offset).DistanceTo(s.Pose.Position))))
            .Where(p => p.Distance <= tolerance && Math.Abs((p.Moving.Pose.Heading - p.Stationary.Pose.Heading + Angle.Half).Signed.Degrees) <= LargestSnapTurn)
            .OrderBy(p => p.Distance).FirstOrDefault();
        return nearest.Moving is null ? null : new(nearest.Moving.Exit, nearest.Stationary.Exit, Join.PlacementFor(nearest.Stationary.Pose, nearest.Moving.Pose));
    }
}
