namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>Tolerances for asserting computed values in tests.</summary>
internal static class TestTolerance
{
    /// <summary>For values that are exact up to floating-point rounding.</summary>
    public const double Precision = 1e-9;

    /// <summary>Values read from a drawing, whose coordinates are given to a tenth of a millimetre or so.</summary>
    public const double DrawingRounding = 0.5;
}
