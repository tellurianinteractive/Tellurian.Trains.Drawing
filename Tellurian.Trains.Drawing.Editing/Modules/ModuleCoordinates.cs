using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>A corner of the module outline's bounding box, which coordinates are measured from.</summary>
public enum ModuleCorner
{
    LowerLeft,
    LowerRight,
    UpperLeft,
    UpperRight,
}

/// <summary>
/// The coordinates positions are typed and shown in, in the module editor (spec MD-6): millimetres from a corner of the
/// module outline's bounding box that the user chooses, the lower left one by default, counted into the module, as
/// measured with a ruler from that corner: from a right corner X grows to the left, from an upper corner Y grows downwards.
/// A drawing is stored in its own coordinates; only what is shown and typed is measured from the corner.
/// </summary>
public static class ModuleCoordinates
{
    /// <summary>
    /// The corner of the outline's bounding box that positions are measured from; the drawing's origin when it has no
    /// outline. It is also where the snapping grid starts.
    /// </summary>
    public static Point Origin(ModuleFileContent content, ModuleCorner corner = ModuleCorner.LowerLeft)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (ModuleJoints.Outline(content)?.Bounds is not { IsEmpty: false } bounds) return Point.Origin;
        return new(IsRight(corner) ? bounds.Max.X : bounds.Min.X, IsUpper(corner) ? bounds.Max.Y : bounds.Min.Y);
    }

    /// <summary>A stored point as shown, measured from <paramref name="corner"/>.</summary>
    public static Point ToShown(ModuleFileContent content, Point point, ModuleCorner corner = ModuleCorner.LowerLeft)
    {
        var origin = Origin(content, corner);
        return new(IsRight(corner) ? origin.X - point.X : point.X - origin.X, IsUpper(corner) ? origin.Y - point.Y : point.Y - origin.Y);
    }

    /// <summary>A point as typed, measured from <paramref name="corner"/>, stored.</summary>
    public static Point FromShown(ModuleFileContent content, Point shown, ModuleCorner corner = ModuleCorner.LowerLeft)
    {
        var origin = Origin(content, corner);
        return new(IsRight(corner) ? origin.X - shown.X : origin.X + shown.X, IsUpper(corner) ? origin.Y - shown.Y : origin.Y + shown.Y);
    }

    private static bool IsRight(ModuleCorner corner) => corner is ModuleCorner.LowerRight or ModuleCorner.UpperRight;

    private static bool IsUpper(ModuleCorner corner) => corner is ModuleCorner.UpperLeft or ModuleCorner.UpperRight;
}
