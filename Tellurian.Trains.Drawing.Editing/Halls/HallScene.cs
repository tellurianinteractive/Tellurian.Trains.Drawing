using Tellurian.Trains.Drawing.Editing.Spatial;
using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Drawing.Editing.Tools;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Halls;

/// <summary>
/// What the select and move tool needs for a hall (Phase 8): hit testing with the small items on top (corners,
/// doors, obstacles, no-go zones, then walls), snap targets and moves. A wall's snap targets move with the wall
/// and with its two corners, so dragging a corner doesn't snap it to its own walls.
/// </summary>
public sealed class HallScene : ISelectableScene<Hall, HallItem>
{
    public const double IndexCellSize = 1000;

    /// <summary>The items whose handles can be grabbed: the items of the current selection (<see cref="ShowHandlesFor"/>).</summary>
    public IReadOnlySet<HallItem> HandleOwners { get; private set; } = new HashSet<HallItem>();

    /// <summary>Makes the handles of the selected items, or of the items of selected handles, grabbable.</summary>
    public void ShowHandlesFor(IEnumerable<HallItem> selection) => HandleOwners = selection.Select(i => i.Owner).ToHashSet();

    public bool TryHitTest(Hall document, Point point, double tolerance, out HallItem id)
    {
        // The handles of selected items are on top of everything.
        foreach (var owner in HandleOwners)
            foreach (var (handle, position) in HallHandles.Of(document, owner))
                if (point.DistanceTo(position) <= tolerance) return Found(handle, out id);
        var corners = PathCorners.From(document.Outline);
        for (var i = corners.Corners.Count - 1; i >= 0; i--)
            if (point.DistanceTo(corners.Corners[i]) <= tolerance) return Found(HallItem.Corner(i), out id);
        for (var i = document.Doors.Count - 1; i >= 0; i--)
        {
            var (a, b) = DoorSymbols.Opening(document.Doors[i]);
            if (Measure.PointToSegment(point, a, b) <= tolerance || document.Doors[i].KeepFreeZone().Tessellate().Contains(point)) return Found(HallItem.Door(i), out id);
        }
        for (var i = document.Obstacles.Count - 1; i >= 0; i--)
            if (IsOnOrInside(document.Obstacles[i].Area, point, tolerance)) return Found(HallItem.Obstacle(i), out id);
        for (var i = document.NoGoZones.Count - 1; i >= 0; i--)
            if (IsOnOrInside(document.NoGoZones[i].Area, point, tolerance)) return Found(HallItem.NoGoZone(i), out id);
        var walls = document.Outline.ToPath().Segments;
        for (var i = walls.Count - 1; i >= 0; i--)
            if (walls[i].PointAt(walls[i].ClosestDistance(point)).DistanceTo(point) <= tolerance) return Found(HallItem.Wall(i), out id);
        id = default;
        return false;
    }

    public BoundingBox BoundsOf(Hall document, HallItem id)
    {
        switch (id.Kind)
        {
            case HallItemKind.Corner when PathCorners.From(document.Outline).Corners is var corners && id.Index < corners.Count:
                return new(corners[id.Index], corners[id.Index]);
            case HallItemKind.Wall when id.Index < document.WallCount:
                return document.Wall(id.Index).Bounds;
            case HallItemKind.Obstacle when id.Index < document.Obstacles.Count:
                return document.Obstacles[id.Index].Area.ToPath().Bounds;
            case HallItemKind.Door when id.Index < document.Doors.Count:
                return document.Doors[id.Index].KeepFreeZone().ToPath().Bounds;
            case HallItemKind.NoGoZone when id.Index < document.NoGoZones.Count:
                return document.NoGoZones[id.Index].Area.ToPath().Bounds;
            case HallItemKind.ObstacleHandle or HallItemKind.NoGoZoneHandle or HallItemKind.DoorHandle when HallHandles.PositionOf(document, id) is { } handle:
                return new(handle, handle);
            default:
                return BoundingBox.Empty;
        }
    }

    public SpatialIndex<HallItem> Index(Hall document)
    {
        var index = new SpatialIndex<HallItem>(IndexCellSize);
        foreach (var item in Items(document))
        {
            var bounds = BoundsOf(document, item);
            if (!bounds.IsEmpty) index.Set(item, bounds);
        }
        return index;
    }

