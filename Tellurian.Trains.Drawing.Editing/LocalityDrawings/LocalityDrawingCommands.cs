using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LocalityDrawings;

/// <summary>
/// The commands of the locality drawing editor (Phase 8, HA-1…HA-3); each is one undoable change, made to a copy of the locality
/// (<c>With</c>), so the earlier state is kept for undo. Whenever the walls change, doors move to the closest point on
/// the new walls, so a door is always in a wall.
/// </summary>
public static class LocalityDrawingCommands
{
    public const double DefaultPillarDiameter = 400;
    public const double DefaultPillarSide = 400;
    public const double DefaultDoorWidth = 1000;

    /// <summary>The size of furniture and no-go zones added to be measured rather than drawn, mm.</summary>
    public const double DefaultAreaWidth = 2000;
    public const double DefaultAreaDepth = 1000;

    public const double DefaultEmergencyExitWidth = 1200;

    /// <summary>Replaces the walls, e.g. with a newly drawn outline; refused unless the path is closed.</summary>
    public static IEditCommand<LocalityDrawing> SetOutline(PathDrawing outline) =>
        new EditCommand<LocalityDrawing>("Draw walls", locality => outline.IsClosed && outline.Steps.Count >= 3 ? locality.With(h => h.SetOutline(outline)) : locality);

    /// <summary>Makes the walls a rectangle of <paramref name="width"/> × <paramref name="depth"/> at the current lower left corner.</summary>
    public static IEditCommand<LocalityDrawing> SetRectangle(double width, double depth) =>
        new EditCommand<LocalityDrawing>("Change locality size", locality =>
        {
            if (width <= 0 || depth <= 0) return locality;
            var corner = locality.Outline.ToPath().Bounds.Min;
            return locality.With(h => h.SetOutline(PathDrawing.Rectangle(width, depth, new Transform(Angle.Zero, corner.AsVector))));
        });

    public static IEditCommand<LocalityDrawing> SetCorner(int index, Point point) =>
        ChangeCorners("Move corner", corners => index < corners.Corners.Count ? corners.WithCorner(index, point) : null);

    /// <summary>Adds a corner in the middle of wall <paramref name="wall"/>.</summary>
    public static IEditCommand<LocalityDrawing> InsertCorner(int wall) =>
        ChangeCorners("Add corner", corners => wall < corners.StepCount ? corners.WithCornerInserted(wall) : null);

    /// <summary>Makes wall <paramref name="wall"/> an arc of <paramref name="sweep"/> degrees, or straight with 0.</summary>
    public static IEditCommand<LocalityDrawing> SetWallSweep(int wall, double sweep) =>
        ChangeCorners("Change wall", corners => wall < corners.StepCount && Math.Abs(sweep) < 360 ? corners.WithSweep(wall, sweep) : null);

    /// <summary>Sets the length of a straight wall by moving the corner where it ends.</summary>
    public static IEditCommand<LocalityDrawing> SetWallLength(int wall, double length) =>
        ChangeCorners("Change wall length", corners => wall < corners.StepCount ? corners.WithLength(wall, length) : null);

    /// <summary>
    /// Moves items: corners and walls reshape the walls (a wall moves both its corners), obstacles and no-go zones
    /// move, doors slide to the closest point on the walls, and handles resize their items (<see cref="LocalityDrawingHandles"/>).
    /// </summary>
    public static IEditCommand<LocalityDrawing> Move(IReadOnlyList<LocalityDrawingItem> ids, Vector offset) =>
        new EditCommand<LocalityDrawing>("Move", locality => locality.With(moved =>
        {
            var corners = PathCorners.From(moved.Outline);
            var movedCorners = ids.Where(i => i.Kind == LocalityDrawingItemKind.Corner && i.Index < corners.Corners.Count).Select(i => i.Index)
                .Concat(ids.Where(i => i.Kind == LocalityDrawingItemKind.Wall && i.Index < corners.StepCount).SelectMany(i => new[] { i.Index, corners.EndOf(i.Index) }))
                .ToList();
            if (movedCorners.Count > 0) moved.SetOutline(corners.WithCornersMoved(movedCorners, offset).ToDrawing());
            foreach (var obstacle in Selected(moved.Obstacles, LocalityDrawingItemKind.Obstacle, ids)) obstacle.Area = Moved(obstacle.Area, offset);
            foreach (var zone in Selected(moved.NoGoZones, LocalityDrawingItemKind.NoGoZone, ids)) zone.Area = Moved(zone.Area, offset);
            foreach (var door in Selected(moved.Doors, LocalityDrawingItemKind.Door, ids)) door.Position = moved.PoseOnWall(door.Position.Position + offset);
            foreach (var handle in ids.Where(i => i.IsHandle))
                if (LocalityDrawingHandles.PositionOf(moved, handle) is { } position) LocalityDrawingHandles.DragIn(moved, handle, position + offset);
        }));

