using System.Runtime.CompilerServices;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// What is worked out of a module's drawing for showing and checking it in a layout drawing. The modules of a layout drawing
/// aren't changed while they are placed (<see cref="LayoutDrawingCopying"/>), so it is worked out once for each.
/// </summary>
public static class LayoutShapes
{
    private static readonly ConditionalWeakTable<Module, Outline> Outlines = [];

    private sealed record Outline(Polyline? Shape);

    /// <summary>
    /// The outline of the module's baseboard in its own coordinates, with arcs as short lines; null when it can't be told. A
    /// drawing whose sides don't hang together gives what its sections and tracks take up.
    /// </summary>
    public static Polyline? OutlineOf(Module module, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(endProfiles);
        return Outlines.GetValue(module, m => new(Drawn(m.Drawing, endProfiles) ?? Taken(m.Drawing))).Shape;
    }

    private static Polyline? Drawn(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        try
        {
            return ModuleGeometry.Outline(drawing, endProfiles)?.Tessellate(Tolerance.AreaChord);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            return null;
        }
    }

    private static Polyline? Taken(ModuleDrawing drawing)
    {
        if (drawing.Sections is [var only]) return only.Outline.Tessellate(Tolerance.AreaChord);
        var bounds = drawing.Sections.Select(s => s.Outline.ToPath().Bounds).Concat(drawing.TrackElements.SelectMany(t => t.Routes()).Select(r => r.Bounds))
            .Aggregate(BoundingBox.Empty, (box, b) => box.Union(b));
        return bounds.IsEmpty || bounds.Width < Tolerance.Length || bounds.Height < Tolerance.Length ? null
            : new([bounds.Min, new(bounds.Max.X, bounds.Min.Y), bounds.Max, new(bounds.Min.X, bounds.Max.Y)], isClosed: true);
    }

    /// <summary>A polyline moved and turned by <paramref name="placement"/>.</summary>
    public static Polyline Placed(this Polyline shape, Transform placement)
    {
        ArgumentNullException.ThrowIfNull(shape);
        return new(shape.Points.Select(placement.Apply), shape.IsClosed);
    }
}

/// <summary>Points of a module that its place is given by and measured from (HP-21): the centre of an end, or a corner of its end plate.</summary>
public static class ReferencePoints
{
    /// <summary>The points of the module <paramref name="moduleId"/>, each end's centre and corners, in the order of its ends.</summary>
    public static IReadOnlyList<AnchorReferencePoint> Of(LayoutDrawingContent layout, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (layout.FindModule(moduleId) is not { } placed) return [];
        return [.. placed.Module.Drawing.Exits.Select(e => ExitPlace.Of(placed.Module.Drawing, e)).OfType<ExitPlace>().Distinct().SelectMany(exit =>
            new[] { AnchorReferencePoint.ExitCentre(exit), AnchorReferencePoint.PlateCorner(exit, PlateSide.Left), AnchorReferencePoint.PlateCorner(exit, PlateSide.Right) }
                .Where(r => PositionOf(layout, moduleId, r) is not null))];
    }

    /// <summary>Where <paramref name="reference"/> is in the coordinates of the module <paramref name="moduleId"/>; null when the module doesn't have it.</summary>
    public static Point? PositionOf(LayoutDrawingContent layout, int moduleId, AnchorReferencePoint reference)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(reference);
        if (layout.FindModule(moduleId)?.Module.Drawing is not { } drawing) return null;
        if (reference.Kind == ReferencePointKind.MarkedPoint) return reference.Point;
        if (reference.Exit?.In(drawing) is not { } exit) return null;
        if (reference.Kind == ReferencePointKind.ExitCentre) return exit.Pose.Position;
        // The corners are those seen from outside the module, where an end plate's left corner is to its right.
        return ModuleGeometry.AvailablePlates(drawing, layout.FindEndProfile).FirstOrDefault(p => p.Exits.Any(e => e.Label == exit.Label)) is { } plate
            ? reference.Corner == PlateSide.Left ? plate.LeftCorner : plate.RightCorner
            : null;
    }
}
