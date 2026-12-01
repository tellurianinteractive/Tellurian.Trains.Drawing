using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The coordinates positions are typed and shown in, in the module editor (spec MD-6): millimetres from a corner of the
/// module outline's bounding box, its lower left one. A drawing is stored in its own coordinates; only what is shown and
/// typed is measured from the corner.
/// </summary>
public static class ModuleCoordinates
{
    /// <summary>The corner positions are measured from: the lower left one of the outline's bounding box, or the drawing's origin without an outline.</summary>
    public static Point Origin(ModuleFileContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return ModuleJoints.Outline(content)?.Bounds is { IsEmpty: false } bounds ? bounds.Min : Point.Origin;
    }

    /// <summary>A stored point as shown.</summary>
    public static Point ToShown(ModuleFileContent content, Point point) => point - Origin(content).AsVector;

    /// <summary>A point as typed, stored.</summary>
    public static Point FromShown(ModuleFileContent content, Point shown) => shown + Origin(content).AsVector;
}
