using Tellurian.Trains.Drawing.Editing.Spatial;
using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Drawing.Editing.Tools;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// What the select and move tool needs for the module editor's section dividers (Phase 6), tracks drawn as polylines
/// (Phase 7) and end plates: divider points on top, then the points where tracks cross, then track points, then the
/// dividers' lines, then the tracks, then the drawn end plates. A click near a crossing selects it, to mark it as a slip;
/// further away, the track. snap targets on those points, on the tracks' lines, on the end profiles' track positions and on the
/// module's outline; and moves. An item's points move with it, so dragging doesn't snap it to itself. End plates are
/// selected to give them end profiles, and dragged along their lines; their corners are dragged to make them wider or
/// narrower (<see cref="ModuleOutline.MoveEndPlates"/>).
/// </summary>
public sealed class ModuleScene : ISelectableScene<ModuleFileContent, ModuleItem>
{
    public const double IndexCellSize = 500;

    /// <summary>
    /// Whether the outline is being drawn (the outline tool): then only its movable corners and its lines are hit, and
    /// nothing else.
    /// </summary>
    public bool IsDrawingOutline { get; set; }

    public bool TryHitTest(ModuleFileContent document, Point point, double tolerance, out ModuleItem id)
    {
        if (IsDrawingOutline) return TryHitOutline(document.Module.Drawing, point, tolerance, out id);
        var joints = document.Module.Drawing.InternalJoints;
        for (var j = joints.Count - 1; j >= 0; j--)
        {
            var points = joints[j].Points;
            for (var p = points.Count - 1; p >= 0; p--)
                if (point.DistanceTo(points[p]) <= tolerance) return Found(ModuleItem.OfPoint(j, p), out id);
        }
        if (TrackCrossings.Near(document.Module.Drawing, point, tolerance) is { } crossing) return Found(ModuleItem.OfCrossing(crossing), out id);
        var tracks = document.Module.Drawing.TrackElements;
        for (var t = tracks.Count - 1; t >= 0; t--)
        {
            var points = ModuleTrackPlan.Points(tracks[t]);
            for (var p = points.Count - 1; p >= 0; p--)
                if (point.DistanceTo(points[p]) <= tolerance) return Found(ModuleItem.OfTrackPoint(tracks[t].Id, p), out id);
        }
        foreach (var plate in document.Module.Drawing.EndPlates)
        {
            if (point.DistanceTo(plate.LeftCorner) <= tolerance) return Found(ModuleItem.OfPlateCorner(plate.Id, 0), out id);
            if (point.DistanceTo(plate.RightCorner) <= tolerance) return Found(ModuleItem.OfPlateCorner(plate.Id, 1), out id);
        }
        for (var j = joints.Count - 1; j >= 0; j--)
            if (Measure.PointToPolyline(point, new Polyline(joints[j].Points, isClosed: false)) <= tolerance) return Found(ModuleItem.OfJoint(j), out id);
        for (var t = tracks.Count - 1; t >= 0; t--)
            if (tracks[t] is not BufferStop && tracks[t].Routes().Any(r => Measure.PointToPolyline(point, r.Tessellate()) <= tolerance)) return Found(ModuleItem.OfTrack(tracks[t].Id), out id);
        // A turntable by its rim, after the tracks that end on it.
        for (var t = tracks.Count - 1; t >= 0; t--)
            if (tracks[t] is Turntable turntable && turntable.IsOnRim(point, tolerance)) return Found(ModuleItem.OfTrack(turntable.Id), out id);
        foreach (var plate in document.Module.Drawing.EndPlates)
            if (Measure.PointToPolyline(point, new Polyline([plate.LeftCorner, plate.RightCorner], isClosed: false)) <= tolerance) return Found(ModuleItem.OfPlate(plate.Id), out id);
        id = default;
        return false;
    }

