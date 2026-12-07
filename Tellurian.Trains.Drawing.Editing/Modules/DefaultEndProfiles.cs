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
public sealed record PlateEndProfile(int PlateId, double Width, PlateEndProfileOutcome Outcome, EndProfile? Profile, IReadOnlyList<EndProfile> Fitting, int UnmetTracks = 0);

/// <summary>A module with the end profiles <see cref="DefaultEndProfiles.Apply"/> gave it, and what happened at each plate.</summary>
public sealed record DefaultEndProfilesResult(ModuleFileContent Content, IReadOnlyList<PlateEndProfile> Plates);

/// <summary>
/// Gives the end plates of a module whose tracks are drawn, as an imported one, the end profiles of its standard that fit
/// them: those within the plate and as wide as it whose tracks meet the most of the tracks that end on it
/// (<see cref="EndProfileFitting"/>). A track an end profile doesn't meet may go on into a neighbouring module without one. Where several fit, the default of them is given (<see cref="EndProfile.IsDefault"/>); where none
/// fits, or several fit and not one of them is the default, the plate is left without one, for the user to give.
/// The standard can be told from the plates' widths (<see cref="StandardOf"/>).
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
    /// The standard of <paramref name="scale"/> that the end plates of <paramref name="drawing"/> show by their widths: the
    /// one whose own drawn end profiles are as wide as one or more of the plates, when no plate is as wide as the end
    /// profiles of another; null when no standard's end profiles are as wide as a plate, or several are.
    /// </summary>
    /// <param name="drawing">The module's drawing, with its end plates.</param>
    /// <param name="catalogue">The catalogue with the standards and their end profiles.</param>
    /// <param name="scale">The short name of the module's scale, e.g. "H0".</param>
    public static ModuleStandard? StandardOf(ModuleDrawing drawing, Catalogue catalogue, string scale)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(catalogue);
        var matching = catalogue.Standards
            .Where(s => s.Id is not null && string.Equals(s.ScaleName, scale, StringComparison.OrdinalIgnoreCase))
            .Where(s => drawing.EndPlates.Any(plate => OwnWidths(catalogue, s.Id!.Value).Any(w => Math.Abs(w - plate.Width) <= WidthTolerance)))
            .ToList();
        return matching is [var only] ? only : null;
    }

    /// <summary>
    /// Gives each end plate of the module in <paramref name="content"/> without an end profile the one of
    /// <paramref name="standard"/> that fits it, and the module the standard when it has none.
    /// </summary>
    public static DefaultEndProfilesResult Apply(ModuleFileContent content, Catalogue catalogue, ModuleStandard standard)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(standard);
        if (content.Module.Standard is null) content = content with { Module = content.Module.With(m => m.Standard = standard) };
        var candidates = standard.Id is { } id ? catalogue.EndProfilesOf(id).WithOutline().ToList() : [];
        var plates = new List<PlateEndProfile>();
        foreach (var plate in content.Module.Drawing.EndPlates.ToList())
        {
            var drawing = content.Module.Drawing;
            if (drawing.ExitsOn(plate.Id).Count > 0)
            {
                plates.Add(new(plate.Id, plate.Width, PlateEndProfileOutcome.AlreadyGiven, null, []));
                continue;
            }
            EndProfile? lookup(Guid profileId) => content.FindEndProfile(profileId) ?? catalogue.FindEndProfile(profileId);
            var free = EndProfileFitting.FreeTrackEnds(drawing, plate.Id, lookup).Count;
            var possible = EndProfileFitting.Fits(drawing, plate.Id, candidates, lookup)
                .Where(f => f.IsWithinPlate && f.WidthDifference <= WidthTolerance)
                .ToList();
            var most = possible.Select(f => f.Tracks.Count).DefaultIfEmpty().Max();
            var fits = possible.Where(f => f.Tracks.Count == most).ToList();
            var unmet = free - most;
            var fitting = fits.Select(f => f.Profile).DistinctBy(p => p.Id).ToList();
            if (fitting.Count == 0)
            {
                plates.Add(new(plate.Id, plate.Width, PlateEndProfileOutcome.NoneFits, null, []));
                continue;
            }
            if (EndProfileDefaults.Choose(fitting) is not { } chosen)
            {
                plates.Add(new(plate.Id, plate.Width, PlateEndProfileOutcome.SeveralFit, null, fitting, unmet));
                continue;
            }
            var given = ModuleEnds.AddFittedEndProfile(plate.Id, fits.First(f => f.Profile.Id == chosen.Id), catalogue).Apply(content);
            var isGiven = given.Module.Drawing.ExitsOn(plate.Id).Count > 0;
            if (isGiven) content = given;
            plates.Add(new(plate.Id, plate.Width, isGiven ? PlateEndProfileOutcome.Given : PlateEndProfileOutcome.NoneFits, isGiven ? chosen : null, [], isGiven ? unmet : 0));
        }
        return new(content, plates);
    }

    /// <summary>The plate widths of the drawn end profiles that belong to the standard itself, not to one it extends.</summary>
    private static IEnumerable<double> OwnWidths(Catalogue catalogue, Guid standardId) =>
        catalogue.EndProfiles.WithOutline()
            .Where(p => p.Standards.Any(s => s.Id == standardId))
            .Select(EndProfileAnalysis.PlateWidth);
}
