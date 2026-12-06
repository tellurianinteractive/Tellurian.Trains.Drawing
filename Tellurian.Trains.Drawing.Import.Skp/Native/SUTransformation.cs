using System.Runtime.InteropServices;

namespace Tellurian.Trains.Drawing.Import.Skp.Native;

/// <summary>A transformation of the SketchUp API (<c>SUTransformation</c>): a 4×4 matrix in column order, inches.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SUTransformation
{
    public SUTransformationValues Values;
}