    public BoundingBox BoundsOf(ModuleFileContent document, ModuleItem id)
    {
        if (id.CrossingIndex is { } index)
            return TrackCrossings.Of(document.Module.Drawing) is var crossings && index < crossings.Count ? new(crossings[index].At, crossings[index].At) : BoundingBox.Empty;
        if (id.PlateId is { } plateId)
            return document.Module.Drawing.EndPlate(plateId) is { } plate ? BoundingBox.FromPoints([plate.LeftCorner, plate.RightCorner]) : BoundingBox.Empty;
        if (id.Kind == ModuleItemKind.EndPlateCorner)
            return document.Module.Drawing.EndPlate(id.Joint) is { } plate && PlateCorner(plate, id.Point) is var corner ? new(corner, corner) : BoundingBox.Empty;
        if (id.IsOutline)
        {
            var corners = ModuleOutline.Corners(document.Module.Drawing, id.Joint);
            if (id.Kind == ModuleItemKind.SideCorner) return id.Point < corners.Count ? new(corners[id.Point], corners[id.Point]) : BoundingBox.Empty;
            return id.Point + 1 < corners.Count ? BoundingBox.FromPoints([corners[id.Point], corners[id.Point + 1]]) : BoundingBox.Empty;
        }
        if (id.TrackElementId is { } trackId)
        {
            if (document.Module.Drawing.TrackElements.FirstOrDefault(e => e.Id == trackId) is not { } element) return BoundingBox.Empty;
            if (id.Kind == ModuleItemKind.Track) return element is Turntable turntable ? turntable.Bounds : element.Routes().Aggregate(BoundingBox.Empty, (box, r) => box.Union(r.Bounds));
            var trackPoints = ModuleTrackPlan.Points(element);
            return id.Point < trackPoints.Count ? new(trackPoints[id.Point], trackPoints[id.Point]) : BoundingBox.Empty;
        }
        var joints = document.Module.Drawing.InternalJoints;
        if (id.Joint >= joints.Count) return BoundingBox.Empty;
        var points = joints[id.Joint].Points;
        return id.Kind == ModuleItemKind.Joint ? BoundingBox.FromPoints(points)
            : id.Point < points.Count ? new(points[id.Point], points[id.Point]) : BoundingBox.Empty;
    }

    public SpatialIndex<ModuleItem> Index(ModuleFileContent document)
    {
        var index = new SpatialIndex<ModuleItem>(IndexCellSize);
        // With the outline tool only the outline's items, otherwise all the others, e.g. for selecting with a rubber band.
        foreach (var item in Items(document).Where(i => i.IsOutline == IsDrawingOutline))
        {
            var bounds = BoundsOf(document, item);
            if (!bounds.IsEmpty) index.Set(item, bounds);
        }
        return index;
    }

    public IEnumerable<SnapTarget> SnapTargetsOf(ModuleFileContent document, ModuleItem id)
    {
        if (id.Kind == ModuleItemKind.SideCorner)
        {
            var corners = ModuleOutline.Corners(document.Module.Drawing, id.Joint);
            if (id.Point < corners.Count) yield return new PointTarget(corners[id.Point], id);
            yield break;
        }
        if (id.PlateOrCornerPlateId is { } plateId)
        {
            if (document.Module.Drawing.EndPlate(plateId) is not { } plate) yield break;
            for (var c = 0; c < 2; c++)
                if (id.Kind == ModuleItemKind.EndPlate || id.Point == c) yield return new PointTarget(PlateCorner(plate, c), ModuleItem.OfPlateCorner(plateId, c));
            yield break;
        }
        if (id.IsOutline || id.Kind == ModuleItemKind.Crossing) yield break;
        if (id.TrackElementId is { } trackId)
        {
            if (document.Module.Drawing.TrackElements.FirstOrDefault(e => e.Id == trackId) is not { } element) yield break;
            var trackPoints = ModuleTrackPlan.Points(element);
            for (var p = 0; p < trackPoints.Count; p++)
                if (id.Kind == ModuleItemKind.Track || id.Point == p) yield return new PointTarget(trackPoints[p], ModuleItem.OfTrackPoint(trackId, p));
            if (id.Kind == ModuleItemKind.Track)
                for (var p = 1; p < trackPoints.Count; p++) yield return new EdgeTarget(trackPoints[p - 1], trackPoints[p], id);
            yield break;
        }
        var joints = document.Module.Drawing.InternalJoints;
        if (id.Kind == ModuleItemKind.EndPlate || id.Joint >= joints.Count) yield break;
        var points = joints[id.Joint].Points;
        if (id.Kind == ModuleItemKind.JointPoint && id.Point < points.Count) yield return new PointTarget(points[id.Point], id);
        if (id.Kind == ModuleItemKind.Joint)
            for (var p = 0; p < points.Count; p++) yield return new PointTarget(points[p], ModuleItem.OfPoint(id.Joint, p));
    }

