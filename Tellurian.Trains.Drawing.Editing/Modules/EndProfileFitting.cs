namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// Which end profiles fit an end plate of a module whose tracks are drawn, as an imported one: those whose tracks all
/// meet tracks that end on the plate, within <see cref="FitTolerances.Joint"/>. A plate can carry several end profiles,
/// and a track can end on it without one, as a track that continues into a neighbouring module the module always stands
/// beside. The track ends that the plate's exits already meet aren't offered again, and tracks for a future extension
/// (<see cref="TrackElement.IsFutureExtension"/>) aren't matched.
/// </summary>
public static class EndProfileFitting
{
    /// <summary>
    /// The positions where tracks end on <paramref name="plate"/>, in end view X from its centre (positive towards its right
    /// corner, as seen from outside), in order; not those of tracks for a future extension.
    /// </summary>
    public static IReadOnlyList<double> TrackEnds(ModuleDrawing drawing, ModuleEndPlate plate)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(plate);
        var tolerance = FitTolerances.Default.Joint;
        var positions = new List<double>();
        foreach (var point in drawing.TrackElements.Where(e => e is not BufferStop && !e.IsFutureExtension).SelectMany(e => e.ConnectionPoints()).Select(p => p.Position))
        {
            var fromCentre = point - plate.Pose.Position;
            var across = fromCentre.Dot(plate.Pose.Left);
            if (Math.Abs(fromCentre.Dot(plate.Pose.Forward)) > tolerance || Math.Abs(across) > plate.Width / 2 + tolerance) continue;
            if (positions.TrueForAll(p => Math.Abs(p - across) > tolerance)) positions.Add(across);
        }
        return [.. positions.Order()];
    }

    /// <summary>The positions of <see cref="TrackEnds"/> on the plate with <paramref name="plateId"/> that none of its exits' end profiles meet.</summary>
    public static IReadOnlyList<double> FreeTrackEnds(ModuleDrawing drawing, int plateId, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(endProfiles);
        if (drawing.EndPlate(plateId) is not { } plate) return [];
        var taken = drawing.ExitsOn(plateId)
            .SelectMany(exit => exit.EndProfileFrom(endProfiles)?.Oriented(exit.Orientation).Tracks.Select(t => exit.PlateOffset + t.Offset) ?? [])
            .ToList();
        return [.. TrackEnds(drawing, plate).Where(p => taken.TrueForAll(t => Math.Abs(t - p) > FitTolerances.Default.Joint))];
    }

    /// <summary>
    /// The end profiles among <paramref name="candidates"/> that fit the free track ends on the plate with
    /// <paramref name="plateId"/>, each where and which way round it fits; those meeting the most tracks first, then those
    /// within the plate, then those closest to the plate's width.
    /// </summary>
    /// <param name="drawing">The module's drawing.</param>
    /// <param name="plateId">The end plate.</param>
    /// <param name="candidates">The end profiles to try, e.g. those of the module's scale in the catalogue.</param>
    /// <param name="endProfiles">Finds the end profiles of the plate's exits.</param>
    public static IReadOnlyList<EndProfileFit> Fits(ModuleDrawing drawing, int plateId, IEnumerable<EndProfile> candidates, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(candidates);
        if (drawing.EndPlate(plateId) is not { } plate) return [];
        var free = FreeTrackEnds(drawing, plateId, endProfiles);
        var fits = new List<EndProfileFit>();
        foreach (var profile in candidates.Where(p => p.Tracks.Count > 0))
        {
            // An end profile with symmetric tracks may still be asymmetric, as one with a sloping side, and lie within the
            // plate only one way round: both are tried, and where both fit in the same place, the one within the plate is
            // kept, or else the one as drawn.
            foreach (var orientation in new[] { ProfileOrientation.Normal, ProfileOrientation.Mirrored })
            {
                var offsets = Offsets(profile, orientation);
                foreach (var position in free)
                {
                    var shift = position - offsets[0];
                    if (Matches(offsets, shift, free) is not { } tracks) continue;
                    var fit = Fit(profile, orientation, shift, tracks, plate);
                    var same = fits.FindIndex(f => f.Profile.Id == profile.Id && Math.Abs(f.PlateOffset - shift) <= FitTolerances.Default.Joint && f.Tracks.Order().SequenceEqual(tracks.Order()));
                    if (same < 0) fits.Add(fit);
                    else if (fit.IsWithinPlate && !fits[same].IsWithinPlate) fits[same] = fit;
                }
            }
        }
        return [.. fits
            .OrderByDescending(f => f.Tracks.Count)
            .ThenByDescending(f => f.IsWithinPlate)
            .ThenBy(f => f.WidthDifference)
            .ThenBy(f => f.Profile.Designation, StringComparer.CurrentCulture)];
    }

    private static List<double> Offsets(EndProfile profile, ProfileOrientation orientation) =>
        [.. profile.Oriented(orientation).Tracks.Select(t => t.Offset).Order()];

    /// <summary>The track ends that the end profile's tracks meet when moved by <paramref name="shift"/>; null unless all of them meet one.</summary>
    private static List<double>? Matches(List<double> offsets, double shift, IReadOnlyList<double> free)
    {
        var matched = new List<double>();
        foreach (var offset in offsets)
        {
            var hit = free.Where(p => !matched.Contains(p) && Math.Abs(p - (offset + shift)) <= FitTolerances.Default.Joint).Cast<double?>().FirstOrDefault();
            if (hit is not { } position) return null;
            matched.Add(position);
        }
        return matched;
    }

    private static EndProfileFit Fit(EndProfile profile, ProfileOrientation orientation, double shift, List<double> tracks, ModuleEndPlate plate)
    {
        var bounds = profile.Oriented(orientation).Outline?.ToPath().Bounds;
        var (left, right) = bounds is { IsEmpty: false } box ? (box.Min.X, box.Max.X) : (0.0, 0.0);
        var isWithin = shift + left >= -plate.Width / 2 - FitTolerances.Default.Joint && shift + right <= plate.Width / 2 + FitTolerances.Default.Joint;
        return new EndProfileFit(profile, orientation, shift, tracks, isWithin, Math.Abs(plate.Width - (right - left)));
    }
}
