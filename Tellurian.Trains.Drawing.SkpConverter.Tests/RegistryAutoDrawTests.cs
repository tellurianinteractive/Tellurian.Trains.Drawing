using Tellurian.Trains.Drawing.Model.AutoDraw;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.SkpConverter.Tests;

/// <summary>Auto-drawing the Registry's line modules from their measures, with end profiles from the Registry's catalogue.</summary>
[TestClass]
public sealed class RegistryAutoDrawTests
{
    private static readonly RegistryModule Line = new(1201, "Rakt 1", null, "H0", "FREMO/H0-RE", false, false, false);

    private static AutoDrawParameters Parameters(string standard, int tracks, double? width = null) =>
        new() { Name = "Rakt 1", Standard = standard, Straight = 1000, NumberOfThroughTracks = tracks, Width = width };

    [TestMethod]
    public void AModuleWithDeducedEndProfilesIsDrawnWithTheRegistrysId()
    {
        var result = RegistryAutoDraw.Draw(Line, Parameters("FREMO/H0-RE", 1), TestCatalogue.Instance);

        Assert.IsTrue(result.IsDrawn, result.Reason);
        var module = result.Content!.Module;
        Assert.AreEqual(1201, module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
        Assert.IsTrue(module.Drawing.EndPlates.All(p => module.Drawing.ExitsOn(p.Id).Count == 1));
        Assert.AreSequenceEqual(new[] { "1A00H" }, result.Content.EndProfiles.Select(p => p.Designation));
    }

    [TestMethod]
    public void AModuleWhoseEndProfilesCantBeToldIsNotDrawn()
    {
        var result = RegistryAutoDraw.Draw(Line with { Standard = "MMM-2R" }, Parameters("MMM-2R", 1), TestCatalogue.Instance);

        Assert.IsFalse(result.IsDrawn);
        Assert.IsNull(result.Drawing);
        StringAssert.Contains(result.Reason, "end profiles not deduced", StringComparison.Ordinal);
    }

    [TestMethod]
    public void AModuleThatCantBeDrawnWholeIsNotDrawn()
    {
        var result = RegistryAutoDraw.Draw(Line, Parameters("FREMO/H0-RE", 1) with { IsTurntable = true }, TestCatalogue.Instance);

        Assert.IsFalse(result.IsDrawn);
        Assert.AreEqual(AutoDrawStatus.Check, result.Drawing!.Status);
    }

    [TestMethod]
    public void AModuleWithOneExitThatIsNotAnEndOfLineIsNotDrawn()
    {
        var parameters = Parameters("FREMO/H0-RE", 1) with { Exits = [new() { Label = "A", EndProfile = TestCatalogue.FremoSingleTrack }] };

        var result = RegistryAutoDraw.Draw(Line, parameters, TestCatalogue.Instance);

        Assert.IsFalse(result.IsDrawn);
        StringAssert.Contains(result.Reason, "contradicts", StringComparison.Ordinal);
    }

    [TestMethod]
    public void AModuleWithOtherTracksThanItsEndProfilesIsNotDrawn()
    {
        var single = new AutoDrawExit { Label = "A", EndProfile = TestCatalogue.FremoSingleTrack };
        var parameters = Parameters("FREMO/H0-RE", 2) with { Exits = [single, single with { Label = "B" }] };

        Assert.IsFalse(RegistryAutoDraw.Draw(Line, parameters, TestCatalogue.Instance).IsDrawn);
    }

    [TestMethod]
    [DataRow(false, false, false, true)]
    [DataRow(true, false, false, false)]
    [DataRow(false, true, false, false)]
    [DataRow(false, false, true, false)]
    public void OnlyLineModulesWithoutDrawingsAreAutoDrawn(bool hasDrawing, bool isStation, bool hasSkpDrawing, bool expected) =>
        Assert.AreEqual(expected, RegistryAutoDraw.IsToBeDrawn(Line with { HasDrawing = hasDrawing, IsStation = isStation, HasSkpDrawing = hasSkpDrawing }));
}
