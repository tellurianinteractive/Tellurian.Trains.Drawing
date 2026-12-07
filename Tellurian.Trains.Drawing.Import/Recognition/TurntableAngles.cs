namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>
/// The angles where tracks meet a turntable's rim, as the turntable is built: when most of the tracks are drawn a whole
/// number of degrees apart, its regular spacing, a track within <see cref="ImportTolerances.TrackAngleSnap"/> of that
/// spacing meets the rim on it; every other track meets it at right angles, rounded to a whole degree. A track is near
/// the spacing when either where it is drawn to meet the rim or where it would meet it at right angles is.
/// </summary>
internal static class TurntableAngles
{
    private const double FullTurn = 360;

    /// <summary>
    /// Where each track meets the rim, degrees, in the same order: from where it is drawn to meet it (<c>Drawn</c>) and
    /// where it would meet it at right angles (<c>Radial</c>).
    /// </summary>
    public static IReadOnlyList<double> Snapped(IReadOnlyList<(double Drawn, double Radial)> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        if (Grid([.. tracks.Select(t => t.Drawn)]) is not { } grid) return [.. tracks.Select(t => Rounded(t.Radial))];
        return [.. tracks.Select(t => grid.Near(t.Drawn) ?? grid.Near(t.Radial) ?? Rounded(t.Radial))];
    }

    /// <summary>
    /// The turntable's regular spacing of tracks: the whole number of degrees, from the gaps between neighbours, and the
    /// offset that put the most angles nearer than <see cref="ImportTolerances.TrackAngleSnap"/> to a place, when that is at
    /// least three and at least half of them; null when there is none. Nearer, not as near: a grid shifted by the
    /// tolerance would otherwise catch angles that are on another one.
    /// </summary>
    private static TrackGrid? Grid(IReadOnlyList<double> angles)
    {
        var sorted = angles.Select(Normalized).Distinct().Order().ToList();
        if (sorted.Count < 3) return null;
        var spacings = sorted.Select((a, i) => Math.Round(Normalized(sorted[(i + 1) % sorted.Count] - a), MidpointRounding.AwayFromZero))
            .Where(s => s > 0 && s <= FullTurn / 3)
            .Distinct();
        var best = spacings
            .SelectMany(s => sorted.Select(a => Normalized(Math.Round(a, MidpointRounding.AwayFromZero)) % s).Distinct().Select(o => new TrackGrid(s, o)))
            .Select(g => (Grid: g, Deviations: sorted.Select(a => g.Deviation(a)).Where(d => d < ImportTolerances.TrackAngleSnap).ToList()))
            .OrderByDescending(c => c.Deviations.Count)
            .ThenBy(c => c.Deviations.Sum())
            .FirstOrDefault();
        return best.Deviations is { Count: >= 3 } near && 2 * near.Count >= sorted.Count ? best.Grid : null;
    }

    /// <summary>Places every <paramref name="Spacing"/> degrees from <paramref name="Offset"/>.</summary>
    private sealed record TrackGrid(double Spacing, double Offset)
    {
        /// <summary>The place nearest <paramref name="angle"/>, degrees.</summary>
        private double Place(double angle) => Offset + (Spacing * Math.Round((angle - Offset) / Spacing, MidpointRounding.AwayFromZero));

        /// <summary>How far <paramref name="angle"/> is from its nearest place, degrees.</summary>
        public double Deviation(double angle) => Math.Abs(angle - Place(angle));

        /// <summary>The place within <see cref="ImportTolerances.TrackAngleSnap"/> of <paramref name="angle"/>; null when it is further off.</summary>
        public double? Near(double angle) => Deviation(angle) <= ImportTolerances.TrackAngleSnap ? Normalized(Place(angle)) : null;
    }

    private static double Rounded(double angle) => Normalized(Math.Round(angle, MidpointRounding.AwayFromZero));

    private static double Normalized(double angle) => ((angle % FullTurn) + FullTurn) % FullTurn;
}
