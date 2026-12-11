namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// Giving the modules auto-drawn from the Module Registry's data their end profiles from the defaults of the Registry's
/// catalogue (<see cref="TestCatalogue"/>): FREMO H0 has one single-track default (1A00H, 500 mm) and two double-track ones
/// (2A00H 546 mm, 2E99S 296 mm); MMM, which MMM-2R extends, has three single-track ones (1F280, 1F480, 1F680).
/// </summary>
[TestClass]
public sealed class AutoDrawEndProfilesTests
{
    private const string Mmm2R = "MMM-2R";

    private static AutoDrawParameters Module(string standard, int? tracks, double? width = null, params AutoDrawExit[] exits) =>
        new() { Name = "Test", Standard = standard, Straight = 1000, NumberOfThroughTracks = tracks, Width = width, Exits = exits };

    private static AutoDrawExit Exit(string label, string endProfile) => new() { Label = label, EndProfile = endProfile };

    private static AutoDrawEndProfilesResult Deduce(AutoDrawParameters parameters) => AutoDrawEndProfiles.Deduce(parameters, TestCatalogue.Instance);

    private static string[] Designations(AutoDrawEndProfilesResult result) => [.. result.Parameters.Exits.Select(e => e.EndProfile)];

    [TestMethod]
    public void TheOnlyDefaultIsGivenWithoutWidth()
    {
        var result = Deduce(Module(TestCatalogue.FremoH0, 1));
        Assert.IsTrue(result.IsDeduced, result.Message);
        Assert.AreSequenceEqual(new[] { "1A00H", "1A00H" }, Designations(result));
        Assert.AreSequenceEqual(new[] { ExitSide.Left, ExitSide.Right }, result.Parameters.Exits.Select(e => e.Direction));
        Assert.IsTrue(result.Parameters.Exits.All(e => e.EndProfileId == TestCatalogue.H0("1A00H").Id));
    }

    [TestMethod]
    public void AnEndOfLineGetsOneExit()
    {
        var result = Deduce(Module(TestCatalogue.FremoH0, 1) with { IsEndOfLine = true });
        Assert.AreSequenceEqual(new[] { AutoDrawEndProfiles.EndOfLineLabel }, result.Parameters.Exits.Select(e => e.Label));
    }

    [TestMethod]
    [DataRow(280, "1F280")]
    [DataRow(484, "1F480")]
    [DataRow(680, "1F680")]
    public void TheWidthTellsOneOfSeveralDefaults(double width, string expected)
    {
        var result = Deduce(Module(Mmm2R, 1, width));
        Assert.IsTrue(result.IsDeduced, result.Message);
        Assert.AreEqual(expected, result.Default?.Designation);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(600.0)]
    public void SeveralDefaultsAndNoWidthOfOneAreNotDeduced(double? width)
    {
        var parameters = Module(Mmm2R, 1, width);
        var result = Deduce(parameters);
        Assert.AreEqual(AutoDrawEndProfilesProblem.SeveralDefaults, result.Problem);
        Assert.AreSame(parameters, result.Parameters);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(0)]
    public void WithoutTracksNoDefaultIsChosen(int? tracks) =>
        Assert.AreEqual(AutoDrawEndProfilesProblem.UnknownNumberOfTracks, Deduce(Module(TestCatalogue.FremoH0, tracks)).Problem);

    [TestMethod]
    public void WithoutADefaultOfTheTracksNothingIsDeduced() =>
        Assert.AreEqual(AutoDrawEndProfilesProblem.NoDefault, Deduce(Module(TestCatalogue.FremoH0, 3)).Problem);

    [TestMethod]
    public void AnUnknownStandardIsNotDeduced() =>
        Assert.AreEqual(AutoDrawEndProfilesProblem.UnknownStandard, Deduce(Module("No such standard", 1)).Problem);

    [TestMethod]
    public void RegisteredEndProfilesAreKept()
    {
        var result = Deduce(Module(TestCatalogue.FremoH0, 2, null, Exit("A", TestCatalogue.FremoSingleTrack), Exit("B", "1F280")));
        Assert.IsTrue(result.IsDeduced, result.Message);
        Assert.IsNull(result.Default);
        Assert.AreSequenceEqual(new[] { TestCatalogue.FremoSingleTrack, "1F280" }, Designations(result));
        Assert.AreEqual(TestCatalogue.H0("1F280").Id, result.Parameters.Exits[1].EndProfileId);
    }

    [TestMethod]
    public void AnExitWithoutEndProfileGetsTheDefault()
    {
        var result = Deduce(Module(TestCatalogue.FremoH0, 1, null, Exit("A", TestCatalogue.FremoSingleTrack), Exit("B", "")));
        Assert.IsTrue(result.IsDeduced, result.Message);
        Assert.AreSequenceEqual(new[] { TestCatalogue.FremoSingleTrack, "1A00H" }, Designations(result));
    }

    [TestMethod]
    public void AnEndProfileThatIsNotDrawnStopsIt() =>
        Assert.AreEqual(AutoDrawEndProfilesProblem.EndProfileNotDrawn, Deduce(Module(TestCatalogue.FremoH0, 1, null, Exit("A", "2B00H"), Exit("B", "B02"))).Problem);

    [TestMethod]
    public void JointsBetweenSectionsAreLeftAlone()
    {
        var joint = Exit("J", ModuleAutoDraw.InternalEndProfile);
        var result = Deduce(Module(TestCatalogue.FremoH0, 1, null, Exit("A", ""), joint, Exit("B", "")));
        Assert.IsTrue(result.IsDeduced, result.Message);
        Assert.AreSame(joint, result.Parameters.Exits[1]);
    }

    [TestMethod]
    public void TheDeducedModuleIsDrawnComplete()
    {
        var result = ModuleAutoDraw.Create(Deduce(Module(Mmm2R, 1, 480)).Parameters, TestCatalogue.Instance);
        Assert.AreEqual(AutoDrawStatus.Complete, result.Status, string.Join(" ", result.Notes));
        Assert.HasCount(2, result.Module!.Drawing.Exits);
    }

    [TestMethod]
    public void SummerStandardsOfTheCatalogueAreDrawnAsThemselves()
    {
        Assert.AreEqual("MMM-2R/SSM", ModuleAutoDraw.DrawnStandard("MMM-2R/SSM", TestCatalogue.Instance)?.ShortName);
        Assert.AreEqual("FREMO/SSM", ModuleAutoDraw.DrawnStandard(" FREMO/SSM ", TestCatalogue.Instance)?.ShortName);
        Assert.IsFalse(ModuleAutoDraw.IsMappedSummerStandard("FREMO/SSM", TestCatalogue.Instance));
    }

    [TestMethod]
    public void ASummerStandardTheCatalogueLacksIsDrawnAsMmm()
    {
        Assert.AreEqual(Mmm2R, ModuleAutoDraw.DrawnStandard("XYZ/SSM", TestCatalogue.Instance)?.ShortName);
        Assert.IsTrue(ModuleAutoDraw.IsMappedSummerStandard("XYZ/SSM", TestCatalogue.Instance));
    }

    [TestMethod]
    public void AFremoSummerModuleGetsTheFremoDefault() =>
        Assert.AreEqual("1A00H", Deduce(Module("FREMO/SSM", 1, 500)).Default?.Designation);
}
