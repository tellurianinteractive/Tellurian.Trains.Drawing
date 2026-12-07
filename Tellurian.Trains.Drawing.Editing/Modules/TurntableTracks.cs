using System.Globalization;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// Tracks to a turntable meet its rim where they should (<see cref="Turntable.TrackEnd"/>): a track's end on the rim, or
/// within <see cref="RimReach"/> of it, goes to the nearest of the turntable's track angles, or without them to where the
/// line from the track's next point towards the centre meets the rim, so that its last stretch points at the centre.
/// </summary>
public static class TurntableTracks
{
    /// <summary>How near the rim a track's end is taken to end on it, mm.</summary>
    public const double RimReach = 5;

    private const double FullTurn = 360;

    /// <summary>
    /// The track angles in <paramref name="text"/>, degrees, separated by the list separator of <paramref name="culture"/>
    /// (a comma in English, a semicolon in Swedish) or by spaces, from 0 to 360 in order and each once; empty for empty
    /// text. False when a value isn't a number.
    /// </summary>
    public static bool TryParseAngles(string? text, CultureInfo culture, out IReadOnlyList<double> angles)
    {
        ArgumentNullException.ThrowIfNull(culture);
        var values = new List<double>();
        foreach (var part in (text ?? "").Split([culture.TextInfo.ListSeparator, " "], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!double.TryParse(part, NumberStyles.Float, culture, out var value))
            {
                angles = [];
                return false;
            }
            values.Add(value);
        }
        angles = Normalized(values);
        return true;
    }

    /// <summary>The angles as text, separated by the list separator of <paramref name="culture"/> and a space.</summary>
    public static string FormatAngles(IEnumerable<double>? angles, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return string.Join($"{culture.TextInfo.ListSeparator} ", (angles ?? []).Select(a => a.ToString("0.#", culture)));
    }

    /// <summary>The angles from 0 to 360, in order and each once.</summary>
    public static IReadOnlyList<double> Normalized(IEnumerable<double> angles)
    {
        ArgumentNullException.ThrowIfNull(angles);
        return [.. angles.Select(a => ((a % FullTurn) + FullTurn) % FullTurn).Distinct().Order()];
    }

    /// <summary><paramref name="points"/> with their ends on the rim of a turntable of <paramref name="drawing"/> placed where tracks meet it.</summary>
    public static IReadOnlyList<Point> Radial(ModuleDrawing drawing, IReadOnlyList<Point> points)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(points);
        var turntables = drawing.TrackElements.OfType<Turntable>().ToList();
        if (turntables.Count == 0 || points.Count < 2) return points;
        var result = points.ToList();
        foreach (var (end, next) in new[] { (0, 1), (result.Count - 1, result.Count - 2) })
        {
            if (turntables.Find(t => t.IsOnRim(result[end], RimReach)) is not { } turntable) continue;
            if (result[next].DistanceTo(turntable.Center) <= turntable.Diameter / 2) continue;
            result[end] = turntable.TrackEnd(result[next]);
        }
        return result;
    }
}
