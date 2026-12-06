namespace Tellurian.Trains.Drawing.Import;

/// <summary>Tolerances and limits for recognising a module in the lines of a CAD drawing; millimetres and degrees.</summary>
public static class ImportTolerances
{
    /// <summary>Line ends closer than this are the same point, and a line end this close to another line touches it.</summary>
    public const double Snap = 0.05;

    /// <summary>Two lines meeting in a point continue each other when they are this close to straight, degrees.</summary>
    public const double StraightAngle = 0.5;

    /// <summary>A track continues through a point, as along a curve or into a turnout's branch, within this angle, degrees.</summary>
    public const double BranchAngle = 30;

    /// <summary>The longest gap in a track or divider hidden behind text that is joined again: about the height of the text.</summary>
    public const double TextGap = 200;

    /// <summary>Track pieces on either side of hidden text are in line within this angle, degrees.</summary>
    public const double TextGapAngle = 5;

    /// <summary>A track that ends this close to the module's edge reaches it; one that ends further in has a buffer stop (decided 2026-12-04).</summary>
    public const double EdgeDistance = 3;

    /// <summary>
    /// A straight stretch of the outline up to this long where tracks end is an end plate of its own length; on a longer
    /// stretch the plate reaches <see cref="PlateMargin"/> beyond the outermost tracks.
    /// </summary>
    public const double MaxPlateWidth = 1000;

    /// <summary>How far a plate on a long stretch of the outline reaches beyond its outermost tracks.</summary>
    public const double PlateMargin = 150;

    /// <summary>How far apart two end plates meeting in a corner are kept, so that a side is between them.</summary>
    public const double PlateCornerGap = 1;

    /// <summary>
    /// A part without tracks narrower than this on average is no work area, but the space between two lines drawn close
    /// together, such as the edges of the module and of its work area.
    /// </summary>
    public const double MinWorkAreaWidth = 50;

    /// <summary>The largest distance between an arc and the straight lines it is drawn with.</summary>
    public const double ArcChord = 0.5;

    /// <summary>How much the corners of a turntable's circle may differ in their distance from its centre, relative.</summary>
    public const double TurntableRoundness = 0.05;

    /// <summary>The fewest corners of a polygon taken for a turntable's circle.</summary>
    public const int TurntableCorners = 12;
}
