using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The walking paths of a layout drawing for the train drivers (HP-18): open centre lines of lines and arcs, each with a width. A path
/// without a width of its own is as wide as the minimum clearance between the modules, and follows it when it is changed; a path
/// made narrower than that is a warning. Paths are drawn joined to each other where one ends on another, and along the modules,
/// whose edges they snap to with their sides.
/// </summary>
public static class WalkingPaths
{
    /// <summary>How sharp a corner of a module must be for the place where a path turns around it to be snapped to, degrees.</summary>
    private const double LeastCornerTurn = 30;

    /// <summary>How sharp a corner of a module may be for that place to be snapped to, degrees: around a sharper one it is far off.</summary>
    private const double LargestCornerTurn = 120;

    /// <summary>
    /// The width of a path that has none of its own, mm: the minimum clearance between the modules (<see cref="LayoutCheck.Clearance"/>),
    /// or else <see cref="LayoutDrawingSettings.DefaultWalkingPathWidth"/>.
    /// </summary>
    public static double DefaultWidth(LayoutDrawing plan) => LayoutCheck.Clearance(plan) ?? LayoutDrawingSettings.DefaultWalkingPathWidth;

    /// <summary>The width of <paramref name="path"/> in <paramref name="plan"/>, its own or the default, mm.</summary>
    public static double WidthOf(LayoutDrawing plan, WalkingPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.Width ?? DefaultWidth(plan);
    }

