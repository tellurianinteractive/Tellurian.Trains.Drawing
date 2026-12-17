namespace Tellurian.Trains.Drawing.Editing.Input;

/// <summary>
/// Widths of aisles and walking paths, which were typed in metres up to 0.27.0 and in centimetres since: a width of
/// <see cref="LeastTypedAsCentimetres"/> or more was typed in centimetres into the metre field, so 80 meant 80 cm, not 80 m.
/// No aisle is 2 m or wider.
/// </summary>
public static class CentimetreWidths
{
    /// <summary>The least width, mm, that was typed in centimetres into a field in metres.</summary>
    public const double LeastTypedAsCentimetres = 2000;

    /// <summary>How much too wide such a width is: metres taken for centimetres.</summary>
    private const double CentimetresPerMetre = 100;

    /// <summary>Whether <paramref name="width"/>, mm, was typed in centimetres into a field in metres.</summary>
    public static bool IsTypedAsCentimetres(double? width) => width >= LeastTypedAsCentimetres;

    /// <summary>The width that was meant, mm: <paramref name="width"/> made a hundredth when it was typed in centimetres into a field in metres.</summary>
    public static double? Meant(double? width) => IsTypedAsCentimetres(width) ? width / CentimetresPerMetre : width;
}
