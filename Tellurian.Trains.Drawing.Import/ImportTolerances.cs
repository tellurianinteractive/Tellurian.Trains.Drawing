namespace Tellurian.Trains.Drawing.Import;

/// <summary>Tolerances and limits for recognising a module in the lines of a CAD drawing; millimetres and degrees.</summary>
public static class ImportTolerances
{
    /// <summary>Line ends closer than this are the same point, and a line end this close to another line touches it.</summary>
    public const double Snap = 0.05;

    /// <summary>
    /// Two lines meeting in a point continue each other when they are this close to straight, degrees; also how close to
    /// facing each other the two end plates of a straight module are.
    /// </summary>
    public const double StraightAngle = 0.5;

    /// <summary>
    /// How far the centres of a module's two end plates may be from where a straight or a single curve between them
    /// would put them, mm: to the side of each other for a straight, unequally far from the corner a curve turns round.
    /// </summary>
    public const double MainPathMismatch = 3;

    /// <summary>The most a module's main path turns between its two end plates, degrees: more, and its curve can't be told.</summary>
    public const double MaxMainPathTurn = 170;

    /// <summary>
    /// Where two lines cross, as a track and a section divider, each goes on through the point within this angle, degrees:
    /// a curve drawn with straight segments may bend there, since SketchUp splits it where the divider meets it.
    /// </summary>
    public const double CrossingBend = 15;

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

    /// <summary>
    /// A line along at least this share of the perimeter of a narrow part without tracks is one of its long sides: a
    /// strip between two such lines with tracks on both sides is a slot cut into the module, which modules never have, so
    /// its long sides are tracks.
    /// </summary>
    public const double StripSideShare = 0.25;

    /// <summary>The largest distance between an arc and the straight lines it is drawn with.</summary>
    public const double ArcChord = 0.5;

    /// <summary>How much the corners of a turntable's circle may differ in their distance from its centre, relative.</summary>
    public const double TurntableRoundness = 0.05;

    /// <summary>The fewest corners of a polygon taken for a turntable's circle.</summary>
    public const int TurntableCorners = 12;

    /// <summary>
    /// The shortest locomotive, prototype millimetres, that a circle must hold to be a turntable: divided by the scale,
    /// the smallest diameter.
    /// </summary>
    public const double MinTurntableLocomotive = 5000;

    /// <summary>
    /// The longest locomotive, prototype millimetres, that a turntable is taken to be built for: divided by the scale and
    /// times <see cref="TurntablePitMargin"/>, the largest diameter.
    /// </summary>
    public const double MaxTurntableLocomotive = 25000;

    /// <summary>
    /// How much longer than the longest locomotive it turns a turntable's pit may be: Lokstationen's pit, 318 mm across,
    /// is 27.6 m in H0.
    /// </summary>
    public const double TurntablePitMargin = 1.2;

    /// <summary>
    /// How far a track's angle round a turntable may be from the turntable's regular spacing of tracks and still be moved
    /// onto it, degrees; one further off is rounded to a whole degree.
    /// </summary>
    public const double TrackAngleSnap = 1;

    /// <summary>The scale a drawing is taken to be in when none is given: 1:87, H0.</summary>
    public const double DefaultScale = 87;

    /// <summary>The gauge of the tracks of an end profile drawn without rails, when none is given: 16.5 mm, H0.</summary>
    public const double DefaultGauge = 16.5;

    /// <summary>
    /// The distance between the centres of tracks on one track bed of an end profile, relative to the gauge: 46 mm in H0,
    /// the smallest on straight track (NEM 112), and 25 mm in N.
    /// </summary>
    public const double TrackSpacingPerGauge = 46 / DefaultGauge;

    /// <summary>The largest circle in an end plate that is a screw hole; larger ones are openings, such as for cables, mm.</summary>
    public const double MaxScrewHoleDiameter = 20;

    /// <summary>A closed shape above an end plate no wider than this, relative to the gauge, is a rail.</summary>
    public const double MaxRailWidthPerGauge = 0.25;

    /// <summary>
    /// Two drawn rails are one track when they are this close to the gauge, relative to it, apart; the track gets the gauge
    /// they are drawn with.
    /// </summary>
    public const double RailPairGauge = 0.5;

    /// <summary>
    /// Rail top, gauges, track centres, screw holes and the middle of the plate measured in an end profile drawing are
    /// rounded to this, mm.
    /// </summary>
    public const double EndProfileRounding = 0.1;

    /// <summary>The corners and arc centres of an end plate are rounded to this, mm, to leave out the noise of the drawing's arithmetic.</summary>
    public const double PlateRounding = 0.001;
}