    /// <summary>
    /// The dividers' points, the tracks' points and lines, the end profiles' track positions, and the corners and straight
    /// edges of the module's outline.
    /// </summary>
    public IEnumerable<SnapTarget> AllSnapTargets(ModuleFileContent document)
    {
        foreach (var item in Items(document).Where(i => i.Kind is ModuleItemKind.JointPoint or ModuleItemKind.Track))
            foreach (var target in SnapTargetsOf(document, item)) yield return target;
        var drawing = document.Module.Drawing;
        foreach (var exit in drawing.Exits)
        {
            if (exit.EndProfileFrom(document.FindEndProfile) is not { } profile) continue;
            foreach (var position in ModuleGeometry.TrackPositions(exit, profile)) yield return new PointTarget(position.Position, ExitSource);
        }
        // The outline from its sides, so that a corner being dragged doesn't snap to itself or to the lines it moves.
        for (var side = 0; side < drawing.Sides.Count; side++)
        {
            var corners = ModuleOutline.Corners(drawing, side);
            var segments = drawing.Sides[side].Path.ToPath().Segments;
            var (fromPlate, toPlate) = (drawing.Sides[side].FromPlate, drawing.Sides[side].ToPlate);
            for (var c = 0; c < corners.Count; c++)
                yield return new PointTarget(corners[c], c > 0 && c < corners.Count - 1 ? ModuleItem.OfSideCorner(side, c)
                    : (c == 0 ? fromPlate : toPlate) is { } plateId ? new AtPlate(ModuleItem.OfSideCorner(side, c), plateId) : OutlineSource);
            for (var l = 0; l < segments.Count; l++)
            {
                if (segments[l] is not LineSegment line) continue;
                var lineItem = ModuleItem.OfSideLine(side, l);
                var plateId = l == 0 ? fromPlate : l == segments.Count - 1 ? toPlate : null;
                yield return new EdgeTarget(line.Start, line.End, plateId is { } id ? new AtPlate(lineItem, id) : lineItem);
            }
        }
        foreach (var plate in drawing.EndPlates) yield return new EdgeTarget(plate.LeftCorner, plate.RightCorner, new AtPlate(ModuleItem.OfPlate(plate.Id), plate.Id));
    }

    /// <summary>A point moves with itself and with its divider or track; a track's lines move with the track and its points.</summary>
    public bool MovesWith(SnapTarget target, IReadOnlySet<ModuleItem> dragged) => target.Source switch
    {
        AtPlate atPlate => dragged.Any(d => d.PlateOrCornerPlateId == atPlate.PlateId) || MovesWith(target with { Source = atPlate.Item }, dragged),
        ModuleItem { Kind: ModuleItemKind.EndPlateCorner } item => dragged.Contains(item) || dragged.Contains(ModuleItem.OfPlate(item.Joint)),
        ModuleItem { IsDivider: true } item => dragged.Contains(item) || dragged.Contains(ModuleItem.OfJoint(item.Joint)),
        ModuleItem { Kind: ModuleItemKind.TrackPoint } item => dragged.Contains(item) || dragged.Contains(ModuleItem.OfTrack(item.Joint)),
        ModuleItem { Kind: ModuleItemKind.Track } item => dragged.Contains(item) || dragged.Any(d => d.Kind == ModuleItemKind.TrackPoint && d.Joint == item.Joint),
        ModuleItem { Kind: ModuleItemKind.SideCorner } item => dragged.Contains(item),
        ModuleItem { Kind: ModuleItemKind.SideLine } item => dragged.Any(d => d.Kind == ModuleItemKind.SideCorner && d.Joint == item.Joint && (d.Point == item.Point || d.Point == item.Point + 1)),
        _ => false,
    };

