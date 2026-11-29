using Tellurian.Trains.Drawing.Editing.Spatial;
using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Drawing.Editing.Tools;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LocalityDrawings;

/// <summary>
/// What the select and move tool needs for a locality (Phase 8): hit testing with the small items on top (corners,
/// doors, obstacles, no-go zones, then walls), snap targets and moves. A wall's snap targets move with the wall
/// and with its two corners, so dragging a corner doesn't snap it to its own walls.
/// </summary>
public sealed class LocalityDrawingScene : ISelectableScene<LocalityDrawing, LocalityDrawingItem>
{
    public const double IndexCellSize = 1000;

    /// <summary>The items whose handles can be grabbed: the items of the current selection (<see cref="ShowHandlesFor"/>).</summary>
    public IReadOnlySet<LocalityDrawingItem> HandleOwners { get; private set; } = new HashSet<LocalityDrawingItem>();

    /// <summary>Makes the handles of the selected items, or of the items of selected handles, grabbable.</summary>
    public void ShowHandlesFor(IEnumerable<LocalityDrawingItem> selection) => HandleOwners = selection.Select(i => i.Owner).ToHashSet();

    public bool TryHitTest(LocalityDrawing document, Point point, double tolerance, out LocalityDrawingItem id)
    {
        // The handles of selected items are on top of everything.
        foreach (var owner in HandleOwners)
            foreach (var (handle, position) in LocalityDrawingHandles.Of(document, owner))
                if (point.DistanceTo(position) <= tolerance) return Found(handle, out id);
        var corners = PathCorners.From(document.Outline);
        for (var i = corners.Corners.Count - 1; i >= 0; i--)
            if (point.DistanceTo(corners.Corners[i]) <= tolerance) return Found(LocalityDrawingItem.Corner(i), out id);
        for (var i = document.Doors.Count - 1; i >= 0; i--)
        {
            var (a, b) = DoorSymbols.Opening(document.Doors[i]);
            if (Measure.PointToSegment(point, a, b) <= tolerance || document.Doors[i].KeepFreeZone().Tessellate().Contains(point)) return Found(LocalityDrawingItem.Door(i), out id);
        }
        for (var i = document.Obstacles.Count - 1; i >= 0; i--)
            if (IsOnOrInside(document.Obstacles[i].Area, point, tolerance)) return Found(LocalityDrawingItem.Obstacle(i), out id);
        for (var i = document.NoGoZones.Count - 1; i >= 0; i--)
            if (IsOnOrInside(document.NoGoZones[i].Area, point, tolerance)) return Found(LocalityDrawingItem.NoGoZone(i), out id);
        var walls = document.Outline.ToPath().Segments;
        for (var i = walls.Count - 1; i >= 0; i--)
            if (walls[i].PointAt(walls[i].ClosestDistance(point)).DistanceTo(point) <= tolerance) return Found(LocalityDrawingItem.Wall(i), out id);
        id = default;
        return false;
    }

    public BoundingBox BoundsOf(LocalityDrawing document, LocalityDrawingItem id)
    {
        switch (id.Kind)
        {
            case LocalityDrawingItemKind.Corner when PathCorners.From(document.Outline).Corners is var corners && id.Index < corners.Count:
                return new(corners[id.Index], corners[id.Index]);
            case LocalityDrawingItemKind.Wall when id.Index < document.WallCount:
                return document.Wall(id.Index).Bounds;
            case LocalityDrawingItemKind.Obstacle when id.Index < document.Obstacles.Count:
                return document.Obstacles[id.Index].Area.ToPath().Bounds;
            case LocalityDrawingItemKind.Door when id.Index < document.Doors.Count:
                return document.Doors[id.Index].KeepFreeZone().ToPath().Bounds;
            case LocalityDrawingItemKind.NoGoZone when id.Index < document.NoGoZones.Count:
                return document.NoGoZones[id.Index].Area.ToPath().Bounds;
            case LocalityDrawingItemKind.ObstacleHandle or LocalityDrawingItemKind.NoGoZoneHandle or LocalityDrawingItemKind.DoorHandle when LocalityDrawingHandles.PositionOf(document, id) is { } handle:
                return new(handle, handle);
            default:
                return BoundingBox.Empty;
        }
    }

    public SpatialIndex<LocalityDrawingItem> Index(LocalityDrawing document)
    {
        var index = new SpatialIndex<LocalityDrawingItem>(IndexCellSize);
        foreach (var item in Items(document))
        {
            var bounds = BoundsOf(document, item);
            if (!bounds.IsEmpty) index.Set(item, bounds);
        }
        return index;
    }

