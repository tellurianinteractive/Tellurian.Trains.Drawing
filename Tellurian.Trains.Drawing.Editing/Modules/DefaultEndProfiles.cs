namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>What happened at an end plate when end profiles were given by <see cref="DefaultEndProfiles"/>.</summary>
public enum PlateEndProfileOutcome
{
    /// <summary>The plate already had an end profile, and was left as it was.</summary>
    AlreadyGiven,

    /// <summary>One end profile fitted, or one of several fitting was the default, and it was given.</summary>
    Given,

    /// <summary>No end profile of the standard fits the tracks and the width of the plate.</summary>
    NoneFits,

    /// <summary>Several end profiles fit, and not exactly one of them is the default (<see cref="EndProfile.IsDefault"/>).</summary>
    SeveralFit,
}

/// <summary>What <see cref="DefaultEndProfiles.Apply"/> did at an end plate.</summary>
/// <param name="PlateId">The end plate.</param>
/// <param name="Width">The plate's width, mm.</param>
/// <param name="Outcome">What happened.</param>
/// <param name="Profile">The end profile given, for <see cref="PlateEndProfileOutcome.Given"/>.</param>
/// <param name="Fitting">The end profiles that fit, for <see cref="PlateEndProfileOutcome.SeveralFit"/>.</param>
/// <param name="UnmetTracks">
/// How many tracks end on the plate that the end profile given, or those that fit, don't meet: tracks that go on into a
/// neighbouring module without an end profile, or that need another end profile beside it.
/// </param>
/// <param name="Standards">The standards the plate's width and track gaps point to (<see cref="DefaultEndProfiles.StandardsOf"/>).</param>
/// <param name="IsByTrackGap">
/// The end profile given, or those that fit, aren't as wide as the plate, but have its double track gap
/// (<see cref="DefaultEndProfiles.Apply"/>).
/// </param>
public sealed record PlateEndProfile(int PlateId, double Width, PlateEndProfileOutcome Outcome, EndProfile? Profile, IReadOnlyList<EndProfile> Fitting, int UnmetTracks = 0, IReadOnlyList<ModuleStandard>? Standards = null, bool IsByTrackGap = false)
{
    /// <summary>The standards the plate's width and track gaps point to; empty when none.</summary>
    public IReadOnlyList<ModuleStandard> Standards { get; init; } = Standards ?? [];
}

/// <summary>A module with the end profiles <see cref="DefaultEndProfiles.Apply"/> gave it, and what happened at each plate.</summary>
public sealed record DefaultEndProfilesResult(ModuleFileContent Content, IReadOnlyList<PlateEndProfile> Plates);

/// <summary>
/// Gives the end plates of a module whose tracks are drawn, as an imported one, the end profiles of the module's scale
/// that fit them, each plate on its own: a module may join two standards, such as a 337 mm MMM plate and a 546 mm FREMO
/// plate. The end profiles that fit a plate are those within it and as wide as it whose tracks meet the most of the
/// tracks that end on it (<see cref="EndProfileFitting"/>), which tells the track gaps of the standards apart. A track an
/// end profile doesn't meet may go on into a neighbouring module without one. Where several fit, those of the standards
/// the plate's width and track gaps point to (<see cref="StandardsOf"/>) are kept, and of them the default is given
/// (<see cref="EndProfile.IsDefault"/>). Where no end profile as wide as the plate fits, the double track end profiles
/// of the standards the plate's track gaps point to that fit within the plate and meet all its tracks are taken instead,
/// the widest of them:
/// plates are often drawn wider or narrower than the standard's end profiles, while the gap between the tracks tells the
/// standard (such as 46 mm in FREMO H0 and 57 mm in MMM). Where none fits, or several fit and not one of them is the
/// default, the plate is left without one, for the user to give.
/// </summary>
public static class DefaultEndProfiles
{
    /// <summary>
    /// How much an end profile's width may differ from its plate's, mm: plates in drawings made by hand are seldom drawn
    /// to the millimetre (Kristineberg's are 3–5 mm wider than its end profiles), while the widths of a scale's end
    /// profiles differ by 20 mm or more.
    /// </summary>
    public const double WidthTolerance = 6;

