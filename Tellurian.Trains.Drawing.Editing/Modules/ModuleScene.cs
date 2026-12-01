using Tellurian.Trains.Drawing.Editing.Spatial;
using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Drawing.Editing.Tools;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// What the select and move tool needs for the module editor's section dividers (Phase 6), tracks drawn as polylines
/// (Phase 7) and end plates: divider points on top, then track points, then the dividers' lines, then the tracks, then the
/// drawn end plates; snap targets on those points, on the tracks' lines, on the end profiles' track positions and on the
/// module's outline; and moves. An item's points move with it, so dragging doesn't snap it to itself. End plates are
/// selected to give them end profiles; they aren't moved.
/// </summary>
public sealed class ModuleScene : ISelectableScene<ModuleFileContent, ModuleItem>
{
    public const double IndexCellSize = 500;

    public bool TryHitTest(ModuleFileContent document, Point point, double tolerance, out ModuleItem id)
    {
        var joints = document.Module.Drawing.InternalJoints;
        for (var j = joints.Count - 1; j >= 0; j--)
        {
            var points = joints[j].Points;
            for (var p = points.Count - 1; p >= 0; p--)
                if (point.DistanceTo(points[p]) <= tolerance) return Found(ModuleItem.OfPoint(j, p), out id);
        }
        var tracks = document.Module.Drawing.TrackElements;
        for (var t = tracks.Count - 1; t >= 0; t--)
        {
            var points = ModuleTrackPlan.Points(tracks[t]);
            for (var p = points.Count - 1; p >= 0; p--)
                if (point.DistanceTo(points[p]) <= tolerance) return Found(ModuleItem.OfTrackPoint(tracks[t].Id, p), out id);
        }
        for (var j = joints.Count - 1; j >= 0; j--)
            if (Measure.PointToPolyline(point, new Polyline(joints[j].Points, isClosed: false)) <= tolerance) return Found(ModuleItem.OfJoint(j), out id);
        for (var t = tracks.Count - 1; t >= 0; t--)
            if (tracks[t] is not BufferStop && tracks[t].Routes().Any(r => Measure.PointToPolyline(point, r.Tessellate()) <= tolerance)) return Found(ModuleItem.OfTrack(tracks[t].Id), out id);
        foreach (var plate in document.Module.Drawing.EndPlates)
            if (Measure.PointToPolyline(point, new Polyline([plate.LeftCorner, plate.RightCorner], isClosed: false)) <= tolerance) return Found(ModuleItem.OfPlate(plate.Id), out id);
        id = default;
        return false;
    }

    public BoundingBox BoundsOf(ModuleFileContent document, ModuleItem id)
    {
        if (id.PlateId is { } plateId)
            return document.Module.Drawing.EndPlate(plateId) is { } plate ? BoundingBox.FromPoints([plate.LeftCorner, plate.RightCorner]) : BoundingBox.Empty;
        if (id.TrackElementId is { } trackId)
        {
            if (document.Module.Drawing.TrackElements.FirstOrDefault(e => e.Id == trackId) is not { } element) return BoundingBox.Empty;
            if (id.Kind == ModuleItemKind.Track) return element.Routes().Aggregate(BoundingBox.Empty, (box, r) => box.Union(r.Bounds));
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
        foreach (var item in Items(document))
        {
            var bounds = BoundsOf(document, item);
            if (!bounds.IsEmpty) index.Set(item, bounds);
        }
        return index;
    }

    public IEnumerable<SnapTarget> SnapTargetsOf(ModuleFileContent document, ModuleItem id)
    {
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
            if (document.FindEndProfile(exit.EndProfile.Id) is not { } profile) continue;
            foreach (var position in ModuleGeometry.TrackPositions(exit, profile)) yield return new PointTarget(position.Position, ExitSource);
        }
        if (ModuleJoints.Outline(document) is not { } outline) yield break;
        foreach (var segment in outline.Segments)
        {
            yield return new PointTarget(segment.Start, OutlineSource);
            if (segment is LineSegment line) yield return new EdgeTarget(line.Start, line.End, OutlineSource);
        }
    }

    /// <summary>A point moves with itself and with its divider or track; a track's lines move with the track and its points.</summary>
    public bool MovesWith(SnapTarget target, IReadOnlySet<ModuleItem> dragged) => target.Source switch
    {
        ModuleItem { IsDivider: true } item => dragged.Contains(item) || dragged.Contains(ModuleItem.OfJoint(item.Joint)),
        ModuleItem { Kind: ModuleItemKind.TrackPoint } item => dragged.Contains(item) || dragged.Contains(ModuleItem.OfTrack(item.Joint)),
        ModuleItem { Kind: ModuleItemKind.Track } item => dragged.Contains(item) || dragged.Any(d => d.Kind == ModuleItemKind.TrackPoint && d.Joint == item.Joint),
        _ => false,
    };

    /// <summary>Moves the selected dividers and their points, and the selected tracks and their points.</summary>
    public IEditCommand<ModuleFileContent> Move(IReadOnlyList<ModuleItem> ids, Vector offset)
    {
        var dividers = ModuleJoints.Move([.. ids.Where(i => i.IsDivider)], offset);
        var tracks = ModuleTrackPlan.Move([.. ids.Where(i => i.TrackElementId is not null)], offset);
        return new EditCommand<ModuleFileContent>("Move", content => tracks.Apply(dividers.Apply(content)));
    }

    public static IEnumerable<ModuleItem> Items(ModuleFileContent document)
    {
        var joints = document.Module.Drawing.InternalJoints;
        for (var j = 0; j < joints.Count; j++)
        {
            yield return ModuleItem.OfJoint(j);
            for (var p = 0; p < joints[j].Points.Count; p++) yield return ModuleItem.OfPoint(j, p);
        }
        foreach (var plate in document.Module.Drawing.EndPlates) yield return ModuleItem.OfPlate(plate.Id);
        foreach (var track in document.Module.Drawing.TrackElements.Where(t => t is not BufferStop))
        {
            yield return ModuleItem.OfTrack(track.Id);
            for (var p = 0; p < ModuleTrackPlan.Points(track).Count; p++) yield return ModuleItem.OfTrackPoint(track.Id, p);
        }
    }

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
