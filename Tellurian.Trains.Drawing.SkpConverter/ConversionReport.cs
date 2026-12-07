using System.Globalization;
using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Drawing.Import;
using Tellurian.Trains.Drawing.Import.Skp;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>What the user should know about the conversion of a file, as lines of text.</summary>
internal static class ConversionReport
{
    /// <summary>A model deeper than this, millimetres, is 3D: its edges below the top are seen from above too.</summary>
    public const double FlatDepth = 1;

    /// <summary>The lines about the conversion of <paramref name="conversion"/>, the first of them saying how it went.</summary>
    /// <param name="conversion">The file converted.</param>
    /// <param name="result">What was read and recognised.</param>
    /// <param name="endProfiles">The end profiles given from a catalogue; null without one.</param>
    public static IReadOnlyList<string> Describe(Conversion conversion, SkpImportResult result, EndProfiling? endProfiles = null)
    {
        ArgumentNullException.ThrowIfNull(conversion);
        ArgumentNullException.ThrowIfNull(result);
        var lines = new List<string>
        {
            result.Import.IsImported ? $"{conversion.Source} → {conversion.Target}" : $"{conversion.Source}: no module recognised",
        };
        if (result.SketchUpVersion is { } version) lines.Add($"  {version}");
        if (result.IsMoreRecentThanApi)
            lines.Add("  ! The file is from a later SketchUp than the SketchUp API used: what it doesn't know is left out.");
        if (result.Depth > FlatDepth)
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"  ! A 3D model, {result.Depth:0} mm deep: it is seen from above, with what is below the top; check the drawing."));
        lines.AddRange(result.Import.Findings.Select(Describe));
        if (result.Import.Module is { } module)
        {
            var drawing = module.Drawing;
            if (endProfiles is not null) lines.AddRange(Describe(endProfiles, drawing));
            var next = endProfiles?.IsComplete == true ? "check the drawing in Module Draw" : "give the missing end profiles in Module Draw";
            lines.Add($"  {drawing.EndPlates.Count} end plates, {drawing.Sections.Count} sections, {drawing.TrackElements.Count(e => e is FlexTrack)} tracks, {drawing.OperatorSpaces.Count} work areas; {next}.");
        }
        return lines;
    }

    /// <summary>The module's standard and the end profile of each end plate.</summary>
    private static IEnumerable<string> Describe(EndProfiling endProfiles, ModuleDrawing drawing)
    {
        if (endProfiles.Standard is not { } standard)
        {
            var widths = string.Join(", ", drawing.EndPlates.Select(p => Millimetres(p.Width)).Distinct());
            yield return $"  - The standard couldn't be told from the widths of the end plates ({widths} mm), so they have no end profiles.";
            yield break;
        }
        yield return $"  Standard {standard.ShortName}, from the widths of the end plates.";
        foreach (var plate in endProfiles.Plates)
        {
            var name = $"End plate {plate.PlateId}, {Millimetres(plate.Width)} mm";
            yield return plate.Outcome switch
            {
                PlateEndProfileOutcome.Given => $"  {name}: {plate.Profile!.Designation}{Unmet(plate)}.",
                PlateEndProfileOutcome.AlreadyGiven => $"  {name}: has an end profile.",
                PlateEndProfileOutcome.SeveralFit => $"  - {name}: {string.Join(", ", plate.Fitting.Select(p => p.Designation).Order(StringComparer.Ordinal))} fit{Unmet(plate)}, and not one of them is the default.",
                _ => $"  - {name}: no end profile of {standard.ShortName} fits its tracks and width.",
            };
        }
    }

    /// <summary>The tracks on the plate that the end profile doesn't meet, if any.</summary>
    private static string Unmet(PlateEndProfile plate) => plate.UnmetTracks switch
    {
        0 => "",
        1 => " (1 track on the plate is left without an end profile)",
        var n => $" ({n} tracks on the plate are left without an end profile)",
    };

    private static string Millimetres(double value) => value.ToString("0", CultureInfo.InvariantCulture);

    private static string Describe(ImportFinding finding) =>
        finding.At is { } at
            ? string.Create(CultureInfo.InvariantCulture, $"  - {finding.Message} (at {at.X:0}, {at.Y:0} mm)")
            : $"  - {finding.Message}";
}
