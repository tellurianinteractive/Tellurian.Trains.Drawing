using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Drawing.Import;
using Tellurian.Trains.Drawing.Import.Skp;
using Tellurian.Trains.Models.Drawings;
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

    [TestMethod]
    public void TheStandardAndTheEndProfileOfEachPlateAreGiven()
    {
        var profile = new EndProfile { Id = Guid.NewGuid(), Designation = "1F480", Scale = "H0" };
        var other = new EndProfile { Id = Guid.NewGuid(), Designation = "1S280", Scale = "H0" };
        var first = new EndProfile { Id = Guid.NewGuid(), Designation = "1F280", Scale = "H0" };
        var gap = new EndProfile { Id = Guid.NewGuid(), Designation = "2F337", Scale = "H0" };
        var mmm = new ModuleStandard { ShortName = "MMM" };
        var endProfiles = new EndProfiling(mmm,
        [
            new(1, 480, PlateEndProfileOutcome.Given, profile, [], UnmetTracks: 1, Standards: [mmm]),
            new(2, 280.4, PlateEndProfileOutcome.SeveralFit, null, [other, first]),
            new(3, 600, PlateEndProfileOutcome.NoneFits, null, []),
            new(4, 600, PlateEndProfileOutcome.Given, gap, [], Standards: [mmm], IsByTrackGap: true),
        ]);

        var lines = ConversionReport.Describe(Station, Imported(480, 280.4, 600, 600), endProfiles);

        CollectionAssert.AreEqual(new[]
        {
            "  Standard MMM.",
            "  End plate 1, 480 mm (MMM): 1F480 (1 track on the plate is left without an end profile).",
            "  - End plate 2, 280 mm: 1F280, 1S280 fit, and not one of them is the default.",
            "  - End plate 3, 600 mm: no end profile fits its tracks and width.",
            "  End plate 4, 600 mm (MMM): 2F337, by the track gap: not as wide as the plate.",
        }, lines.Skip(1).Take(5).ToArray());
        Assert.EndsWith("give the missing end profiles in Module Draw.", lines[^1]);
    }

    [TestMethod]
    public void AModuleWithAllItsEndProfilesIsToBeChecked()
    {
        var profile = new EndProfile { Id = Guid.NewGuid(), Designation = "1A00H", Scale = "H0" };
        var endProfiles = new EndProfiling(new ModuleStandard { ShortName = "FREMO/H0-RE" }, [new(1, 500, PlateEndProfileOutcome.Given, profile, [])]);

        var lines = ConversionReport.Describe(Station, Imported(500), endProfiles);

        Assert.EndsWith("check the drawing in Module Draw.", lines[^1]);
    }

    [TestMethod]
    public void WithoutAStandardTheUserIsToGiveIt()
    {
        var lines = ConversionReport.Describe(Station, Imported(765, 765), new EndProfiling(null, [new(1, 765, PlateEndProfileOutcome.NoneFits, null, [])]));

        Assert.AreEqual("  - The module's standard isn't known: give it in Module Draw.", lines[1], StringComparer.Ordinal);
    }

    [TestMethod]
    public void WithoutTheScaleInTheCatalogueNoEndProfilesAreGiven()
    {
        var lines = ConversionReport.Describe(Station, Imported(765), new EndProfiling(null, []));

        Assert.AreEqual("  - The catalogue hasn't got the module's scale, so the end plates have no end profiles.", lines[1], StringComparer.Ordinal);
    }

    /// <summary>An imported module with end plates of <paramref name="widths"/>.</summary>
    private static SkpImportResult Imported(params double[] widths) => new()
    {
        Import = new()
        {
            Findings = [],
            Module = new Module
            {
                Name = "Station",
                Drawing = new ModuleDrawing { EndPlates = [.. widths.Select((w, i) => new ModuleEndPlate { Id = i + 1, Pose = Pose.Origin, Width = w })] },
            },
        },
    };
}