    /// <summary>
    /// Moves the selected dividers and their points, the selected tracks and their points, the selected outline corners,
    /// and the selected end plates and their corners along the plates.
    /// </summary>
    public IEditCommand<ModuleFileContent> Move(IReadOnlyList<ModuleItem> ids, Vector offset)
    {
        var dividers = ModuleJoints.Move([.. ids.Where(i => i.IsDivider)], offset);
        var tracks = ModuleTrackPlan.Move([.. ids.Where(i => i.TrackElementId is not null)], offset);
        var outline = ModuleOutline.Move([.. ids.Where(i => i.IsOutline)], offset);
        var plates = ModuleOutline.MoveEndPlates([.. ids.Where(i => i.PlateOrCornerPlateId is not null)], offset);
        return new EditCommand<ModuleFileContent>("Move", content => plates.Apply(outline.Apply(tracks.Apply(dividers.Apply(content)))));
    }

    public static IEnumerable<ModuleItem> Items(ModuleFileContent document)
    {
        var joints = document.Module.Drawing.InternalJoints;
        for (var j = 0; j < joints.Count; j++)
        {
            yield return ModuleItem.OfJoint(j);
            for (var p = 0; p < joints[j].Points.Count; p++) yield return ModuleItem.OfPoint(j, p);
        }
        foreach (var plate in document.Module.Drawing.EndPlates)
        {
            yield return ModuleItem.OfPlate(plate.Id);
            yield return ModuleItem.OfPlateCorner(plate.Id, 0);
            yield return ModuleItem.OfPlateCorner(plate.Id, 1);
        }
        foreach (var track in document.Module.Drawing.TrackElements.Where(t => t is not BufferStop))
        {
            yield return ModuleItem.OfTrack(track.Id);
            for (var p = 0; p < ModuleTrackPlan.Points(track).Count; p++) yield return ModuleItem.OfTrackPoint(track.Id, p);
        }
        for (var c = 0; c < TrackCrossings.Of(document.Module.Drawing).Count; c++) yield return ModuleItem.OfCrossing(c);
        var drawing = document.Module.Drawing;
        for (var side = 0; side < drawing.Sides.Count; side++)
        {
            var corners = ModuleOutline.Corners(drawing, side);
            for (var c = 0; c < corners.Count; c++) yield return ModuleItem.OfSideCorner(side, c);
            for (var l = 0; l + 1 < corners.Count; l++) yield return ModuleItem.OfSideLine(side, l);
        }
    }

    /// <summary>The outline's movable corners on top, then its lines.</summary>
    private static bool TryHitOutline(ModuleDrawing drawing, Point point, double tolerance, out ModuleItem id)
    {
        for (var side = 0; side < drawing.Sides.Count; side++)
        {
            var corners = ModuleOutline.Corners(drawing, side);
            for (var c = 1; c < corners.Count - 1; c++)
                if (ModuleOutline.IsMovable(drawing, side, c) && point.DistanceTo(corners[c]) <= tolerance) return Found(ModuleItem.OfSideCorner(side, c), out id);
        }
        for (var side = 0; side < drawing.Sides.Count; side++)
        {
            var segments = drawing.Sides[side].Path.ToPath().Segments;
            for (var l = 0; l < segments.Count; l++)
                if (Measure.PointToPolyline(point, new SegmentPath([segments[l]]).Tessellate()) <= tolerance) return Found(ModuleItem.OfSideLine(side, l), out id);
        }
        id = default;
        return false;
    }

    /// <summary>Corner 0 (left) or 1 (right) of <paramref name="plate"/>.</summary>
    public static Point PlateCorner(ModuleEndPlate plate, int corner) => corner == 0 ? plate.LeftCorner : plate.RightCorner;

    /// <summary>The source of a snap target that moves with end plate <paramref name="PlateId"/>, and else as <paramref name="Item"/>.</summary>
    private sealed record AtPlate(ModuleItem Item, int PlateId);

    /// <summary>The source of the outline's snap targets, which nothing drags.</summary>
    private const string OutlineSource = "outline";

    /// <summary>The source of the end profiles' track positions, which nothing drags.</summary>
    private const string ExitSource = "exit";

    private static bool Found(ModuleItem item, out ModuleItem id)
    {
        id = item;
        return true;
    }
}
