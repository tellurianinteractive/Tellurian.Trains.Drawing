using Tellurian.Trains.Drawing.Editing.Commands;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that change a module's ends and shape (<see cref="ModuleRedraw"/>): another end profile at an exit,
/// an end plate turned the other side out, or the curve turning the other way. A change that can't be made leaves
/// the module as it was.
/// </summary>
public static class ModuleEnds
{
    /// <summary>Gives exit <paramref name="exitLabel"/> the end profile <paramref name="profile"/>, redrawing the module.</summary>
    public static IEditCommand<ModuleFileContent> SetEndProfile(string exitLabel, EndProfile profile, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Change end profile", content => ModuleRedraw.WithEndProfile(content, exitLabel, profile, catalogue) ?? content);

    /// <summary>
    /// Gives the end plate with <paramref name="plateId"/> the end profile <paramref name="profile"/>, or takes its end profile
    /// away when it is null, redrawing the module. The plate keeps its width.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetPlateEndProfile(int plateId, EndProfile? profile, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>(profile is null ? "Remove end profile" : "Change end profile", content => ModuleRedraw.WithPlateEndProfile(content, plateId, profile, catalogue) ?? content);

    /// <summary>
    /// Moves the end profile on the end plate with <paramref name="plateId"/> along it, so that its centre line is
    /// <paramref name="fromLeftCorner"/> mm from the plate's left corner as seen from outside, redrawing the module.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetPlateOffset(int plateId, double fromLeftCorner, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Move end profile", content =>
            content.Module.Drawing.EndPlate(plateId) is { } plate
                ? ModuleRedraw.WithPlateOffset(content, plateId, fromLeftCorner - plate.Width / 2, catalogue) ?? content
                : content);

    /// <summary>
    /// How far the centre line of <paramref name="exit"/>'s end profile is from the left corner of its drawn end plate, as
    /// seen from outside, mm; null when it isn't on a drawn plate.
    /// </summary>
    public static double? FromLeftCorner(ModuleDrawing drawing, ModuleExit exit)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(exit);
        return exit.PlateId is { } id && drawing.EndPlate(id) is { } plate ? exit.PlateOffset + plate.Width / 2 : null;
    }

    /// <summary>Turns the end plate at exit <paramref name="exitLabel"/> the other side out.</summary>
    public static IEditCommand<ModuleFileContent> FlipEnd(string exitLabel) =>
        new EditCommand<ModuleFileContent>("Flip end profile", content => ModuleRedraw.WithEndFlipped(content, exitLabel) ?? content);

    /// <summary>Makes the curve turn the other way, redrawing the module.</summary>
    public static IEditCommand<ModuleFileContent> FlipCurve(Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Flip curve", content => ModuleRedraw.WithCurveFlipped(content, catalogue) ?? content);
}
