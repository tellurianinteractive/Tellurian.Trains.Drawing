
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

    /// <summary>Reverse-curve radius when the standard has none, mm.</summary>
    public const double FallbackReverseCurveRadius = 1000;

    /// <summary>
    /// The exits of <paramref name="parameters"/> that are drawn as exits or end plates, not as joints between sections, in
    /// their order: the n:th of them is drawn on the end plate with id n (<see cref="PlateId"/>).
    /// </summary>
    public static IReadOnlyList<AutoDrawExit> PlateExits(AutoDrawParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return [.. parameters.Exits.Where(e => !IsInternal(e))];
    }

    /// <summary>The id of the end plate that the n:th (from 0) of the <see cref="PlateExits"/> is drawn on.</summary>
    public static int PlateId(int index) => index + 1;

    /// <summary>The exit of <paramref name="parameters"/> drawn on the end plate with <paramref name="plateId"/>; null when there is none.</summary>
    public static AutoDrawExit? ExitOnPlate(AutoDrawParameters parameters, int plateId) =>
        PlateExits(parameters).ElementAtOrDefault(plateId - 1);

    /// <summary>Whether <paramref name="exit"/> is a joint between sections: it has the end profile <see cref="InternalEndProfile"/>.</summary>
    public static bool IsInternal(AutoDrawExit exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        return exit.EndProfileId is null && string.Equals(exit.EndProfile.Trim(), InternalEndProfile, StringComparison.OrdinalIgnoreCase);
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
