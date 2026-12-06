using Tellurian.Trains.Drawing.Import;
using Tellurian.Trains.Drawing.Import.Skp;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.SkpConverter.Tests;

[TestClass]
public sealed class ConversionReportTests
{
    private static readonly string[] FailedLines = [@"C:\skp\Station.skp: no module recognised", "  SketchUp 18.0.16975", "  - No closed outline of a module was found."];
    private static readonly Conversion Station = new(@"C:\skp\Station.skp", @"C:\out\Station.module.json");

    [TestMethod]
    public void AFailedFileSaysSoWithItsFindings()
    {
        var result = new SkpImportResult
        {
            Import = new() { Findings = [new(ImportFindingCode.NoOutline, "No closed outline of a module was found.")] },
            SketchUpVersion = "SketchUp 18.0.16975",
        };

        var lines = ConversionReport.Describe(Station, result);

        CollectionAssert.AreEqual(FailedLines, lines.ToArray());
    }

    [TestMethod]
    public void A3DModelAndALaterVersionAreWarnedOfAndFindingsGiveWhere()
    {
        var result = new SkpImportResult
        {
            Import = new() { Findings = [new(ImportFindingCode.PossibleTurntable, "A circle.") { At = new Point(12.4, -3.6) }] },
            Depth = 85,
            IsMoreRecentThanApi = true,
        };

        var lines = ConversionReport.Describe(Station, result);

        Assert.HasCount(4, lines);
        Assert.StartsWith("  ! The file is from a later SketchUp", lines[1]);
        Assert.StartsWith("  ! A 3D model, 85 mm deep:", lines[2]);
        Assert.AreEqual("  - A circle. (at 12, -4 mm)", lines[3], StringComparer.Ordinal);
    }
}
