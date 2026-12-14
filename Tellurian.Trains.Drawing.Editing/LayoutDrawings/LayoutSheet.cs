using Tellurian.Trains.Drawing.Editing.LocalityDrawings;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>A layout drawing on a landscape page, to set up by (EX-2): the locality's page with everything placed in it and the set-up measures.</summary>
public static class LayoutSheet
{
    /// <summary>Lays out <paramref name="plan"/> for a page, with its name as the title and <paramref name="subtitle"/>, e.g. the locality and the date, under it.</summary>
    public static LocalityDrawingSheetLayout Create(LayoutDrawing plan, LayoutScene scene, string subtitle)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        var titled = plan.Locality.Copy();
        titled.Name = plan.Name;
        titled.Address = subtitle;
        var sheet = LocalityDrawingSheet.Create(titled);
        var placed = scene.Bounds;
        return placed.IsEmpty ? sheet : sheet with { Bounds = sheet.Bounds.Union(placed) };
    }

    /// <summary>The set-up measures of every anchor as dimension lines; a distance of nothing has none.</summary>
    public static IReadOnlyList<Dimension> Measures(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return [.. plan.Anchors.Select(a => AnchorMeasures.Of(plan, a)).OfType<AnchorSetup>().SelectMany(s => new[] { s.First, s.Second })
            .Where(m => m.From.DistanceTo(m.To) >= 1).Select(m => new Dimension { Start = m.To, End = m.From, Kind = DimensionKind.Aligned })];
    }
}
