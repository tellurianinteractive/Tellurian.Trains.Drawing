using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The walking paths that belong to modules (HP-18, <see cref="WalkingPathAttachment"/>): along a side, outside the spaces for its
/// operators, or through a duck-under area. They are worked out from where the modules stand after every change, so that they
/// follow the layout; a module that is joined to modules with paths along the sides that its own sides go on from gets paths
/// there too, and a module with duck-under areas gets a path through each, across the track, when it is placed (decided 2026-12-18).
/// </summary>
public static class ModuleWalkingPaths
{
    /// <summary>How near the corners of the sides of two joined modules are, mm, for one side to go on from the other.</summary>
    public const double JoinedCorners = 5;

    /// <summary>How near the centre lines of a path are, mm, to be the same: they are worked out anew, and rounded when written.</summary>
    private const double Same = 0.01;

    extension(LayoutDrawing plan)
    {
        /// <summary>
        /// This layout drawing, or a copy of it, with the paths that belong to modules where those modules stand now; the paths of
        /// modules that aren't placed, or whose side or duck-under area is gone, are removed. For an editor, after any change.
        /// </summary>
        public LayoutDrawing WithModulePathsFollowing()
        {
            if (!plan.WalkingPaths.Any(p => p.Attachment is not null)) return plan;
            var placements = LayoutPlanCommands.PlacementsOf(plan, LayoutJoints.Of(plan.Layout));
            var worked = plan.WalkingPaths.Where(p => p.Attachment is not null)
                .Select(p => (p.Id, Line: plan.CentreLineOf(p.Attachment!, plan.WidthOf(p), placements))).ToList();
            if (worked.All(w => w.Line is { } line && plan.FindWalkingPath(w.Id) is { } path && IsSame(line, path.CentreLine))) return plan;
            var edited = plan.EditedPlan();
            foreach (var (id, line) in worked)
            {
                if (edited.FindWalkingPath(id) is not { } path) continue;
                if (line is null) edited.WalkingPaths.Remove(path);
                else path.CentreLine = line;
            }
            return edited;
        }

        /// <summary>
        /// This layout drawing, or a copy of it, where each module that is placed now but wasn't in <paramref name="before"/> has
        /// paths along its sides that go on from sides of modules it is joined to that have paths, and through its duck-under areas.
        /// For an editor, after any change; the paths are worked out by <see cref="WithModulePathsFollowing"/>.
        /// </summary>
        public LayoutDrawing WithPathsOfNewModules(LayoutDrawing before)
        {
            ArgumentNullException.ThrowIfNull(before);
            var joints = LayoutJoints.Of(plan.Layout);
            var earlier = LayoutJoints.Of(before.Layout).Members.ToHashSet();
            var added = joints.Members.Where(m => !earlier.Contains(m)).ToList();
            if (added.Count == 0) return plan;
            var placements = LayoutPlanCommands.PlacementsOf(plan, joints);
            var wanted = added.SelectMany(id => plan.PathsOfNewModule(id, placements)).Where(a => !plan.WalkingPaths.Any(p => p.Attachment == a)).Distinct().ToList();
            if (wanted.Count == 0) return plan;
            var edited = plan.EditedPlan();
            foreach (var attachment in wanted) edited.Add(new WalkingPath { CentreLine = PathDrawing.Polyline([Point.Origin, new(1, 0)]), Attachment = attachment });
            return edited;
        }

        /// <summary>The side of a placed module nearest <paramref name="point"/>, if it is at most <paramref name="reach"/> mm from it.</summary>
        public WalkingPathAttachment? ModuleSideAt(LayoutScene scene, Point point, double reach)
        {
            ArgumentNullException.ThrowIfNull(scene);
            return scene.Modules
                .SelectMany(m => m.Placed.Module.Drawing.Sides.Select((side, index) => (Module: m, Index: index, Path: side.Path.ToPath())))
                .Where(s => s.Path.Length > Tolerance.Length)
                .Select(s => (s.Module.Id, s.Index, Distance: s.Path.Transformed(s.Module.Placement).Project(point).Pose.Position.DistanceTo(point)))
                .Where(s => s.Distance <= reach)
                .OrderBy(s => s.Distance)
                .Select(s => WalkingPathAttachment.AlongSide(s.Id, s.Index))
                .FirstOrDefault();
        }

        /// <summary>The centre line of a path <paramref name="width"/> mm wide that belongs to a module, where the module stands; null when it isn't placed or hasn't the side or area.</summary>
        public PathDrawing? CentreLineOf(WalkingPathAttachment attachment, double width, IReadOnlyDictionary<int, Transform> placements)
        {
            ArgumentNullException.ThrowIfNull(attachment);
            ArgumentNullException.ThrowIfNull(placements);
            if (!placements.TryGetValue(attachment.ModuleId, out var placement) || plan.Layout.FindModule(attachment.ModuleId) is not { } placed) return null;
            var drawing = placed.Module.Drawing;
            var line = attachment switch
            {
                { SideIndex: int side } => drawing.WalkingPathAlong(side, width),
                { DuckUnderIndex: int area } => drawing.WalkingPathThrough(area, width),
                _ => null,
            };
            return line is null || line.Points.Count < 2 ? null : PathDrawing.Polyline(line.Points.Select(placement.Apply));
        }

