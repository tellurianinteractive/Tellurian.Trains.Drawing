namespace Tellurian.Trains.Drawing.App.Tests;

/// <summary>Tolerances for asserting computed values in tests.</summary>
internal static class TestTolerance
{
    /// <summary>For values that are exact up to floating-point rounding.</summary>
    public const double Precision = 1e-9;

    /// <summary>For coordinates read from rendered SVG, written with three decimals (<c>SvgPath.Number</c>).</summary>
    public const double SvgRounding = 0.0005;
}
