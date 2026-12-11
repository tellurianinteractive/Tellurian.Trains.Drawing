using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// End profiles placed along their end plates by the distance from the module's upper edge to the end profile's upper edge,
/// the same side at both ends, and several end profiles on one plate (spec MD-5).
/// </summary>
[TestClass]
public sealed class ModuleEndsTests
{
    private const double PlateWidth = 1100;
    private const string Profile = TestCatalogue.FremoSingleTrack;

    private static readonly AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = Profile };
    private static readonly AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = Profile };

    private static Catalogue Catalogue => TestCatalogue.Instance;

    /// <summary>A 1000 mm straight module with 1100 mm end plates and the profile centred on each.</summary>
    private static ModuleFileContent Straight()
    {
        var module = ModuleAutoDraw.Create(new() { Name = "Ends", Standard = "FREMO/H0-RE", Straight = 1000, PlateWidth = PlateWidth, Exits = [West, East] }, Catalogue).Module!;
        return ModuleFileContent.Create(module, Catalogue.FindEndProfile);
    }

    private static double? FromUpperEdge(ModuleFileContent content, string label)
    {
        var exit = content.Module.Drawing.Exit(label)!;
        return ModuleEnds.FromUpperEdge(content.Module.Drawing, exit, content.FindEndProfile(exit.EndProfile!.Id));
    }

    private static double ProfileWidth => EndProfileAnalysis.PlateWidth(Catalogue.FindEndProfile(Profile, "H0")!);

    [TestMethod]
    public void CentredProfileIsAsFarFromTheUpperEdgeAtBothEnds()
    {
        var content = Straight();
        Assert.AreEqual(FromUpperEdge(content, "W")!.Value, FromUpperEdge(content, "E")!.Value, Precision);
    }

    [TestMethod]
    public void UpperEdgeIsTheSameSideAtBothEnds()
    {
        var content = ModuleEnds.SetFromUpperEdge("W", 0, Catalogue).Apply(Straight());
        content = ModuleEnds.SetFromUpperEdge("E", 0, Catalogue).Apply(content);

        Assert.AreEqual(0, FromUpperEdge(content, "W")!.Value, Precision);
        Assert.AreEqual(0, FromUpperEdge(content, "E")!.Value, Precision);
        var track = content.Module.Drawing.TrackElements.Single().Routes().Single();
        Assert.IsGreaterThan(0, track.Start.Y, "The upper edge is on the left of the main path, +Y.");
        Assert.AreEqual(track.Start.Y, track.End.Y, Precision, "Both ends at the upper edge: the track runs straight through.");
    }

    [TestMethod]
    public void EndProfileIsPlacedToFractionsOfAMillimetre()
    {
        var content = ModuleEnds.SetFromUpperEdge("W", 12.3, Catalogue).Apply(Straight());
        Assert.AreEqual(12.3, FromUpperEdge(content, "W")!.Value, Precision);
    }

    [TestMethod]
    public void AddedEndProfileIsPlacedBelowTheOthers()
    {
        var content = ModuleEnds.SetFromUpperEdge("W", 0, Catalogue).Apply(Straight());
        var plateId = content.Module.Drawing.Exit("W")!.PlateId!.Value;
        var profile = content.FindEndProfile(content.Module.Drawing.Exit("W")!.EndProfile!.Id)!;

        content = ModuleEnds.AddEndProfile(plateId, profile, Catalogue).Apply(content);

        var onPlate = content.Module.Drawing.ExitsOn(plateId);
        Assert.HasCount(2, onPlate);
        Assert.AreEqual("A", onPlate[1].Label, "The first label no exit has.");
        Assert.AreEqual(ProfileWidth, FromUpperEdge(content, "A")!.Value, Precision);
        Assert.HasCount(1, content.Module.Drawing.TrackElements, "The east end has one track, paired with the nearest at the west end; the other is left to be drawn by hand.");
    }

    [TestMethod]
    public void AddedEndProfileCanBeTakenAway()
    {
        var content = Straight();
        var plateId = content.Module.Drawing.Exit("W")!.PlateId!.Value;
        content = ModuleEnds.AddEndProfile(plateId, content.FindEndProfile(content.Module.Drawing.Exit("W")!.EndProfile!.Id)!, Catalogue).Apply(content);

        content = ModuleEnds.RemoveEndProfile("A", Catalogue).Apply(content);

        Assert.HasCount(1, content.Module.Drawing.ExitsOn(plateId));
        Assert.HasCount(2, content.Module.Drawing.Exits);
    }

    [TestMethod]
    public void ProfileGivenToAPlateIsPlacedAtTheUpperEdge()
    {
        AutoDrawExit a = new() { Label = "A", Direction = ExitSide.Left, EndProfile = string.Empty };
        var module = ModuleAutoDraw.Create(new() { Name = "Plates", Standard = "FREMO/H0-RE", Straight = 1000, PlateWidth = 546, Exits = [a, a with { Label = "B", Direction = ExitSide.Right }] }, Catalogue).Module!;
        var content = ModuleFileContent.Create(module, Catalogue.FindEndProfile);

        content = ModuleEnds.SetPlateEndProfile(1, Catalogue.FindEndProfile(Profile, "H0")!, Catalogue).Apply(content);

        Assert.AreEqual(0, FromUpperEdge(content, "A")!.Value, Precision);
    }

    [TestMethod]
    public void AnotherEndProfileKeepsTheDistanceFromTheUpperEdge()
    {
        var content = ModuleEnds.SetFromUpperEdge("W", 10, Catalogue).Apply(Straight());
        var other = Catalogue.EndProfiles.First(p => p.HasOutline() && p.Id != content.Module.Drawing.Exit("W")!.EndProfile!.Id && p.Scale == "H0");

        content = ModuleEnds.SetEndProfile("W", other, Catalogue).Apply(content);

        Assert.AreEqual(other.Id, content.Module.Drawing.Exit("W")!.EndProfile!.Id);
        Assert.AreEqual(10, FromUpperEdge(content, "W")!.Value, Precision);
    }

    // A profile whose stored plate shape is wider than its outline, as in a profile edited elsewhere: what is drawn, and
    // what the width is taken from, is the outline, so it is what is measured.
    [TestMethod]
    public void UpperEdgeIsThatOfTheDrawnOutline()
    {
        var content = Straight();
        var exit = content.Module.Drawing.Exit("W")!;
        var profile = content.FindEndProfile(exit.EndProfile!.Id)!;
        var outline = profile.Outline!.ToPath().Bounds;
        var wider = profile.With(edited => edited.Plate = new PlateShape([new(outline.Min.X - 100, -10), new(outline.Max.X + 100, -10)], outline.Min.Y));

        var measured = ModuleEnds.FromUpperEdge(content.Module.Drawing, exit, wider);

        Assert.AreEqual(FromUpperEdge(content, "W")!.Value, measured!.Value, Precision);
    }

    // Running without the Module Registry, the catalogue may lack the module's standard and end profiles; the module
    // carries its end profiles and the name and scale of its standard, and is redrawn with them.
    [TestMethod]
    public void EndProfileIsMovedWithoutTheStandardAndEndProfileInTheCatalogue()
    {
        var content = Straight();

        var moved = ModuleEnds.SetFromUpperEdge("W", 0, new Catalogue()).Apply(content);

        Assert.AreNotSame(content, moved, "The module is redrawn.");
        Assert.AreEqual(0, FromUpperEdge(moved, "W")!.Value, Precision);
    }

    [TestMethod]
    public void FreeLabelSkipsTakenLabels()
    {
        var drawing = Straight().Module.Drawing.With(edited => edited.Exits = [.. edited.Exits.Select((e, i) => e.With(x => x.Label = i == 0 ? "A" : "B"))]);
        Assert.AreEqual("C", ModuleEnds.FreeLabel(drawing));
    }

    // Plate B has no end profile yet, so it has no exit in the drawing, but its label is taken.
    [TestMethod]
    public void FreeLabelSkipsThePlatesWithoutAnEndProfile()
    {
        AutoDrawExit a = new() { Label = "A", Direction = ExitSide.Left, EndProfile = Profile };
        var module = ModuleAutoDraw.Create(new() { Name = "Half", Standard = "FREMO/H0-RE", Straight = 1000, PlateWidth = PlateWidth, Exits = [a, a with { Label = "B", Direction = ExitSide.Right, EndProfile = string.Empty }] }, Catalogue).Module!;

        Assert.HasCount(1, module.Drawing.Exits);
        Assert.AreEqual("C", ModuleEnds.FreeLabel(module.Drawing));
    }
}
