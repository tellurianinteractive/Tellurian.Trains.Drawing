
namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>
/// Draws a module from the data the Module Registry has (spec MD-20, ModuleDrawing §8).
/// UI-independent, so the Registry can run it on its server and store the module JSON.
/// </summary>
public static class ModuleAutoDraw
{
    /// <summary>Recorded on every auto-drawn drawing.</summary>
    public const string GeneratorVersion = "1.3";

    /// <summary>The Registry end profile designation for joints between sections.</summary>
    public const string InternalEndProfile = "Internal";

    /// <summary>Distance from a buffer stop to the back edge of an end-of-line module, mm.</summary>
    public const double BufferStopMargin = 50;

    /// <summary>Gap between provisionally placed junction exits, beyond their plate width, mm.</summary>
    public const double ProvisionalExitGap = 100;

    /// <summary>
    /// The straight track each end profile track gets from the end plate into a module drawn without through tracks, when the
    /// parameters don't say, mm: the piece of track soldered at the end plate.
    /// </summary>
    public const double DefaultEndTrackLength = 20;

    /// <summary>The straight track from the end plates of a module drawn without through tracks (<see cref="AutoDrawParameters.EndTrackLength"/>), mm.</summary>
    public static double EndTrackLength(AutoDrawParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.EndTrackLength is > 0 and var length ? length : DefaultEndTrackLength;
    }

    /// <summary>Reverse-curve radius when the standard has none, mm.</summary>
    public const double FallbackReverseCurveRadius = 1000;

    /// <summary>
    /// The exits of <paramref name="parameters"/> that have an end plate of their own, not joints between sections and not
    /// exits on another exit's plate (<see cref="SharesPlate"/>), in their order: the n:th of them is drawn on the end plate
    /// with id n (<see cref="PlateId"/>).
    /// </summary>
    public static IReadOnlyList<AutoDrawExit> PlateExits(AutoDrawParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return [.. parameters.Exits.Where(e => !IsInternal(e) && !SharesPlate(parameters, e))];
    }

    /// <summary>The id of the end plate that the n:th (from 0) of the <see cref="PlateExits"/> is drawn on.</summary>
    public static int PlateId(int index) => index + 1;

    /// <summary>The exit of <paramref name="parameters"/> with the end plate <paramref name="plateId"/> of its own; null when there is none.</summary>
    public static AutoDrawExit? ExitOnPlate(AutoDrawParameters parameters, int plateId) =>
        PlateExits(parameters).ElementAtOrDefault(plateId - 1);

    /// <summary>
    /// All the exits of <paramref name="parameters"/> on the end plate <paramref name="plateId"/>: the one it belongs to
    /// first, then those placed beside it (<see cref="AutoDrawExit.OnPlateOf"/>), in their order; none when there is no such plate.
    /// </summary>
    public static IReadOnlyList<AutoDrawExit> ExitsOnPlate(AutoDrawParameters parameters, int plateId) =>
        ExitOnPlate(parameters, plateId) is { } owner
            ? [owner, .. parameters.Exits.Where(e => e.OnPlateOf == owner.Label && SharesPlate(parameters, e))]
            : [];

    /// <summary>
    /// Whether <paramref name="exit"/> is on the end plate of another exit (<see cref="AutoDrawExit.OnPlateOf"/>): that exit
    /// is among the parameters' exits, has a plate of its own and isn't a joint between sections. An exit that refers to
    /// any other is drawn on a plate of its own.
    /// </summary>
    public static bool SharesPlate(AutoDrawParameters parameters, AutoDrawExit exit)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(exit);
        return !IsInternal(exit) && exit.OnPlateOf is { } label && label != exit.Label
            && parameters.Exits.Any(o => o.Label == label && o.OnPlateOf is null && !IsInternal(o));
    }

    /// <summary>Whether <paramref name="exit"/> is a joint between sections: it has the end profile <see cref="InternalEndProfile"/>.</summary>
    public static bool IsInternal(AutoDrawExit exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        return exit.EndProfileId is null && string.Equals(exit.EndProfile.Trim(), InternalEndProfile, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The suffix of the Registry's summer standards, drawn as <see cref="SummerBaseStandard"/> with an add-on when the catalogue hasn't got them.</summary>
    public const string SummerSuffix = "/SSM";

    /// <summary>The standard a summer standard (<see cref="SummerSuffix"/>) is drawn as.</summary>
    public const string SummerBaseStandard = "MMM-2R";

    /// <summary>Whether the standard <paramref name="name"/> is a summer standard, drawn as <see cref="SummerBaseStandard"/>.</summary>
    public static bool IsSummerStandard(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Trim().EndsWith(SummerSuffix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The standard of <paramref name="catalogue"/> a module of the standard <paramref name="name"/> is drawn in: the one of
    /// that name, or for a summer standard the catalogue hasn't got (<see cref="IsSummerStandard"/>), <see cref="SummerBaseStandard"/>;
    /// null when it has none of them.
    /// </summary>
    public static ModuleStandard? DrawnStandard(string name, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(catalogue);
        return catalogue.FindStandard(name.Trim()) ?? (IsSummerStandard(name) ? catalogue.FindStandard(SummerBaseStandard) : null);
    }

    /// <summary>Whether a module of the standard <paramref name="name"/> is drawn as <see cref="SummerBaseStandard"/> with an add-on: a summer standard <paramref name="catalogue"/> hasn't got.</summary>
    public static bool IsMappedSummerStandard(string name, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(catalogue);
        return IsSummerStandard(name) && catalogue.FindStandard(name.Trim()) is null;
    }

    /// <summary>Draws a module from <paramref name="parameters"/>, with end profiles and standards from <paramref name="catalogue"/>.</summary>
    /// <returns>The drawn module, if any, its status and notes about assumptions and problems.</returns>
    public static AutoDrawResult Create(AutoDrawParameters parameters, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(catalogue);
        return new AutoDrawGenerator(parameters, catalogue).Run();
    }
}
