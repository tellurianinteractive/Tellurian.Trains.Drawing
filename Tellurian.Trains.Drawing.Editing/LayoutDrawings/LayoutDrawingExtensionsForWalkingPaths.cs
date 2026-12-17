using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The walking paths of a layout drawing for the train drivers (HP-18), and the minimum clearance between its modules that they follow:
/// a path without a width of its own is as wide as the clearance, and a path made narrower than that is a warning. Paths are drawn
/// joined to each other where one ends on another, and along the modules, whose edges they snap to with their sides.
/// </summary>
public static class LayoutDrawingExtensionsForWalkingPaths
{
    /// <summary>How sharp a corner of a module must be for the place where a path turns around it to be snapped to, degrees.</summary>
    private const double LeastCornerTurn = 30;

    /// <summary>How sharp a corner of a module may be for that place to be snapped to, degrees: around a sharper one it is far off.</summary>
    private const double LargestCornerTurn = 120;

    /// <summary>
    /// The least width, mm, that tells an aisle or walking path width typed in centimetres into the field that took metres up to
    /// 0.27.0: 80 meant 80 cm, not 80 m. No aisle is 2 m or wider.
    /// </summary>
    public const double LeastWidthTypedAsCentimetres = 2000;

    /// <summary>How much too wide such a width is: metres taken for centimetres.</summary>
    private const double CentimetresPerMetre = 100;

    extension(LayoutDrawing plan)
    {
        /// <summary>
        /// The minimum clearance between the modules, mm, whether aisles are checked or not: the layout drawing's own, or the
        /// locality's, or the standard's; null when none of them has one.
        /// </summary>
        public double? Clearance =>
            (plan.Settings.MinimumClearance ?? plan.Locality.MinimumAisleWidth ?? plan.PrimaryStandard?.MinimumClearance) is double least && least > 0 ? least : null;

        /// <summary>
        /// The width of a walking path that has none of its own, mm: the <see cref="Clearance"/>, or else
        /// <see cref="LayoutDrawingSettings.DefaultWalkingPathWidth"/>.
        /// </summary>
        public double DefaultWalkingPathWidth => plan.Clearance ?? LayoutDrawingSettings.DefaultWalkingPathWidth;

        /// <summary>The width of <paramref name="path"/>, its own or the default, mm.</summary>
        public double WidthOf(WalkingPath path)
        {
            ArgumentNullException.ThrowIfNull(path);
            return path.Width ?? plan.DefaultWalkingPathWidth;
        }

        /// <summary>The walking path with <paramref name="id"/>; null when there is none.</summary>
        public WalkingPath? FindWalkingPath(int? id) => id is int wanted ? plan.WalkingPaths.FirstOrDefault(p => p.Id == wanted) : null;

        /// <summary>
        /// This layout drawing, or a copy of it, with <see cref="LayoutDrawingSettings.WalkingPathWidth"/> that of <see cref="DefaultWalkingPathWidth"/>,
        /// so that whoever reads the file gets the width of the paths that have none of their own: for an editor, after any change.
        /// </summary>
        public LayoutDrawing WithDefaultWalkingPathWidth()
        {
            var width = plan.DefaultWalkingPathWidth;
            if (Math.Abs(plan.Settings.WalkingPathWidth - width) <= Tolerance.Length) return plan;
            var edited = plan.EditedPlan();
            edited.Settings = edited.Settings with { WalkingPathWidth = width };
            return edited;
        }

        /// <summary>
        /// This layout drawing, or a copy of it, with the minimum clearance and the widths of walking paths that were typed in
        /// centimetres into the fields that took metres (<see cref="LeastWidthTypedAsCentimetres"/>) made what was meant.
        /// </summary>
        public LayoutDrawing WithWidthsTypedAsCentimetres()
        {
            static bool IsTypedAsCentimetres(double? width) => width >= LeastWidthTypedAsCentimetres;
            if (!IsTypedAsCentimetres(plan.Settings.MinimumClearance) && !plan.WalkingPaths.Any(p => IsTypedAsCentimetres(p.Width))) return plan;
            var edited = plan.EditedPlan();
            if (IsTypedAsCentimetres(edited.Settings.MinimumClearance))
                edited.Settings = edited.Settings with { MinimumClearance = edited.Settings.MinimumClearance / CentimetresPerMetre };
            foreach (var path in edited.WalkingPaths.Where(p => IsTypedAsCentimetres(p.Width))) path.Width /= CentimetresPerMetre;
            return edited.WithDefaultWalkingPathWidth();
        }

        /// <summary>
        /// The walking path at <paramref name="point"/>: within <paramref name="tolerance"/> mm of its centre line, or anywhere on it outside the
        /// modules, so that a module a path passes under is still chosen by a click on it. The nearest when there are several.
        /// </summary>
        public WalkingPath? WalkingPathAt(LayoutScene scene, Point point, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(scene);
            var isOnModule = new Lazy<bool>(() => scene.ModuleAt(point) is not null);
            return plan.WalkingPaths
                .Select(p => (Path: p, Distance: Measure.PointToPolyline(point, p.CentrePolyline)))
                .Where(p => p.Distance <= tolerance || (p.Distance <= plan.WidthOf(p.Path) / 2 && !isOnModule.Value))
                .OrderBy(p => p.Distance)
                .Select(p => p.Path)
                .FirstOrDefault();
        }

        /// <summary>
        /// What a path of <paramref name="width"/> mm being drawn snaps to: the corners and centre lines of the other paths, so that it
        /// is joined to them, and the edges of the modules moved out by half the width, so that its side runs along them, with the
        /// places where it turns around their corners.
        /// </summary>
        public IEnumerable<SnapTarget> WalkingPathSnapTargets(LayoutScene scene, double width)
        {
            ArgumentNullException.ThrowIfNull(scene);
            return SnapTargetsOf(plan, scene, width);
        }

        /// <summary>The walking paths made narrower than the <see cref="Clearance"/> (HP-18).</summary>
        public IEnumerable<LayoutFinding> WalkingPathFindings() => plan.Clearance is double least ? NarrowerThan(plan, least) : [];
    }

    private static IEnumerable<SnapTarget> SnapTargetsOf(LayoutDrawing plan, LayoutScene scene, double width)
    {
        foreach (var path in plan.WalkingPaths)
        {
            foreach (var corner in path.Corners) yield return new PointTarget(corner, path);
            foreach (var (start, end) in path.CentrePolyline.Edges()) yield return new EdgeTarget(start, end, path);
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
            yield return new(LayoutFindingCode.NarrowWalkingPath, ModuleId: null, centreLine.PoseAt(centreLine.Length / 2).Position, Value: path.Width, WalkingPathId: path.Id);
        }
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
}
