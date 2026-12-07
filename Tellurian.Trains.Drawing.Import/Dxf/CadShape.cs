using System.Runtime.InteropServices;

namespace Tellurian.Trains.Drawing.Import.Dxf;

/// <summary>
/// A line or an arc of a CAD drawing as it is drawn, millimetres; a circle is an arc all the way round. Arcs in blocks
/// that are scaled differently along their axes, which makes them ellipses, are straight lines as in <see cref="CadDrawing.Lines"/>.
/// </summary>
/// <param name="Geometry">The line or arc.</param>
/// <param name="Layer">The layer it is drawn on.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CadShape(Segment Geometry, string Layer)
{
    /// <summary>Whether it is a circle: an arc all the way round.</summary>
    public bool IsCircle => Geometry is ArcSegment arc && Math.Abs(arc.SweepDegrees) >= FullCircle - Tolerance.Length;

    private const double FullCircle = 360;
}
