namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// Several end profiles on one end plate (spec MD-5): an exit placed beside another exit's end profile, on its plate
/// (<see cref="AutoDrawExit.OnPlateOf"/>), each at its own offset, with the tracks of all of them.
/// </summary>
[TestClass]
public sealed class SharedEndPlateTests
{
    private const double PlateWidth = 1100;
    private const double Length = 1000;

    private static Catalogue Catalogue => HandMadeCatalogue.Instance;

    /// <summary>
    /// A 1000 mm straight module with 1100 mm end plates: a 500 mm FREMO profile at each end, its track 300 mm on the upper
    /// side of the centre line (Y = 300), and a 480 mm MMM profile beside it, its track 260 mm on the other side (Y = −260).
    /// The first plate faces −X, so offsets towards its right corner, as seen from outside, go to −Y; the second faces +X.
    /// </summary>
    private static ModuleFileContent TwoOnEachPlate()
    {
        var plates = new ModuleTemplate
        {
            Kind = ModuleTemplateKind.Straight,
            Name = "Shared",
            Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
            Straight = Length,
            Width = PlateWidth,
        }.Create(Catalogue);
        Assert.IsNotNull(plates.Module, string.Join("; ", plates.Notes));
        var content = ModuleFileContent.Create(plates.Module, Catalogue.FindEndProfile);
        content = Redrawn(ModuleRedraw.WithPlateEndProfile(content, 1, HandMadeCatalogue.FremoSingle, Catalogue));
        content = Redrawn(ModuleRedraw.WithPlateEndProfile(content, 2, HandMadeCatalogue.FremoSingle, Catalogue));
        content = Redrawn(ModuleRedraw.WithExitOffset(content, Label(content, 1), -300, Catalogue));
        content = Redrawn(ModuleRedraw.WithExitOffset(content, Label(content, 2), 300, Catalogue));
        content = Redrawn(ModuleRedraw.WithAddedEndProfile(content, 1, HandMadeCatalogue.Mmm480, 260, "C", Catalogue));
        return Redrawn(ModuleRedraw.WithAddedEndProfile(content, 2, HandMadeCatalogue.Mmm480, -260, "D", Catalogue));
    }

    private static ModuleFileContent Redrawn(ModuleFileContent? content) => content ?? throw new AssertFailedException("Not redrawn.");

    private static string Label(ModuleFileContent content, int plateId) => content.Module.Drawing.ExitsOn(plateId)[0].Label;

    [TestMethod]
    public void EachPlateCarriesBothEndProfiles()
    {
        var drawing = TwoOnEachPlate().Module.Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.HasCount(4, drawing.Exits);
        CollectionAssert.AreEqual(new[] { HandMadeCatalogue.FremoSingle.Id, HandMadeCatalogue.Mmm480.Id }, drawing.ExitsOn(1).Select(e => e.EndProfile!.Id).ToArray());
        CollectionAssert.AreEqual(new[] { HandMadeCatalogue.FremoSingle.Id, HandMadeCatalogue.Mmm480.Id }, drawing.ExitsOn(2).Select(e => e.EndProfile!.Id).ToArray());
        Assert.IsTrue(drawing.EndPlates.All(p => Math.Abs(p.Width - PlateWidth) < Precision), "The plates keep their width.");
    }

    [TestMethod]
    public void TracksOfBothEndProfilesRunThrough()
    {
        var tracks = TwoOnEachPlate().Module.Drawing.TrackElements.Select(t => t.Routes().Single()).OrderBy(r => r.Start.Y).ToList();

        Assert.HasCount(2, tracks);
        Assert.AreEqual(-260, tracks[0].Start.Y, Precision);
        Assert.AreEqual(-260, tracks[0].End.Y, Precision);
        Assert.AreEqual(300, tracks[1].Start.Y, Precision);
        Assert.AreEqual(300, tracks[1].End.Y, Precision);
    }

    [TestMethod]
    public void ExitBesideAnotherIsTheSecondOnItsSide()
    {
        var drawing = TwoOnEachPlate().Module.Drawing;
        var c = drawing.Exit("C")!;

        Assert.AreEqual(drawing.ExitsOn(1)[0].Direction, c.Direction);
        Assert.AreEqual(new ExitPlace(c.Direction, 2), ExitPlace.Of(drawing, c));
    }

    [TestMethod]
    public void ParametersSayWhichPlateAnExitIsOn()
    {
        var parameters = TwoOnEachPlate().Module.Drawing.AutoDraw!.Parameters;

        Assert.AreEqual(parameters.Exits[0].Label, parameters.Exits.Single(e => e.Label == "C").OnPlateOf);
        CollectionAssert.AreEqual(new[] { parameters.Exits[0].Label, "C" }, ModuleAutoDraw.ExitsOnPlate(parameters, 1).Select(e => e.Label).ToArray());
        Assert.HasCount(2, ModuleAutoDraw.PlateExits(parameters));
    }

    [TestMethod]
    public void EndProfileBesideAnotherCanBeTakenAway()
    {
        var content = Redrawn(ModuleRedraw.WithoutExit(TwoOnEachPlate(), "C", Catalogue));
        var drawing = content.Module.Drawing;

        Assert.HasCount(3, drawing.Exits);
        Assert.AreEqual(HandMadeCatalogue.FremoSingle.Id, drawing.ExitsOn(1).Single().EndProfile!.Id);
    }

    [TestMethod]
    public void TakingAwayThePlatesOwnEndProfileLetsTheNextTakeItsPlace()
    {
        var before = TwoOnEachPlate();
        var content = Redrawn(ModuleRedraw.WithoutExit(before, Label(before, 1), Catalogue));
        var drawing = content.Module.Drawing;

        var remaining = drawing.ExitsOn(1).Single();
        Assert.AreEqual("C", remaining.Label);
        Assert.AreEqual(HandMadeCatalogue.Mmm480.Id, remaining.EndProfile!.Id);
        Assert.IsNull(drawing.AutoDraw!.Parameters.Exits.Single(e => e.Label == "C").OnPlateOf);
        Assert.HasCount(2, drawing.ExitsOn(2));
    }

    [TestMethod]
    public void PlateWithoutAnEndProfileGetsNoSecond()
    {
        var plates = new ModuleTemplate
        {
            Kind = ModuleTemplateKind.Straight,
            Name = "Plates",
            Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
            Straight = Length,
            Width = PlateWidth,
        }.Create(Catalogue).Module!;
        var content = ModuleFileContent.Create(plates, Catalogue.FindEndProfile);

        Assert.IsNull(ModuleRedraw.WithAddedEndProfile(content, 1, HandMadeCatalogue.Mmm480, 0, "C", Catalogue));
    }

    [TestMethod]
    public void TakenLabelIsRefused()
    {
        var content = TwoOnEachPlate();
        Assert.IsNull(ModuleRedraw.WithAddedEndProfile(content, 1, HandMadeCatalogue.Mmm480, 0, "C", Catalogue));
    }

    [TestMethod]
    public void ModuleWithTwoEndProfilesOnAPlateIsWrittenAndRead()
    {
        var json = DrawingFileSerializer.Serialize(TwoOnEachPlate());
        var read = DrawingFileSerializer.DeserializeModule(json).Module;

        Assert.HasCount(4, read.Drawing.Exits);
        Assert.AreEqual(read.Drawing.AutoDraw!.Parameters.Exits[0].Label, read.Drawing.AutoDraw.Parameters.Exits.Single(e => e.Label == "C").OnPlateOf);
        SchemaValidator.AssertValid(DrawingFileKind.Module, json);
    }
}