    public IEnumerable<SnapTarget> SnapTargetsOf(LocalityDrawing document, LocalityDrawingItem id)
    {
        switch (id.Kind)
        {
            case LocalityDrawingItemKind.Corner when PathCorners.From(document.Outline).Corners is var corners && id.Index < corners.Count:
                yield return new PointTarget(corners[id.Index], id);
                break;
            case LocalityDrawingItemKind.Wall when id.Index < document.WallCount && document.Wall(id.Index) is LineSegment wall:
                yield return new EdgeTarget(wall.Start, wall.End, new WallSource(id.Index, (id.Index + 1) % document.WallCount));
                break;
            case LocalityDrawingItemKind.Obstacle when id.Index < document.Obstacles.Count:
                var obstacle = document.Obstacles[id.Index];
                if (obstacle.TryGetCircle(out var center, out _)) yield return new PointTarget(center, id);
                foreach (var target in PathTargets(obstacle.Area, id)) yield return target;
                break;
            case LocalityDrawingItemKind.Door when id.Index < document.Doors.Count:
                var door = document.Doors[id.Index];
                var (a, b) = DoorSymbols.Opening(door);
                yield return new PointTarget(door.Position.Position, id);
                yield return new PointTarget(a, id);
                yield return new PointTarget(b, id);
                break;
            case LocalityDrawingItemKind.NoGoZone when id.Index < document.NoGoZones.Count:
                foreach (var target in PathTargets(document.NoGoZones[id.Index].Area, id)) yield return target;
                break;
            case LocalityDrawingItemKind.ObstacleHandle or LocalityDrawingItemKind.NoGoZoneHandle or LocalityDrawingItemKind.DoorHandle when LocalityDrawingHandles.PositionOf(document, id) is { } handle:
                yield return new PointTarget(handle, id);
                break;
        }
    }

    /// <summary>Every snap target of the locality.</summary>
    public IEnumerable<SnapTarget> AllSnapTargets(LocalityDrawing document) =>
        Items(document).SelectMany(item => SnapTargetsOf(document, item));

    /// <summary>A wall moves with itself and with its two corners; everything else only with itself.</summary>
    public bool MovesWith(SnapTarget target, IReadOnlySet<LocalityDrawingItem> dragged) => target.Source switch
    {
        WallSource wall => dragged.Contains(LocalityDrawingItem.Wall(wall.Wall)) || dragged.Contains(LocalityDrawingItem.Corner(wall.Wall)) || dragged.Contains(LocalityDrawingItem.Corner(wall.EndCorner)),
        // A dragged handle reshapes its item, so the item's own targets move too.
        LocalityDrawingItem item => dragged.Contains(item) || dragged.Any(d => d.IsHandle && d.Owner == item),
        _ => false,
    };

    public IEditCommand<LocalityDrawing> Move(IReadOnlyList<LocalityDrawingItem> ids, Vector offset) => LocalityDrawingCommands.Move(ids, offset);

    public static IEnumerable<LocalityDrawingItem> Items(LocalityDrawing document)
    {
        var corners = PathCorners.From(document.Outline);
        for (var i = 0; i < corners.Corners.Count; i++) yield return LocalityDrawingItem.Corner(i);
        for (var i = 0; i < corners.StepCount; i++) yield return LocalityDrawingItem.Wall(i);
        for (var i = 0; i < document.Obstacles.Count; i++) yield return LocalityDrawingItem.Obstacle(i);
        for (var i = 0; i < document.Doors.Count; i++) yield return LocalityDrawingItem.Door(i);
        for (var i = 0; i < document.NoGoZones.Count; i++) yield return LocalityDrawingItem.NoGoZone(i);
    }

    /// <summary>
    /// The dimensions that place door <paramref name="index"/> in its wall: from the wall's starting corner to the
    /// nearer edge of the opening, and from the other edge to the wall's ending corner, measured along the wall and
    /// drawn <paramref name="offset"/> into the locality. None for a door in a curved wall, where a straight dimension
    /// wouldn't show the distance along the wall.
    /// </summary>
    public static IReadOnlyList<Dimension> DoorDimensions(LocalityDrawing locality, int index, double offset)
    {
        if (index < 0 || index >= locality.Doors.Count) return [];
        var door = locality.Doors[index];
        var (wall, distance) = locality.WallPositionOf(door.Position.Position);
        if (locality.Wall(wall) is not LineSegment segment) return [];
        var inside = locality.Outline.Tessellate().IsCounterClockwise ? offset : -offset;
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

    private static IEnumerable<SnapTarget> PathTargets(PathDrawing drawing, LocalityDrawingItem id)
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

    private static bool Found(LocalityDrawingItem item, out LocalityDrawingItem id)
    {
        id = item;
        return true;
    }
}
