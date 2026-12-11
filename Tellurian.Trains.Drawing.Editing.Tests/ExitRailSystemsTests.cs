using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// What a module end is wired for, two-rail, three-rail or both, set on its exit (decision 22 of the Models repository's
/// <c>CrossAppReview.md</c>): drawn exits get their standard's rail system, and an exit keeps what it is wired for when the
/// module is redrawn.
/// </summary>
[TestClass]
public sealed class ExitRailSystemsTests
{
    private const string ThreeRailStandard = "MMM-3R";
    private const string ThreeRailProfile = "1F480-3R";

    /// <summary>
    /// The test catalogue with what the Module Registry's lacks for three-rail: <see cref="ThreeRailStandard"/> stating its rail
    /// system, and <see cref="ThreeRailProfile"/>, a copy of MMM's 1F480 belonging to it, its track wired for three-rail.
    /// </summary>
    private static readonly Catalogue Catalogue = WithThreeRail(TestCatalogue.Instance);

    private static Catalogue WithThreeRail(Catalogue catalogue)
    {
        var standard = catalogue.FindStandard(ThreeRailStandard)!.With(s => s.RailSystem = RailSystem.ThreeRail);
        var profile = TestCatalogue.H0("1F480").Copy(ThreeRailProfile).With(p =>
        {
            p.Standards = [new(standard.Id!.Value, standard.ShortName)];
            p.Tracks = [.. p.Tracks.Select(t => t.With(track => track.RailSystem = RailSystem.ThreeRail))];
        });
        return catalogue with
        {
            Standards = [.. catalogue.Standards.Select(s => s.Id == standard.Id ? standard : s)],
            EndProfiles = [.. catalogue.EndProfiles, profile],
        };
    }

    private static ModuleFileContent Straight(string standard = TestCatalogue.FremoH0, string profile = TestCatalogue.FremoSingleTrack)
    {
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = profile };
        var module = ModuleAutoDraw.Create(new() { Name = "Rails", Standard = standard, Straight = 1000, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, Catalogue).Module!;
        return ModuleFileContent.Create(module, Catalogue.FindEndProfile);
    }

    private static IReadOnlyList<RailSystem> RailSystems(ModuleFileContent content, string label)
    {
        var exit = content.Module.Drawing.Exit(label)!;
        return exit.EffectiveRailSystems(content.FindEndProfile(exit.EndProfile!.Id));
    }

    [TestMethod]
    public void DrawnExitsAreWiredAsTheirStandard()
    {
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail }, Straight().Module.Drawing.Exit("W")!.RailSystems);
        CollectionAssert.AreEqual(new[] { RailSystem.ThreeRail }, Straight(ThreeRailStandard, ThreeRailProfile).Module.Drawing.Exit("W")!.RailSystems);
    }

    [TestMethod]
    public void ExitCanBeWiredForBoth()
    {
        var content = ModuleEnds.SetRailSystem("W", RailSystem.ThreeRail, true).Apply(Straight());
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail, RailSystem.ThreeRail }, RailSystems(content, "W").ToArray());
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail }, RailSystems(content, "E").ToArray(), "Each end is wired on its own.");

        content = ModuleEnds.SetRailSystem("W", RailSystem.TwoRail, false).Apply(content);
        CollectionAssert.AreEqual(new[] { RailSystem.ThreeRail }, RailSystems(content, "W").ToArray());
    }

    [TestMethod]
    public void EndIsWiredForAtLeastOneRailSystem()
    {
        var content = Straight();
        Assert.AreSame(content, ModuleEnds.SetRailSystem("W", RailSystem.TwoRail, false).Apply(content));
    }

    [TestMethod]
    public void WiringAsItIsChangesNothing()
    {
        var content = Straight();
        Assert.AreSame(content, ModuleEnds.SetRailSystem("W", RailSystem.TwoRail, true).Apply(content));
    }

    [TestMethod]
    public void RedrawnExitKeepsWhatItIsWiredFor()
    {
        var content = ModuleEnds.SetRailSystem("W", RailSystem.ThreeRail, true).Apply(Straight());
        var redrawn = ModuleEnds.SetFromUpperEdge("W", 0, Catalogue).Apply(content);

        Assert.AreNotSame(content, redrawn, "The module is redrawn.");
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail, RailSystem.ThreeRail }, redrawn.Module.Drawing.Exit("W")!.RailSystems);
    }

    // An exit of a file written before exits were wired takes what its end profile's tracks say, until it is changed.
    [TestMethod]
    public void OlderExitIsWiredAsItsEndProfile()
    {
        var content = Straight(ThreeRailStandard, ThreeRailProfile);
        content = content with { Module = content.Module.With(m => m.Drawing = m.Drawing.With(d => d.Exits = [.. d.Exits.Select(e => e.With(x => x.RailSystems = null))])) };
        CollectionAssert.AreEqual(new[] { RailSystem.ThreeRail }, RailSystems(content, "W").ToArray());

        var redrawn = ModuleEnds.SetFromUpperEdge("W", 0, Catalogue).Apply(content);
        Assert.IsNull(redrawn.Module.Drawing.Exit("W")!.RailSystems, "Redrawn, it still says nothing.");

        var wired = ModuleEnds.SetRailSystem("W", RailSystem.TwoRail, true).Apply(content);
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail, RailSystem.ThreeRail }, wired.Module.Drawing.Exit("W")!.RailSystems);
    }
}
