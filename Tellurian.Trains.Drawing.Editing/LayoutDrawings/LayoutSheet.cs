using Tellurian.Trains.Drawing.Editing.EndProfiles;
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

    /// <summary>The narrowest and widest width of a printed track, CSS pixels: about 0.08 mm, which still prints, and 0.26 mm, as on screen.</summary>
    public const double LeastPrintTrackWidth = 0.3, MostPrintTrackWidth = 1;

    /// <summary>How much of the distance between parallel tracks on paper a printed track takes.</summary>
    public const double PrintTrackShare = 1.0 / 3;

    /// <summary>The distance between parallel tracks relative to the gauge, when no end profile has two tracks.</summary>
    public const double TrackSpacingPerGauge = 3;

    /// <summary>The distance between parallel tracks when nothing tells it, mm: about that of H0.</summary>
    public const double DefaultTrackSpacing = 45;

    /// <summary>The length of a CSS pixel on paper, mm.</summary>
    public const double MillimetresPerPixel = 25.4 / 96;

    /// <summary>
    /// How wide tracks are printed on <paramref name="sheet"/> on A4, CSS pixels: a share of the
    /// distance between parallel tracks as it is on paper, so that the tracks of a station are told apart also when a large
    /// locality is printed small, but never thinner than prints well nor wider than on screen.
    /// </summary>
    public static double PrintTrackWidth(LayoutDrawing plan, LocalityDrawingSheetLayout sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        var width = TrackSpacing(plan) * PaperPerWorld(sheet) * PrintTrackShare / MillimetresPerPixel;
        return Math.Clamp(width, LeastPrintTrackWidth, MostPrintTrackWidth);
    }

    /// <summary>
    /// <see cref="PrintTrackWidth"/> in the drawing's millimetres, for strokes that scale with the drawing, so that a sheet
    /// printed on larger paper than A4 has tracks as much wider as everything else.
    /// </summary>
    public static double PrintTrackStroke(LayoutDrawing plan, LocalityDrawingSheetLayout sheet) =>
        PrintTrackWidth(plan, sheet) * MillimetresPerPixel / PaperPerWorld(sheet);

    /// <summary>How long a millimetre of the drawing is on an A4 page, mm.</summary>
    private static double PaperPerWorld(LocalityDrawingSheetLayout sheet) =>
        Math.Min(EndProfileSheet.PageWidth / sheet.Bounds.Width, EndProfileSheet.PageHeight / sheet.Bounds.Height);

    /// <summary>
    /// The distance between parallel tracks in <paramref name="plan"/>, mm: the narrowest between neighbouring tracks of its
    /// end profiles; else three times the narrowest gauge; else that of H0.
    /// </summary>
    public static double TrackSpacing(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var profiles = plan.Layout.EndProfiles;
        var between = profiles.SelectMany(p => p.Tracks.OrderBy(t => t.Offset).Zip(p.Tracks.OrderBy(t => t.Offset).Skip(1), (a, b) => b.Offset - a.Offset))
            .Where(d => d > 0).DefaultIfEmpty().Min();
        if (between > 0) return between;
        var gauge = profiles.SelectMany(p => p.Tracks).Select(t => t.WidestGauge).Where(g => g > 0).DefaultIfEmpty().Min();
        return gauge > 0 ? gauge * TrackSpacingPerGauge : DefaultTrackSpacing;
    }

    /// <summary>The set-up measures of every anchor as dimension lines; a distance of nothing has none.</summary>
    public static IReadOnlyList<Dimension> Measures(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return [.. plan.Anchors.Select(a => AnchorMeasures.Of(plan, a)).OfType<AnchorSetup>().SelectMany(s => new[] { s.First, s.Second })
            .Where(m => m.From.DistanceTo(m.To) >= 1).Select(m => new Dimension { Start = m.To, End = m.From, Kind = DimensionKind.Aligned })];
    }
}
