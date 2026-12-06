namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

/// <summary>Tolerances for asserting computed values in tests.</summary>
internal static class TestTolerance
{
    /// <summary>For values that are exact up to floating-point rounding.</summary>
    public const double Precision = 1e-9;

    /// <summary>Lengths that went through a SketchUp file, which keeps them in inches as doubles.</summary>
    public const double FileRounding = 1e-6;
}
