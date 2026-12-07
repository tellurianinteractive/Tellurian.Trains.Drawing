using System.Runtime.InteropServices;

namespace Tellurian.Trains.Drawing.Import.Skp.Native;

/// <summary>A point of the SketchUp API (<c>SUPoint3D</c>), in inches.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct SUPoint3D(double X, double Y, double Z);
