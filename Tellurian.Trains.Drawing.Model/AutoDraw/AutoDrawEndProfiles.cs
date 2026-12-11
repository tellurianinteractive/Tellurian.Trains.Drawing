namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>
/// Gives the exits of a module to be auto-drawn from the Module Registry's data their end profiles from a catalogue, so that
/// nothing is guessed (decided 2026-12-10): a registered exit keeps its end profile when the catalogue has it drawn; an exit
/// without one, or with one the catalogue lacks, and a module without registered exits (two exits, one for an end of line),
/// get the default end profile (<see cref="EndProfile.IsDefault"/>) of the module's standard, or of a standard it extends,
/// with the module's number of through tracks. When several such defaults differ in width, the one as wide as the module
/// (<see cref="AutoDrawParameters.Width"/>, within <see cref="WidthTolerance"/>) is taken; when the width tells none, or
/// an exit's end profile isn't drawn, nothing is deduced.
/// </summary>
public static class AutoDrawEndProfiles
{
    /// <summary>
    /// How much the module's width may differ from a default end profile's plate width for it to tell that end profile, mm:
    /// the widths of a scale's end profiles differ by 20 mm or more.
    /// </summary>
    public const double WidthTolerance = 6;

    /// <summary>The labels of the exits given to a module without registered exits, as <see cref="ModuleAutoDraw"/> infers them.</summary>
    public const string EndOfLineLabel = "A";

    /// <inheritdoc cref="EndOfLineLabel"/>
    public const string FirstLabel = "W";

    /// <inheritdoc cref="EndOfLineLabel"/>
    public const string SecondLabel = "E";

    /// <summary>The parameters with every exit's end profile given by its catalogue id, or why they can't be.</summary>
    public static AutoDrawEndProfilesResult Deduce(AutoDrawParameters parameters, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (ModuleAutoDraw.DrawnStandard(parameters.Standard, catalogue) is not { Id: { } standardId } standard)
            return new(parameters, AutoDrawEndProfilesProblem.UnknownStandard, $"The standard {parameters.Standard} isn't in the catalogue.");

        var known = new Dictionary<string, EndProfile>(StringComparer.Ordinal);
        var lacking = new List<AutoDrawExit>();
        foreach (var exit in parameters.Exits.Where(e => !ModuleAutoDraw.IsInternal(e)))
        {
            var profile = (exit.EndProfileId is { } id ? catalogue.FindEndProfile(id) : null)
                ?? (exit.EndProfile is { Length: > 0 } designation ? catalogue.FindEndProfile(designation.Trim(), standard.ScaleName) : null);
            if (profile is null) lacking.Add(exit);
            else if (EndProfileDefaults.Key(profile) is null)
                return new(parameters, AutoDrawEndProfilesProblem.EndProfileNotDrawn, $"The end profile {profile.Designation} of exit {exit.Label} isn't drawn in the catalogue.");
            else known[exit.Label] = profile;
        }
        var hasExits = known.Count + lacking.Count > 0;
        if (hasExits && lacking.Count == 0)
            return new(WithProfiles(parameters, known, null), AutoDrawEndProfilesProblem.None, $"The registered end profiles: {Designations(known.Values)}.");

        var (chosen, problem, message) = Default(parameters, catalogue, standard, standardId);
        if (chosen is null) return new(parameters, problem, message);
        var given = hasExits
            ? WithProfiles(parameters, known, chosen)
            : parameters with
            {
                Exits = parameters.IsEndOfLine
                    ? [Exit(EndOfLineLabel, ExitSide.Undefined, chosen)]
                    : [Exit(FirstLabel, ExitSide.Left, chosen), Exit(SecondLabel, ExitSide.Right, chosen)],
            };
        var what = hasExits
            ? $"{chosen.Designation} for exit(s) {string.Join(", ", lacking.Select(e => e.Label))} without an end profile in the catalogue{(known.Count > 0 ? $"; registered: {Designations(known.Values)}" : "")}"
            : $"{(parameters.IsEndOfLine ? "one exit" : "two exits")} with {chosen.Designation}";
        return new(given, AutoDrawEndProfilesProblem.None, $"{what} ({message}).", chosen);
    }

    // The default end profile of the standard (or one it extends) with the module's number of tracks, told by its width when several.
    private static (EndProfile? Profile, AutoDrawEndProfilesProblem Problem, string Message) Default(AutoDrawParameters parameters, Catalogue catalogue, ModuleStandard standard, Guid standardId)
    {
        if (parameters.NumberOfThroughTracks is not (> 0 and var tracks))
            return (null, AutoDrawEndProfilesProblem.UnknownNumberOfTracks, "The number of through tracks isn't known, so no default end profile can be chosen.");
        var defaults = catalogue.EndProfilesOf(standardId)
            .Where(p => p.IsDefault && EndProfileDefaults.Key(p) is { } key && key.Tracks == tracks && string.Equals(key.Scale, standard.ScaleName, StringComparison.OrdinalIgnoreCase))
            .DistinctBy(p => p.Id)
            .ToList();
        var trackText = tracks == 1 ? "single track" : $"{tracks} tracks";
        if (defaults.Count == 0)
            return (null, AutoDrawEndProfilesProblem.NoDefault, $"{standard.ShortName} has no default end profile for {trackText}.");
        if (defaults.Count == 1)
            return (defaults[0], AutoDrawEndProfilesProblem.None, $"the only default for {trackText} in {standard.ShortName}");
        var widths = string.Join(", ", defaults.Select(p => $"{p.Designation} {EndProfileAnalysis.PlateWidth(p):0} mm"));
        if (parameters.Width is not (> 0 and var width))
            return (null, AutoDrawEndProfilesProblem.SeveralDefaults, $"{standard.ShortName} has several defaults for {trackText} ({widths}), and the module's width isn't known.");
        var asWide = defaults.Where(p => Math.Abs(EndProfileAnalysis.PlateWidth(p) - width) <= WidthTolerance).ToList();
        return asWide is [var only]
            ? (only, AutoDrawEndProfilesProblem.None, $"the default for {trackText} in {standard.ShortName} as wide as the module, {width:0} mm")
            : (null, AutoDrawEndProfilesProblem.SeveralDefaults, $"{standard.ShortName} has several defaults for {trackText} ({widths}), and none is as wide as the module, {width:0} mm.");
    }

    private static AutoDrawParameters WithProfiles(AutoDrawParameters parameters, Dictionary<string, EndProfile> known, EndProfile? fallback) =>
        parameters with
        {
            Exits = [.. parameters.Exits.Select(e => ModuleAutoDraw.IsInternal(e) ? e
                : (known.TryGetValue(e.Label, out var profile) ? profile : fallback!) is var given ? e with { EndProfile = given.Designation, EndProfileId = given.Id } : e)],
        };

    private static AutoDrawExit Exit(string label, ExitSide side, EndProfile profile) =>
        new() { Label = label, Direction = side, EndProfile = profile.Designation, EndProfileId = profile.Id };

    private static string Designations(IEnumerable<EndProfile> profiles) => string.Join(", ", profiles.Select(p => p.Designation).Distinct(StringComparer.Ordinal));
}
