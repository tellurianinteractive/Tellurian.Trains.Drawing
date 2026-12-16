namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>The kinds of selectable items in the module editor.</summary>
public enum ModuleItemKind
{
    /// <summary>A section joint as a whole.</summary>
    Joint,

    /// <summary>A point of a section joint: 0 its start, the last its end, the others its bends.</summary>
    JointPoint,

    /// <summary>A drawn end plate, by its id (<see cref="ModuleEndPlate.Id"/>), to give an end profile, or to move along its line.</summary>
    EndPlate,

    /// <summary>A track drawn as a polyline, by its element id (<see cref="TrackElement.Id"/>).</summary>
    Track,

    /// <summary>A point of a track's polyline: 0 its start, the last its end.</summary>
    TrackPoint,

    /// <summary>A corner of a side of the outline, by the side's index and the corner's: 0 its start, the last its end.</summary>
    SideCorner,

    /// <summary>A line of a side of the outline, by the side's index and the line's.</summary>
    SideLine,

    /// <summary>A point where two tracks cross, by its index among the drawing's crossings (<see cref="TrackCrossings.Of"/>).</summary>
    Crossing,

    /// <summary>
    /// A corner of a drawn end plate, by the plate's id and the corner: 0 its left (<see cref="EndPlate.LeftCorner"/>), 1 its
    /// right; dragged to make the plate wider or narrower.
    /// </summary>
    EndPlateCorner,
}

/// <summary>
/// An item of the module editor: a section divider by its index in the edited drawing, or one of its points, a drawn end
/// plate by its id, or a track drawn as a polyline by its element id, or one of its points, or a crossing of two tracks by
/// its index (the index or id in <see cref="Joint"/>). Indexes refer to the current document; a selection is cleared when items are added or removed.
/// </summary>
public readonly record struct ModuleItem(ModuleItemKind Kind, int Joint, int Point = 0)
{
    public static ModuleItem OfJoint(int joint) => new(ModuleItemKind.Joint, joint);
    public static ModuleItem OfPoint(int joint, int point) => new(ModuleItemKind.JointPoint, joint, point);
    public static ModuleItem OfPlate(int plateId) => new(ModuleItemKind.EndPlate, plateId);
    public static ModuleItem OfTrack(int trackElementId) => new(ModuleItemKind.Track, trackElementId);
    public static ModuleItem OfTrackPoint(int trackElementId, int point) => new(ModuleItemKind.TrackPoint, trackElementId, point);
    public static ModuleItem OfSideCorner(int side, int corner) => new(ModuleItemKind.SideCorner, side, corner);
    public static ModuleItem OfSideLine(int side, int line) => new(ModuleItemKind.SideLine, side, line);
    public static ModuleItem OfCrossing(int crossing) => new(ModuleItemKind.Crossing, crossing);
    public static ModuleItem OfPlateCorner(int plateId, int corner) => new(ModuleItemKind.EndPlateCorner, plateId, corner);

    /// <summary>Whether the item is a part of the outline: a side's corner or line.</summary>
    public bool IsOutline => Kind is ModuleItemKind.SideCorner or ModuleItemKind.SideLine;

    /// <summary>The id of the end plate, for an <see cref="ModuleItemKind.EndPlate"/>; null for other items.</summary>
    public int? PlateId => Kind == ModuleItemKind.EndPlate ? Joint : null;

    /// <summary>The id of the end plate, for an <see cref="ModuleItemKind.EndPlate"/> or one of its corners; null for other items.</summary>
    public int? PlateOrCornerPlateId => Kind is ModuleItemKind.EndPlate or ModuleItemKind.EndPlateCorner ? Joint : null;

    /// <summary>The element id of the track, for a <see cref="ModuleItemKind.Track"/> or one of its points; null for other items.</summary>
    public int? TrackElementId => Kind is ModuleItemKind.Track or ModuleItemKind.TrackPoint ? Joint : null;

    /// <summary>The index of the crossing, for a <see cref="ModuleItemKind.Crossing"/>; null for other items.</summary>
    public int? CrossingIndex => Kind == ModuleItemKind.Crossing ? Joint : null;

    /// <summary>Whether the item is a section divider or one of its points.</summary>
    public bool IsDivider => Kind is ModuleItemKind.Joint or ModuleItemKind.JointPoint;

    public override string ToString() => Kind is ModuleItemKind.JointPoint or ModuleItemKind.TrackPoint or ModuleItemKind.SideCorner or ModuleItemKind.SideLine or ModuleItemKind.EndPlateCorner
        ? $"{Kind}:{Joint}:{Point}"
        : $"{Kind}:{Joint}";

    /// <summary>Reads <see cref="ToString"/>'s text back, e.g. from a stored editor state.</summary>
    public static bool TryParse(string? text, out ModuleItem item)
    {
        item = default;
        var parts = text?.Split(':');
        if (parts is not { Length: 2 or 3 } || !Enum.TryParse<ModuleItemKind>(parts[0], out var kind) || !int.TryParse(parts[1], out var joint)) return false;
        var point = 0;
        if (parts.Length == 3 && !int.TryParse(parts[2], out point)) return false;
        item = new(kind, joint, point);
        return true;
    }
}