    /// <summary>
    /// The standards of <paramref name="scale"/> that <paramref name="plate"/> points to: those whose own drawn end profiles
    /// are as wide as the plate, and those whose own double track end profiles have the gap between two neighbouring
    /// tracks that end on it (such as 46 mm in FREMO H0 and 57 mm in MMM). When both point to some standards, those that
    /// both point to; empty when nothing points to any.
    /// </summary>
    /// <param name="drawing">The module's drawing, with its end plates and tracks.</param>
    /// <param name="plate">The end plate.</param>
    /// <param name="catalogue">The catalogue with the standards and their end profiles.</param>
    /// <param name="scale">The short name of the module's scale, e.g. "H0".</param>
    public static IReadOnlyList<ModuleStandard> StandardsOf(ModuleDrawing drawing, ModuleEndPlate plate, Catalogue catalogue, string scale)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(plate);
        ArgumentNullException.ThrowIfNull(catalogue);
        var standards = StandardsOfScale(catalogue, scale);
        var byWidth = standards.Where(s => OwnProfiles(catalogue, s.Id!.Value).Any(p => Math.Abs(EndProfileAnalysis.PlateWidth(p) - plate.Width) <= WidthTolerance)).ToList();
        var byGap = GapStandards(drawing, plate, catalogue, standards);
        if (byWidth.Count == 0) return byGap;
        if (byGap.Count == 0) return byWidth;
        var both = byWidth.Intersect(byGap).ToList();
        return both.Count > 0 ? both : [.. byWidth.Union(byGap)];
    }

    /// <summary>
    /// Gives each end plate of the module in <paramref name="content"/> without an end profile the one of
    /// <paramref name="scale"/> that fits it. A module without a standard gets <paramref name="standard"/> when given (as
    /// the Module Registry's of the module), else the one standard all its plates point to (by their end profiles, else by their widths and track gaps); with plates of several standards
    /// and none given, it is left without one.
    /// </summary>
    public static DefaultEndProfilesResult Apply(ModuleFileContent content, Catalogue catalogue, string scale, ModuleStandard? standard = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        var standards = StandardsOfScale(catalogue, scale);
        var candidates = standards.SelectMany(s => OwnProfiles(catalogue, s.Id!.Value)).DistinctBy(p => p.Id).ToList();
        var plates = new List<PlateEndProfile>();
        foreach (var plate in content.Module.Drawing.EndPlates.ToList())
        {
            var drawing = content.Module.Drawing;
            var pointedTo = StandardsOf(drawing, plate, catalogue, scale);
            if (drawing.ExitsOn(plate.Id).Count > 0)
            {
                plates.Add(new(plate.Id, plate.Width, PlateEndProfileOutcome.AlreadyGiven, null, [], Standards: pointedTo));
                continue;
            }
            EndProfile? lookup(Guid profileId) => content.FindEndProfile(profileId) ?? catalogue.FindEndProfile(profileId);
            var free = EndProfileFitting.FreeTrackEnds(drawing, plate.Id, lookup).Count;
            var all = EndProfileFitting.Fits(drawing, plate.Id, candidates, lookup).Where(f => f.IsWithinPlate).ToList();
            var (fits, most) = Most(all.Where(f => f.WidthDifference <= WidthTolerance));
            var byGap = fits.Count == 0;
            if (byGap)
            {
                // No end profile as wide as the plate: the double track ones of the standards its track gaps point to that meet all
                // its tracks, the widest of them. Not on a plate with more tracks, as of a station, where it would be a guess.
                var byGapStandards = GapStandards(drawing, plate, catalogue, standards);
                (fits, most) = Most(all.Where(f => f.Tracks.Count >= 2 && f.Tracks.Count == free && f.Profile.Standards.Any(s => byGapStandards.Exists(g => g.Id == s.Id))));
                var widest = fits.Select(f => EndProfileAnalysis.PlateWidth(f.Profile)).DefaultIfEmpty().Max();
                fits = [.. fits.Where(f => EndProfileAnalysis.PlateWidth(f.Profile) >= widest - FitTolerances.Default.Joint)];
            }
            var ofPointedTo = fits.Where(f => f.Profile.Standards.Any(s => pointedTo.Any(p => p.Id == s.Id))).ToList();
            if (ofPointedTo.Count > 0) fits = ofPointedTo;
            var unmet = free - most;
            var fitting = fits.Select(f => f.Profile).DistinctBy(p => p.Id).ToList();
            if (fitting.Count == 0)
            {
                plates.Add(new(plate.Id, plate.Width, PlateEndProfileOutcome.NoneFits, null, [], Standards: pointedTo));
                continue;
            }
            if (EndProfileDefaults.Choose(fitting) is not { } chosen)
            {
                plates.Add(new(plate.Id, plate.Width, PlateEndProfileOutcome.SeveralFit, null, fitting, unmet, pointedTo, byGap));
                continue;
            }
            var given = ModuleEnds.AddFittedEndProfile(plate.Id, fits.First(f => f.Profile.Id == chosen.Id), catalogue).Apply(content);
            var isGiven = given.Module.Drawing.ExitsOn(plate.Id).Count > 0;
            if (isGiven) content = given;
            plates.Add(new(plate.Id, plate.Width, isGiven ? PlateEndProfileOutcome.Given : PlateEndProfileOutcome.NoneFits, isGiven ? chosen : null, [], isGiven ? unmet : 0, pointedTo, isGiven && byGap));
        }
        if (content.Module.Standard is null && (standard ?? StandardOfModule(plates, standards)) is { } moduleStandard)
            content = content with { Module = content.Module.With(m => m.Standard = moduleStandard) };
        return new(content, plates);
    }

    // The one standard of all plates: of the end profile given to a plate, else what the plate points to; null for none or several.
    private static ModuleStandard? StandardOfModule(IReadOnlyList<PlateEndProfile> plates, IReadOnlyList<ModuleStandard> standards)
    {
        var ofPlates = plates
            .Select(p => p.Profile is { } profile ? standards.Where(s => profile.Standards.Any(ps => ps.Id == s.Id)).ToList() : [.. p.Standards])
            .Where(s => s.Count > 0)
            .ToList();
        if (ofPlates.Count == 0) return null;
        return ofPlates.Aggregate((a, b) => [.. a.Intersect(b)]) is [var only] ? only : null;
    }

    // The standards whose own double track end profiles have the gap between two neighbouring tracks ending on the plate.
    private static List<ModuleStandard> GapStandards(ModuleDrawing drawing, ModuleEndPlate plate, Catalogue catalogue, IReadOnlyList<ModuleStandard> standards)
    {
        var ends = EndProfileFitting.TrackEnds(drawing, plate).Order().ToList();
        var gaps = ends.Zip(ends.Skip(1), (a, b) => b - a).ToList();
        return [.. standards.Where(s => OwnProfiles(catalogue, s.Id!.Value)
            .Where(p => p.Tracks.Count == 2)
            .Any(p => gaps.Exists(g => Math.Abs(Math.Abs(p.Tracks[1].Offset - p.Tracks[0].Offset) - g) <= FitTolerances.Default.Joint)))];
    }

    // The fits meeting the most tracks, and how many they meet.
    private static (List<EndProfileFit> Fits, int Most) Most(IEnumerable<EndProfileFit> fits)
    {
        var list = fits.ToList();
        var most = list.Select(f => f.Tracks.Count).DefaultIfEmpty().Max();
        return ([.. list.Where(f => f.Tracks.Count == most)], most);
    }

    private static List<ModuleStandard> StandardsOfScale(Catalogue catalogue, string scale) =>
        [.. catalogue.Standards.Where(s => s.Id is not null && string.Equals(s.ScaleName, scale, StringComparison.OrdinalIgnoreCase))];

    /// <summary>The drawn end profiles that belong to the standard itself, not to one it extends.</summary>
    private static IEnumerable<EndProfile> OwnProfiles(Catalogue catalogue, Guid standardId) =>
        catalogue.EndProfiles.WithOutline().Where(p => p.Standards.Any(s => s.Id == standardId));
}
