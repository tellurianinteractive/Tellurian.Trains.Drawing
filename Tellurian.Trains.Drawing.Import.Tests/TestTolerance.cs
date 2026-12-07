namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>Tolerances for asserting computed values in tests.</summary>
internal static class TestTolerance
{
    /// <summary>For values that are exact up to floating-point rounding.</summary>
    public const double Precision = 1e-9;

    /// <summary>Values read from a drawing, whose coordinates are given to a tenth of a millimetre or so.</summary>
    public const double DrawingRounding = 0.5;

    /// <summary>A turntable's diameter worked out from the corners of the polygon its circle is drawn with.</summary>
    public const double TurntableRounding = 2;

    /// <summary>A track's angle round a turntable, rounded to a whole degree.</summary>
    public const double TurntableTrackAngleRounding = 0.5;
}