    /// <summary>The walking path with <paramref name="id"/>; null when there is none.</summary>
    public static WalkingPath? Find(LayoutDrawing plan, int? id)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return id is int wanted ? plan.WalkingPaths.FirstOrDefault(p => p.Id == wanted) : null;
    }

    /// <summary>
    /// <paramref name="plan"/>, or a copy of it, with <see cref="LayoutDrawingSettings.WalkingPathWidth"/> that of <see cref="DefaultWidth"/>,
    /// so that whoever reads the file gets the width of the paths that have none of their own: for an editor, after any change.
    /// </summary>
    public static LayoutDrawing WithDefaultWidth(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var width = DefaultWidth(plan);
        if (Math.Abs(plan.Settings.WalkingPathWidth - width) <= Tolerance.Length) return plan;
        var edited = plan.EditedPlan();
        edited.Settings = edited.Settings with { WalkingPathWidth = width };
        return edited;
    }

    /// <summary>
    /// The walking path at <paramref name="point"/>: within <paramref name="tolerance"/> mm of its centre line, or anywhere on it outside the
    /// modules, so that a module a path passes under is still chosen by a click on it. The nearest when there are several.
    /// </summary>
    public static WalkingPath? At(LayoutDrawing plan, LayoutScene scene, Point point, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        var isOnModule = new Lazy<bool>(() => scene.ModuleAt(point) is not null);
        return plan.WalkingPaths
            .Select(p => (Path: p, Distance: Measure.PointToPolyline(point, CentreLineOf(p))))
            .Where(p => p.Distance <= tolerance || (p.Distance <= WidthOf(plan, p.Path) / 2 && !isOnModule.Value))
            .OrderBy(p => p.Distance)
            .Select(p => p.Path)
            .FirstOrDefault();
    }

    /// <summary>
    /// What a path of <paramref name="width"/> mm being drawn snaps to: the corners and centre lines of the other paths, so that it
    /// is joined to them, and the edges of the modules moved out by half the width, so that its side runs along them, with the
    /// places where it turns around their corners.
    /// </summary>
    public static IEnumerable<SnapTarget> SnapTargets(LayoutDrawing plan, LayoutScene scene, double width)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        return SnapTargetsOf(plan, scene, width);
    }

    /// <summary>The walking paths made narrower than the minimum clearance between the modules (HP-18).</summary>
    public static IEnumerable<LayoutFinding> Findings(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return LayoutCheck.Clearance(plan) is double least ? NarrowerThan(plan, least) : [];
    }

    /// <summary>Adds a walking path along <paramref name="centreLine"/>, as wide as the default; one without length isn't added.</summary>
    public static IEditCommand<LayoutDrawing> Add(PathDrawing centreLine)
    {
        ArgumentNullException.ThrowIfNull(centreLine);
        return new EditCommand<LayoutDrawing>("Add walking path", plan =>
        {
            if (centreLine.Steps.Count == 0 || centreLine.ToPath().Length < Tolerance.Length) return plan;
            var edited = plan.EditedPlan();
            edited.Add(new WalkingPath { CentreLine = centreLine with { IsClosed = false } });
            return edited;
        });
    }

    /// <summary>Removes the walking path with <paramref name="id"/>.</summary>
    public static IEditCommand<LayoutDrawing> Remove(int id) => Change("Remove walking path", id, (plan, path) => plan.WalkingPaths.Remove(path));

    /// <summary>Gives the walking path with <paramref name="id"/> a width of its own, mm, or the default with null.</summary>
    public static IEditCommand<LayoutDrawing> SetWidth(int id, double? width) =>
        Change("Walking path width", id, (_, path) => path.Width = width is double w && w > 0 ? w : null);

    /// <summary>Gives the walking path with <paramref name="id"/> a label, or none.</summary>
    public static IEditCommand<LayoutDrawing> SetLabel(int id, string? label) =>
        Change("Walking path label", id, (_, path) => path.Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim());

    /// <summary>The centre line of <paramref name="path"/> as lines, for measuring.</summary>
    public static Polyline CentreLineOf(WalkingPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.CentreLine.Tessellate(Tolerance.AreaChord);
    }

    private static IEnumerable<SnapTarget> SnapTargetsOf(LayoutDrawing plan, LayoutScene scene, double width)
    {
        foreach (var path in plan.WalkingPaths)
        {
            foreach (var corner in Corners(path.CentreLine)) yield return new PointTarget(corner, path);
            foreach (var (start, end) in CentreLineOf(path).Edges()) yield return new EdgeTarget(start, end, path);
        }
        var half = width / 2;
        foreach (var module in scene.Modules)
        {
            if (module.Outline is not { Points.Count: >= 3 } outline) continue;
            foreach (var (start, end) in PolygonOffset.Offset(outline, half, Tolerance.AreaChord).Edges()) yield return new EdgeTarget(start, end, module);
            foreach (var corner in OutsideCorners(outline, half)) yield return new PointTarget(corner, module);
        }
    }

    private static IEnumerable<LayoutFinding> NarrowerThan(LayoutDrawing plan, double least)
    {
        foreach (var path in plan.WalkingPaths.Where(p => p.Width is double width && width < least - Tolerance.Written))
        {
            var centreLine = path.CentreLine.ToPath();
            yield return new(LayoutFindingCode.NarrowWalkingPath, null, centreLine.PoseAt(centreLine.Length / 2).Position, Value: path.Width, WalkingPathId: path.Id);
        }
    }

    /// <summary>Where <paramref name="path"/> starts and where each of its steps ends.</summary>
    private static IEnumerable<Point> Corners(PathDrawing path)
    {
        yield return path.Start;
        foreach (var segment in path.ToPath().Segments) yield return segment.End;
    }

    /// <summary>
    /// Where a path whose side runs along both edges at a corner of <paramref name="outline"/> turns: <paramref name="half"/> mm out from
    /// each of them, at the corners that are sharp enough to be corners rather than the bends of a curve.
    /// </summary>
    private static IEnumerable<Point> OutsideCorners(Polyline outline, double half)
    {
        var points = outline.IsCounterClockwise ? outline.Points : [.. outline.Points.Reverse()];
        var n = points.Count;
        for (var i = 0; i < n; i++)
        {
            var corner = points[i];
            var incoming = corner - points[(i + n - 1) % n];
            var outgoing = points[(i + 1) % n] - corner;
            if (incoming.Length < Tolerance.Length || outgoing.Length < Tolerance.Length || incoming.Cross(outgoing) <= 0) continue;
            var turn = Math.Abs((outgoing.Direction - incoming.Direction).Signed.Degrees);
            if (turn is < LeastCornerTurn or > LargestCornerTurn) continue;
            // Outwards from a counter-clockwise outline is to the right of its edges.
            var outwards = (-incoming.Normalized.LeftNormal - outgoing.Normalized.LeftNormal).Normalized;
            yield return corner + outwards * (half / Math.Cos(turn / 2 * Math.PI / 180));
        }
    }

    private static EditCommand<LayoutDrawing> Change(string description, int id, Action<LayoutDrawing, WalkingPath> change) =>
        new EditCommand<LayoutDrawing>(description, plan =>
        {
            if (Find(plan, id) is null) return plan;
            var edited = plan.EditedPlan();
            if (Find(edited, id) is not { } path) return plan;
            change(edited, path);
            return edited;
        });
}