        /// <summary>The paths that a module just placed gets: through each duck-under area, and along each side that goes on from a side with a path of a module it is joined to.</summary>
        private IEnumerable<WalkingPathAttachment> PathsOfNewModule(int moduleId, IReadOnlyDictionary<int, Transform> placements)
        {
            if (plan.Layout.FindModule(moduleId) is not { } placed || !placements.TryGetValue(moduleId, out var placement)) yield break;
            var drawing = placed.Module.Drawing;
            for (var i = 0; i < drawing.DuckUnderAreas.Count; i++) yield return WalkingPathAttachment.ThroughDuckUnder(moduleId, i);
            var withPaths = plan.WalkingPaths.Select(p => p.Attachment).OfType<WalkingPathAttachment>()
                .Where(a => a.ModuleId != moduleId && a.SideIndex is not null)
                .Select(a => plan.SideCorners(a.ModuleId, a.SideIndex!.Value, placements)).OfType<(Point, Point)>().ToList();
            for (var i = 0; i < drawing.Sides.Count; i++)
            {
                var path = drawing.Sides[i].Path.ToPath();
                if (path.Length <= Tolerance.Length) continue;
                var (start, end) = (placement.Apply(path.Start), placement.Apply(path.End));
                // Sides run counter-clockwise round each module, so a side that goes on from another starts where that one ends, or the other way round.
                if (withPaths.Any(c => c.Item2.DistanceTo(start) <= JoinedCorners || c.Item1.DistanceTo(end) <= JoinedCorners)) yield return WalkingPathAttachment.AlongSide(moduleId, i);
            }
        }

        private (Point Start, Point End)? SideCorners(int moduleId, int sideIndex, IReadOnlyDictionary<int, Transform> placements)
        {
            if (plan.Layout.FindModule(moduleId) is not { } placed || !placements.TryGetValue(moduleId, out var placement)) return null;
            var sides = placed.Module.Drawing.Sides;
            if (sideIndex < 0 || sideIndex >= sides.Count) return null;
            var path = sides[sideIndex].Path.ToPath();
            return path.Length <= Tolerance.Length ? null : (placement.Apply(path.Start), placement.Apply(path.End));
        }
    }

    /// <summary>
    /// Adds a walking path along side <paramref name="attachment"/> of a placed module, worked out where the module stands, or removes it
    /// when the side has one: a click on a side adds its path, and another click takes it away.
    /// </summary>
    public static IEditCommand<LayoutDrawing> ToggleModulePath(WalkingPathAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        return new EditCommand<LayoutDrawing>("Walking path along module", plan =>
        {
            if (plan.WalkingPaths.FirstOrDefault(p => p.Attachment == attachment) is { } existing)
            {
                var without = plan.EditedPlan();
                without.WalkingPaths.RemoveAll(p => p.Id == existing.Id);
                return without;
            }
            var placements = LayoutPlanCommands.PlacementsOf(plan, LayoutJoints.Of(plan.Layout));
            var width = plan.DefaultWalkingPathWidth;
            if (plan.CentreLineOf(attachment, width, placements) is not { } line) return plan;
            var edited = plan.EditedPlan();
            edited.Add(new WalkingPath { CentreLine = line, Attachment = attachment });
            return edited;
        });
    }

    /// <summary>
    /// Adds a walking path through each duck-under area of the placed modules that has none, e.g. of modules placed before they got
    /// one when placed, or whose path was deleted; it is worked out where the module stands.
    /// </summary>
    public static IEditCommand<LayoutDrawing> AddDuckUnderPaths() => new EditCommand<LayoutDrawing>("Add walking paths through duck-unders", plan =>
    {
        var placements = LayoutPlanCommands.PlacementsOf(plan, LayoutJoints.Of(plan.Layout));
        var wanted = plan.Layout.Modules.Where(m => placements.ContainsKey(m.Id))
            .SelectMany(m => Enumerable.Range(0, m.Module.Drawing.DuckUnderAreas.Count).Select(i => WalkingPathAttachment.ThroughDuckUnder(m.Id, i)))
            .Where(a => !plan.WalkingPaths.Any(p => p.Attachment == a))
            .Select(a => (Attachment: a, Line: plan.CentreLineOf(a, plan.DefaultWalkingPathWidth, placements)))
            .Where(w => w.Line is not null).ToList();
        if (wanted.Count == 0) return plan;
        var edited = plan.EditedPlan();
        foreach (var (attachment, line) in wanted) edited.Add(new WalkingPath { CentreLine = line!, Attachment = attachment });
        return edited;
    });

    /// <summary>Whether <paramref name="plan"/> has a placed module with a duck-under area without a walking path through it.</summary>
    public static bool LacksDuckUnderPaths(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var members = LayoutJoints.Of(plan.Layout).Members.ToHashSet();
        return plan.Layout.Modules.Where(m => members.Contains(m.Id))
            .Any(m => Enumerable.Range(0, m.Module.Drawing.DuckUnderAreas.Count).Any(i => !plan.WalkingPaths.Any(p => p.Attachment == WalkingPathAttachment.ThroughDuckUnder(m.Id, i))));
    }

    private static bool IsSame(PathDrawing a, PathDrawing b)
    {
        var (first, second) = (a.Tessellate().Points, b.Tessellate().Points);
        return first.Count == second.Count && first.Zip(second).All(p => p.First.DistanceTo(p.Second) <= Same);
    }
}