    /// <summary>
    /// Deletes obstacles, doors, no-go zones and corners; a handle deletes its item. The walls keep at least three
    /// corners. Walls aren't deleted.
    /// </summary>
    public static IEditCommand<LocalityDrawing> Delete(IReadOnlyList<LocalityDrawingItem> items) =>
        new EditCommand<LocalityDrawing>("Delete", locality => locality.With(deleted =>
        {
            var ids = items.Select(i => i.Owner).Distinct().ToList();
            deleted.Obstacles = Keep(deleted.Obstacles, LocalityDrawingItemKind.Obstacle, ids);
            deleted.Doors = Keep(deleted.Doors, LocalityDrawingItemKind.Door, ids);
            deleted.NoGoZones = Keep(deleted.NoGoZones, LocalityDrawingItemKind.NoGoZone, ids);
            var corners = PathCorners.From(deleted.Outline);
            var changed = corners;
            // From the last corner backwards, so the indexes of the remaining ones stay valid.
            foreach (var index in ids.Where(i => i.Kind == LocalityDrawingItemKind.Corner).Select(i => i.Index).Distinct().OrderDescending())
                if (changed.WithoutCorner(index) is { } without) changed = without;
            if (!ReferenceEquals(changed, corners)) deleted.SetOutline(changed.ToDrawing());
        }));

    public static IEditCommand<LocalityDrawing> AddRoundPillar(Point center, double diameter = DefaultPillarDiameter) =>
        new EditCommand<LocalityDrawing>("Add pillar", locality => locality.With(h => h.Add(Obstacle.RoundPillar(center, diameter))));

    public static IEditCommand<LocalityDrawing> AddRectangularPillar(Point center, double width = DefaultPillarSide, double depth = DefaultPillarSide) =>
        new EditCommand<LocalityDrawing>("Add pillar", locality => locality.With(h => h.Add(Obstacle.RectangularPillar(center, width, depth))));

    /// <summary>Adds fixed furniture with the drawn closed outline.</summary>
    public static IEditCommand<LocalityDrawing> AddFurniture(PathDrawing area) =>
        new EditCommand<LocalityDrawing>("Add furniture", locality => area.IsClosed ? locality.With(h => h.Add(new Obstacle { Kind = ObstacleKind.Furniture, Area = area })) : locality);

    public static IEditCommand<LocalityDrawing> AddNoGoZone(PathDrawing area, string reason) =>
        new EditCommand<LocalityDrawing>("Add no-go zone", locality => area.IsClosed ? locality.With(h => h.Add(new NoGoZone { Area = area, Reason = reason })) : locality);

    /// <summary>Replaces the area of an obstacle or no-go zone, e.g. with one of typed measures (<see cref="AreaMeasures"/>); any other item is left as it is.</summary>
    public static IEditCommand<LocalityDrawing> SetArea(LocalityDrawingItem item, PathDrawing area) =>
        new EditCommand<LocalityDrawing>("Change area", locality => item switch
        {
            _ when !area.IsClosed => locality,
            { Kind: LocalityDrawingItemKind.Obstacle } when item.Index < locality.Obstacles.Count => locality.With(h => h.Obstacles[item.Index] = h.Obstacles[item.Index].With(o => o.Area = area)),
            { Kind: LocalityDrawingItemKind.NoGoZone } when item.Index < locality.NoGoZones.Count => locality.With(h => h.NoGoZones[item.Index] = h.NoGoZones[item.Index].With(z => z.Area = area)),
            _ => locality,
        });

