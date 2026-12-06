using System.Globalization;
using Tellurian.Trains.Drawing.Import;
using Tellurian.Trains.Drawing.Import.Skp;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>What the user should know about the conversion of a file, as lines of text.</summary>
internal static class ConversionReport
{
    /// <summary>A model deeper than this, millimetres, is 3D: its edges below the top are seen from above too.</summary>
    public const double FlatDepth = 1;

    /// <summary>The lines about the conversion of <paramref name="conversion"/>, the first of them saying how it went.</summary>
    public static IReadOnlyList<string> Describe(Conversion conversion, SkpImportResult result)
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
            lines.Add($"  {drawing.EndPlates.Count} end plates, {drawing.Sections.Count} sections, {drawing.TrackElements.Count(e => e is FlexTrack)} tracks, {drawing.OperatorSpaces.Count} work areas; give the end profiles in Module Draw.");
        }
        return lines;
    }

    private static string Describe(ImportFinding finding) =>
        finding.At is { } at
            ? string.Create(CultureInfo.InvariantCulture, $"  - {finding.Message} (at {at.X:0}, {at.Y:0} mm)")
            : $"  - {finding.Message}";
}