    public IEnumerable<SnapTarget> SnapTargetsOf(Hall document, HallItem id)
    {
        switch (id.Kind)
        {
            case HallItemKind.Corner when PathCorners.From(document.Outline).Corners is var corners && id.Index < corners.Count:
                yield return new PointTarget(corners[id.Index], id);
                break;
            case HallItemKind.Wall when id.Index < document.WallCount && document.Wall(id.Index) is LineSegment wall:
                yield return new EdgeTarget(wall.Start, wall.End, new WallSource(id.Index, (id.Index + 1) % document.WallCount));
                break;
            case HallItemKind.Obstacle when id.Index < document.Obstacles.Count:
                var obstacle = document.Obstacles[id.Index];
                if (obstacle.TryGetCircle(out var center, out _)) yield return new PointTarget(center, id);
                foreach (var target in PathTargets(obstacle.Area, id)) yield return target;
                break;
            case HallItemKind.Door when id.Index < document.Doors.Count:
                var door = document.Doors[id.Index];
                var (a, b) = DoorSymbols.Opening(door);
                yield return new PointTarget(door.Position.Position, id);
                yield return new PointTarget(a, id);
                yield return new PointTarget(b, id);
                break;
            case HallItemKind.NoGoZone when id.Index < document.NoGoZones.Count:
                foreach (var target in PathTargets(document.NoGoZones[id.Index].Area, id)) yield return target;
                break;
            case HallItemKind.ObstacleHandle or HallItemKind.NoGoZoneHandle or HallItemKind.DoorHandle when HallHandles.PositionOf(document, id) is { } handle:
                yield return new PointTarget(handle, id);
                break;
        }
    }

    /// <summary>Every snap target of the hall.</summary>
    public IEnumerable<SnapTarget> AllSnapTargets(Hall document) =>
        Items(document).SelectMany(item => SnapTargetsOf(document, item));

    /// <summary>A wall moves with itself and with its two corners; everything else only with itself.</summary>
    public bool MovesWith(SnapTarget target, IReadOnlySet<HallItem> dragged) => target.Source switch
    {
        WallSource wall => dragged.Contains(HallItem.Wall(wall.Wall)) || dragged.Contains(HallItem.Corner(wall.Wall)) || dragged.Contains(HallItem.Corner(wall.EndCorner)),
        // A dragged handle reshapes its item, so the item's own targets move too.
        HallItem item => dragged.Contains(item) || dragged.Any(d => d.IsHandle && d.Owner == item),
        _ => false,
    };

    public IEditCommand<Hall> Move(IReadOnlyList<HallItem> ids, Vector offset) => HallCommands.Move(ids, offset);

    public static IEnumerable<HallItem> Items(Hall document)
    {
        var corners = PathCorners.From(document.Outline);
        for (var i = 0; i < corners.Corners.Count; i++) yield return HallItem.Corner(i);
        for (var i = 0; i < corners.StepCount; i++) yield return HallItem.Wall(i);
        for (var i = 0; i < document.Obstacles.Count; i++) yield return HallItem.Obstacle(i);
        for (var i = 0; i < document.Doors.Count; i++) yield return HallItem.Door(i);
        for (var i = 0; i < document.NoGoZones.Count; i++) yield return HallItem.NoGoZone(i);
    }

    /// <summary>
    /// The dimensions that place door <paramref name="index"/> in its wall: from the wall's starting corner to the
    /// nearer edge of the opening, and from the other edge to the wall's ending corner, measured along the wall and
    /// drawn <paramref name="offset"/> into the hall. None for a door in a curved wall, where a straight dimension
    /// wouldn't show the distance along the wall.
    /// </summary>
    public static IReadOnlyList<Dimension> DoorDimensions(Hall hall, int index, double offset)
    {
        if (index < 0 || index >= hall.Doors.Count) return [];
        var door = hall.Doors[index];
        var (wall, distance) = hall.WallPositionOf(door.Position.Position);
        if (hall.Wall(wall) is not LineSegment segment) return [];
        var inside = hall.Outline.Tessellate().IsCounterClockwise ? offset : -offset;
        var near = segment.PointAt(Math.Max(0, distance - door.Width / 2));
        var far = segment.PointAt(Math.Min(segment.Length, distance + door.Width / 2));
        return
        [
            new() { Start = segment.Start, End = near, Kind = DimensionKind.Aligned, Offset = inside },
            new() { Start = far, End = segment.End, Kind = DimensionKind.Aligned, Offset = inside },
        ];
    }


    private static bool IsOnOrInside(PathDrawing area, Point point, double tolerance)
    {
        var polyline = area.Tessellate();
        return polyline.Contains(point) || Measure.PointToPolyline(point, polyline) <= tolerance;
    }

    private static IEnumerable<SnapTarget> PathTargets(PathDrawing drawing, HallItem id)
    {
        var path = drawing.ToPath();
        foreach (var segment in path.Segments)
        {
            if (segment is LineSegment line)
            {
                yield return new PointTarget(line.Start, id);
                yield return new EdgeTarget(line.Start, line.End, id);
            }
        }
    }

    /// <summary>The source of a wall's snap target: the wall and the corner where it ends (it starts at the corner with its own index).</summary>
    private sealed record WallSource(int Wall, int EndCorner);

    private static bool Found(HallItem item, out HallItem id)
    {
        id = item;
        return true;
    }
}
