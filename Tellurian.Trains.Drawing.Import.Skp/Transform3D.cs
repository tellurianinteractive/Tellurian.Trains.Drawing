using Tellurian.Trains.Drawing.Import.Skp.Native;

namespace Tellurian.Trains.Drawing.Import.Skp;

/// <summary>
/// Where a group's or component's content is placed in the model: a 4×4 matrix in column order, as SketchUp gives it.
/// SketchUp may keep a uniform scale in the last value, so points are divided by their homogeneous coordinate.
/// </summary>
internal sealed class Transform3D
{
    private const int Size = 4;
    private readonly double[] _m;

    private Transform3D(double[] columnOrder) => _m = columnOrder;

    /// <summary>No change of place.</summary>
    public static Transform3D Identity { get; } = new([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]);

    /// <summary>The matrix of the 16 values in column order.</summary>
    public static Transform3D FromColumnOrder(ReadOnlySpan<double> values)
    {
        if (values.Length != Size * Size) throw new ArgumentException($"A transformation has {Size * Size} values.", nameof(values));
        return new([.. values]);
    }

    /// <summary>The matrix of a SketchUp transformation.</summary>
    public static Transform3D From(in SUTransformation transformation) => FromColumnOrder(transformation.Values);

    /// <summary>The point placed by this transformation.</summary>
    public (double X, double Y, double Z) Apply(double x, double y, double z)
    {
        var w = (_m[3] * x) + (_m[7] * y) + (_m[11] * z) + _m[15];
        return (
            ((_m[0] * x) + (_m[4] * y) + (_m[8] * z) + _m[12]) / w,
            ((_m[1] * x) + (_m[5] * y) + (_m[9] * z) + _m[13]) / w,
            ((_m[2] * x) + (_m[6] * y) + (_m[10] * z) + _m[14]) / w);
    }

    /// <summary>
    /// This transformation after <paramref name="inner"/>: a point is first placed by <paramref name="inner"/>, as the
    /// content of a group inside a group placed by this.
    /// </summary>
    public Transform3D Then(Transform3D inner)
    {
        var result = new double[Size * Size];
        for (var column = 0; column < Size; column++)
        {
            for (var row = 0; row < Size; row++)
            {
                var sum = 0.0;
                for (var k = 0; k < Size; k++) sum += _m[(k * Size) + row] * inner._m[(column * Size) + k];
                result[(column * Size) + row] = sum;
            }
        }
        return new(result);
    }
}
