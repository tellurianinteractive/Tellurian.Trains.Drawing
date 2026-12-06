using System.Runtime.InteropServices;

namespace Tellurian.Trains.Drawing.Import.Dxf;

/// <summary>A straight line of a CAD drawing in plan, millimetres; arcs and polylines are read as such lines.</summary>
/// <param name="Start">One end.</param>
/// <param name="End">The other end.</param>
/// <param name="Layer">The layer the line is drawn on.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct CadLine(Point Start, Point End, string Layer);
