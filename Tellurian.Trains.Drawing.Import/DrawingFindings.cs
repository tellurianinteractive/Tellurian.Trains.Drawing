using System.Globalization;
using Tellurian.Trains.Drawing.Import.Dxf;

namespace Tellurian.Trains.Drawing.Import;

/// <summary>What every import reports about the file it reads, before what it finds in the drawing.</summary>
internal static class DrawingFindings
{
    /// <summary>Units taken to be millimetres, and the kinds of entities left out.</summary>
    public static List<ImportFinding> Of(CadDrawing drawing)
    {
        var findings = new List<ImportFinding>();
        if (!drawing.HasUnits) findings.Add(new(ImportFindingCode.UnitsAssumed, "The file doesn't state its units; they are taken to be millimetres."));
        if (drawing.IgnoredEntities.Count > 0)
        {
            var ignored = string.Join(", ", drawing.IgnoredEntities.OrderBy(i => i.Key, StringComparer.Ordinal).Select(i => string.Create(CultureInfo.InvariantCulture, $"{i.Value} {i.Key}")));
            findings.Add(new(ImportFindingCode.EntitiesIgnored, $"Left out: {ignored}.") { Count = drawing.IgnoredEntities.Values.Sum() });
        }
        return findings;
    }
}
