using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LocalityDrawings;

/// <summary>
/// The handles that resize a selected obstacle, no-go zone or door, and what dragging them does:
/// <list type="bullet">
/// <item>a rectangle's corner keeps the opposite corner and the rectangle's rotation, so it stays a rectangle;</item>
/// <item>another polygon's corner moves on its own;</item>
/// <item>a round pillar's handle, on its edge, sets the diameter;</item>
/// <item>a door's handles at the ends of the opening set its width along the wall, and the one at the far edge of the
/// area kept free in front of it sets that depth.</item>
/// </list>
/// </summary>
public static class LocalityDrawingHandles
{
    /// <summary>The smallest width or depth a handle can make an item, mm.</summary>
    public const double MinimumSize = 50;

    private const int DoorDepthHandle = 2;

    /// <summary>The handles of <paramref name="owner"/> and where they are; none for items without handles.</summary>
    public static IReadOnlyList<(LocalityDrawingItem Handle, Point Position)> Of(LocalityDrawing locality, LocalityDrawingItem owner)
    {
        switch (owner.Kind)
        {
            case LocalityDrawingItemKind.Obstacle when owner.Index < locality.Obstacles.Count:
                var obstacle = locality.Obstacles[owner.Index];
                if (obstacle.TryGetCircle(out var center, out var diameter)) return [(LocalityDrawingItem.ObstacleHandle(owner.Index, 0), center + new Vector(diameter / 2, 0))];
                return Corners(obstacle.Area, part => LocalityDrawingItem.ObstacleHandle(owner.Index, part));
            case LocalityDrawingItemKind.NoGoZone when owner.Index < locality.NoGoZones.Count:
                return Corners(locality.NoGoZones[owner.Index].Area, part => LocalityDrawingItem.NoGoZoneHandle(owner.Index, part));
            case LocalityDrawingItemKind.Door when owner.Index < locality.Doors.Count:
                var door = locality.Doors[owner.Index];
                var (a, b) = DoorSymbols.Opening(door);
                return
                [
                    (LocalityDrawingItem.DoorHandle(owner.Index, 0), a),
                    (LocalityDrawingItem.DoorHandle(owner.Index, 1), b),
                    (LocalityDrawingItem.DoorHandle(owner.Index, DoorDepthHandle), door.Position.Advanced(door.KeepFreeDepth).Position),
                ];
            default:
                return [];
        }
    }

    /// <summary>Where <paramref name="handle"/> is; null if it doesn't exist (any more).</summary>
    public static Point? PositionOf(LocalityDrawing locality, LocalityDrawingItem handle)
    {
        foreach (var (item, position) in Of(locality, handle.Owner))
            if (item == handle) return position;
        return null;
    }

    /// <summary>True if <paramref name="item"/> exists in <paramref name="locality"/>: for a handle, its item and the handle.</summary>
    public static bool Exists(LocalityDrawing locality, LocalityDrawingItem item) =>
        item.IsHandle ? PositionOf(locality, item) is not null : LocalityDrawingScene.Items(locality).Contains(item);

    /// <summary>
    /// A copy of the locality with <paramref name="handle"/> dragged to <paramref name="point"/>; the locality itself if that
    /// would make its item too small.
    /// </summary>
    public static LocalityDrawing Drag(LocalityDrawing locality, LocalityDrawingItem handle, Point point)
    {
        ArgumentNullException.ThrowIfNull(locality);
        var dragged = locality.Copy();
        return DragIn(dragged, handle, point) ? dragged : locality;
    }

    /// <summary>
    /// Drags <paramref name="handle"/> to <paramref name="point"/> in <paramref name="locality"/> itself, which the caller
    /// has copied; false, and nothing changed, if that would make its item too small.
    /// </summary>
    internal static bool DragIn(LocalityDrawing locality, LocalityDrawingItem handle, Point point)
    {
        switch (handle.Kind)
        {
            case LocalityDrawingItemKind.ObstacleHandle when handle.Index < locality.Obstacles.Count:
                var obstacle = locality.Obstacles[handle.Index];
                var area = obstacle.TryGetCircle(out var center, out _)
                    ? (2 * point.DistanceTo(center) >= MinimumSize ? PathDrawing.Circle(center, 2 * point.DistanceTo(center)) : null)
                    : DragCorner(obstacle.Area, handle.Part, point);
                if (area is null) return false;
                obstacle.Area = area;
                return true;
            case LocalityDrawingItemKind.NoGoZoneHandle when handle.Index < locality.NoGoZones.Count:
                var zone = locality.NoGoZones[handle.Index];
                if (DragCorner(zone.Area, handle.Part, point) is not { } zoneArea) return false;
                zone.Area = zoneArea;
                return true;
            case LocalityDrawingItemKind.DoorHandle when handle.Index < locality.Doors.Count:
                return DragDoor(locality, handle, point);
            default:
                return false;
        }
    }

    /// <summary>
    /// Moves corner <paramref name="corner"/> of a closed area to <paramref name="point"/>. A rectangle keeps its
    /// opposite corner and its rotation; null if it would be narrower than <see cref="MinimumSize"/>.
    /// </summary>
    private static PathDrawing? DragCorner(PathDrawing area, int corner, Point point)
    {
        var corners = PathCorners.From(area);
        if (corner >= corners.Corners.Count) return null;
        if (!corners.TryGetRectangle(out _, out _, out _, out var rotation)) return corners.WithCorner(corner, point).ToDrawing();
        var opposite = corners.Corners[(corner + 2) % 4];
        var along = Vector.FromAngle(rotation);
        var across = along.LeftNormal;
        var diagonal = point - opposite;
        double width = diagonal.Dot(along), depth = diagonal.Dot(across);
        if (Math.Abs(width) < MinimumSize || Math.Abs(depth) < MinimumSize) return null;
        return PathDrawing.Rectangle(opposite + diagonal / 2, Math.Abs(width), Math.Abs(depth), rotation);
    }

    /// <summary>
    /// Moves an end of a door's opening along its wall, keeping the other end, or sets the depth kept free in front of
    /// it from the far edge's handle.
    /// </summary>
    private static bool DragDoor(LocalityDrawing locality, LocalityDrawingItem handle, Point point)
    {
        var door = locality.Doors[handle.Index];
        if (handle.Part == DoorDepthHandle)
        {
            var depth = (point - door.Position.Position).Dot(door.Position.Forward);
            if (depth < MinimumSize) return false;
            door.KeepFreeDepth = depth;
            return true;
        }
        var (wall, _) = locality.WallPositionOf(door.Position.Position);
        var segment = locality.Wall(wall);
        var (a, b) = DoorSymbols.Opening(door);
        var kept = segment.ClosestDistance(handle.Part == 0 ? b : a);
        var dragged = segment.ClosestDistance(point);
        var width = Math.Abs(dragged - kept);
        if (width < MinimumSize) return false;
        door.Width = width;
        door.Position = locality.PoseOnWall(wall, (dragged + kept) / 2);
        return true;
    }

    private static List<(LocalityDrawingItem, Point)> Corners(PathDrawing area, Func<int, LocalityDrawingItem> handle) =>
        [.. PathCorners.From(area).Corners.Select((corner, i) => (handle(i), corner))];
}
