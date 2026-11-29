using System.Globalization;
using Tellurian.Trains.Drawing.Model;
using Tellurian.Trains.Schedules.Model.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The measures of a module, drawn in its plan view (Schedules <c>ModelSurfaceAnalysis.md</c> 4.3): the overall
/// length and depth of its baseboard as dimension lines below and beside it, and, for a curved module, its radius and
/// angle as a note inside it. What is measured comes from the shared model (<c>ModuleMeasurement</c>).
/// </summary>
public static class ModuleDimensions
{
    /// <param name="drawing">The module's drawing.</param>
    /// <param name="measures">The module's measures, from the shared model; null leaves out the radius and angle.</param>
    /// <param name="gap">The distance between the baseboard and its dimension lines, mm.</param>
    public static ModuleDimensionSet Create(ModuleDrawing drawing, ModuleMeasures? measures, double gap)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var box = Baseboard(drawing);
        if (box.IsEmpty) return new([], null, null);
        Point lowerLeft = box.Min, lowerRight = new(box.Max.X, box.Min.Y), upperRight = box.Max;
        List<Dimension> lines =
        [
            Dimension.Place(lowerLeft, lowerRight, new(box.Min.X, box.Min.Y - gap), DimensionKind.Horizontal),
            Dimension.Place(lowerRight, upperRight, new(box.Max.X + gap, box.Min.Y), DimensionKind.Vertical),
        ];
        var curve = measures is { Radius: double radius, Angle: double angle } && radius > 0
            ? string.Create(CultureInfo.InvariantCulture, $"R {Math.Round(radius):0} · {Math.Round(angle, 1):0.#}°")
            : null;
        return new(lines, curve, curve is null ? null : Point.Lerp(box.Min, box.Max, 0.5));
    }

    /// <summary>The extent of the module's baseboard: its sections and sides, else its track.</summary>
    public static BoundingBox Baseboard(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var box = BoundingBox.Empty;
        foreach (var path in drawing.Sections.Select(s => s.Outline).Concat(drawing.Sides.Select(s => s.Path)))
            box = box.Union(path.ToPath().Bounds);
        if (box.IsEmpty)
            foreach (var track in drawing.TrackElements) box = track.Routes().Aggregate(box, (b, r) => b.Union(r.Bounds));
        return box;
    }
}

/// <summary>What <see cref="ModuleDimensions"/> draws: dimension lines, and a note of the curve where it goes.</summary>
/// <param name="Lines">The dimension lines.</param>
/// <param name="CurveText">The radius and angle of a curved module, e.g. "R 2000 · 30°"; null for a straight one.</param>
/// <param name="CurveTextAt">Where the curve note goes: the middle of the baseboard.</param>
public sealed record ModuleDimensionSet(IReadOnlyList<Dimension> Lines, string? CurveText, Point? CurveTextAt)
{
    /// <summary>The extent of the dimension lines, for fitting the view around them.</summary>
    public BoundingBox Bounds => Lines.SelectMany(d => { var (s, e) = d.Line(); return new[] { s, e, d.Start, d.End }; })
        .Aggregate(BoundingBox.Empty, (box, point) => box.Including(point));
}