    /// <summary>Adds a door or emergency exit in the wall closest to <paramref name="point"/>, heading into the locality.</summary>
    public static IEditCommand<LocalityDrawing> AddDoor(Point point, DoorKind kind) =>
        new EditCommand<LocalityDrawing>(kind == DoorKind.EmergencyExit ? "Add emergency exit" : "Add door", locality => locality.With(h => h.Add(new Door
        {
            Kind = kind,
            Position = h.PoseOnWall(point),
            Width = kind == DoorKind.EmergencyExit ? DefaultEmergencyExitWidth : DefaultDoorWidth,
        })));

    /// <summary>Replaces obstacle <paramref name="index"/> with <paramref name="obstacle"/>, which keeps the id of the one it replaces.</summary>
    public static IEditCommand<LocalityDrawing> SetObstacle(int index, Obstacle obstacle) =>
        new EditCommand<LocalityDrawing>("Change obstacle", locality => index < locality.Obstacles.Count
            ? locality.With(h => h.Obstacles[index] = obstacle.With(o => o.Id = locality.Obstacles[index].Id))
            : locality);

    /// <summary>Replaces door <paramref name="index"/> with <paramref name="door"/>, which keeps the id of the one it replaces and its place in the wall.</summary>
    public static IEditCommand<LocalityDrawing> SetDoor(int index, Door door) =>
        new EditCommand<LocalityDrawing>("Change door", locality => index < locality.Doors.Count
            ? locality.With(h => h.Doors[index] = door.With(d =>
            {
                d.Id = locality.Doors[index].Id;
                d.Position = locality.PoseOnWall(door.Position.Position);
            }))
            : locality);

    /// <summary>
    /// Moves door <paramref name="index"/> to wall <paramref name="wall"/>, with its centre <paramref name="distance"/>
    /// along the wall from the wall's starting corner; the opening is kept within the wall when it fits.
    /// </summary>
    public static IEditCommand<LocalityDrawing> SetDoorPosition(int index, int wall, double distance) =>
        new EditCommand<LocalityDrawing>("Move door", locality =>
        {
            if (index >= locality.Doors.Count || wall < 0 || wall >= locality.WallCount) return locality;
            var width = locality.Doors[index].Width;
            var length = locality.Wall(wall).Length;
            var centre = length >= width ? Math.Clamp(distance, width / 2, length - width / 2) : length / 2;
            return locality.With(h => h.Doors[index].Position = h.PoseOnWall(wall, centre));
        });

    /// <summary>Replaces no-go zone <paramref name="index"/> with <paramref name="zone"/>, which keeps the id of the one it replaces.</summary>
    public static IEditCommand<LocalityDrawing> SetNoGoZone(int index, NoGoZone zone) =>
        new EditCommand<LocalityDrawing>("Change no-go zone", locality => index < locality.NoGoZones.Count
            ? locality.With(h => h.NoGoZones[index] = zone.With(z => z.Id = locality.NoGoZones[index].Id))
            : locality);

    /// <summary>Changes the locality's own properties: name, address, note, aisle width; <paramref name="change"/> returns a changed copy (<c>With</c>).</summary>
    public static IEditCommand<LocalityDrawing> SetProperties(Func<LocalityDrawing, LocalityDrawing> change) =>
        new EditCommand<LocalityDrawing>("Change properties", change);

    private static EditCommand<LocalityDrawing> ChangeCorners(string description, Func<PathCorners, PathCorners?> change) =>
        new(description, locality => change(PathCorners.From(locality.Outline)) is { } changed ? locality.With(h => h.SetOutline(changed.ToDrawing())) : locality);

    /// <summary>The items of <paramref name="kind"/> in <paramref name="items"/> that <paramref name="ids"/> select.</summary>
    private static IEnumerable<T> Selected<T>(List<T> items, LocalityDrawingItemKind kind, IReadOnlyList<LocalityDrawingItem> ids) =>
        items.Where((_, i) => ids.Contains(new(kind, i)));

    private static List<T> Keep<T>(List<T> items, LocalityDrawingItemKind kind, IReadOnlyList<LocalityDrawingItem> ids) =>
        ids.Any(i => i.Kind == kind) ? [.. items.Where((_, i) => !ids.Contains(new(kind, i)))] : items;

    private static PathDrawing Moved(PathDrawing path, Vector offset) =>
        PathDrawing.From(path.ToPath().Transformed(new Transform(Angle.Zero, offset)));
}
