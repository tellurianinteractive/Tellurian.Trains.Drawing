using System.Runtime.InteropServices;

namespace Tellurian.Trains.Drawing.Import.Dxf;

/// <summary>
/// Where a block's content is placed in the drawing: an affine map (scaled, rotated and moved; mirrored when a scale is
/// negative) from the block's coordinates to the drawing's, with millimetres as the unit.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct Placement(double A, double B, double C, double D, double E, double F)
{
    /// <summary>No change of place, in millimetres from <paramref name="millimetresPerUnit"/>.</summary>
    public static Placement Scaled(double millimetresPerUnit) => new(millimetresPerUnit, 0, 0, millimetresPerUnit, 0, 0);

    /// <summary>
    /// Whether the placement keeps shapes, only scaling them the same along both axes, so that a circle stays a circle;
    /// it may still be mirrored.
    /// </summary>
    public bool IsSimilarity
    {
        get
        {
            var (x, y) = (A * A + B * B, C * C + D * D);
            return Math.Abs(x - y) <= Tolerance.Length * Math.Max(x, y) && Math.Abs(A * C + B * D) <= Tolerance.Length * Math.Max(x, y);
        }
    }

    /// <summary>The point in the drawing.</summary>
    public Point Apply(double x, double y) => new(A * x + C * y + E, B * x + D * y + F);

    /// <summary>
    /// The placement of a block inserted at (<paramref name="x"/>, <paramref name="y"/>) with the scales and rotation,
    /// whose own base point is (<paramref name="baseX"/>, <paramref name="baseY"/>), inside this placement.
    /// </summary>
    public Placement Inserted(double x, double y, double scaleX, double scaleY, double rotationDegrees, double baseX, double baseY)
    {
        var radians = rotationDegrees * Math.PI / 180;
        var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));
        // Block point p maps to: insertion + R(rotation) * S(scale) * (p - base).
        var (a, b, c, d) = (cos * scaleX, sin * scaleX, -sin * scaleY, cos * scaleY);
        var e = x - (a * baseX + c * baseY);
        var f = y - (b * baseX + d * baseY);
        return Then(new Placement(a, b, c, d, e, f));
    }

    /// <summary>This placement after <paramref name="inner"/>: a point is first placed by <paramref name="inner"/>.</summary>
    private Placement Then(Placement inner) => new(
        A * inner.A + C * inner.B,
        B * inner.A + D * inner.B,
        A * inner.C + C * inner.D,
        B * inner.C + D * inner.D,
        A * inner.E + C * inner.F + E,
        B * inner.E + D * inner.F + F);
}
