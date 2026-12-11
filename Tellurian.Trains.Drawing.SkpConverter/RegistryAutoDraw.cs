using Tellurian.Trains.Drawing.Model.AutoDraw;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>
/// Draws a line module of the Module Registry from its measures (<see cref="ModuleAutoDraw"/>), with the end profiles
/// <see cref="AutoDrawEndProfiles"/> deduces from the catalogue (decided 2026-12-10). A module is drawn only when nothing
/// had to be guessed: its end profiles are deduced, the auto-draw is <see cref="AutoDrawStatus.Complete"/> without notes that
/// the data contradicts itself, and every end plate has an end profile; otherwise the reason is given and nothing is to be uploaded.
/// </summary>
internal static class RegistryAutoDraw
{
    /// <summary>
    /// What auto-draw notes that the Registry's data contradicts itself, so that drawing the module is a guess: one exit on a
    /// module not flagged as end of line (often a pass-through module with one exit registered) or two on one flagged, and
    /// a number of through tracks other than the end profiles have.
    /// </summary>
    private static readonly AutoDrawNoteCode[] Contradictions = [AutoDrawNoteCode.EndOfLineFlagMismatch, AutoDrawNoteCode.ThroughTracksMismatch];

    /// <summary>The drawing of <paramref name="module"/> from its auto-draw <paramref name="parameters"/>, named by the Registry's id inside.</summary>
    public static RegistryAutoDrawResult Draw(RegistryModule module, AutoDrawParameters parameters, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(catalogue);
        var endProfiles = AutoDrawEndProfiles.Deduce(parameters, catalogue);
        if (!endProfiles.IsDeduced) return new(null, endProfiles, null, $"end profiles not deduced: {endProfiles.Message}");
        var drawing = ModuleAutoDraw.Create(endProfiles.Parameters, catalogue);
        if (drawing.Module is not { } drawn || drawing.Status != AutoDrawStatus.Complete)
            return new(null, endProfiles, drawing, $"not drawn whole ({drawing.Status}): {string.Join(" ", drawing.Notes.Where(n => n.Code != AutoDrawNoteCode.ExitsInferred))}");
        if (drawing.Notes.Where(n => Contradictions.Contains(n.Code)).ToList() is { Count: > 0 } contradictions)
            return new(null, endProfiles, drawing, $"the Registry's data contradicts itself: {string.Join(" ", contradictions)}");
        if (drawn.Drawing.EndPlates.FirstOrDefault(p => drawn.Drawing.ExitsOn(p.Id).Count == 0) is { } bare)
            return new(null, endProfiles, drawing, $"end plate {bare.Id} has no end profile.");
        drawn.ExternalReferences = ExternalReferences.WithModuleRegistryId(drawn.ExternalReferences, ExternalReferences.ModuleId, module.Id);
        return new(ModuleFileContent.Create(drawn, catalogue.FindEndProfile), endProfiles, drawing, null);
    }

    /// <summary>Whether <paramref name="module"/> is one to auto-draw: a line module without a drawing, and without a SketchUp drawing, which is converted instead.</summary>
    public static bool IsToBeDrawn(RegistryModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return !module.HasDrawing && !module.IsStation && !module.HasSkpDrawing;
    }
}
