using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// A module drawn with its end plates before they have end profiles, and end profiles given to the plates afterwards,
/// each at an offset along its plate (ModuleDrawing §4.2).
/// </summary>
[TestClass]
public sealed class EndPlateDrawingTests
{
    private const double PlateWidth = 600;
    private const double Length = 1000;

    private static Catalogue Catalogue => HandMadeCatalogue.Instance;

    /// <summary>A 1000 mm straight module with 600 mm end plates and no end profiles.</summary>
    private static ModuleFileContent PlatesOnly()
    {
        var result = new ModuleTemplate
        {
            Kind = ModuleTemplateKind.Straight,
            Name = "Plates",
            Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
            Straight = Length,
            Width = PlateWidth,
        }.Create(Catalogue);
        Assert.IsNotNull(result.Module, string.Join("; ", result.Notes));
        return ModuleFileContent.Create(result.Module, Catalogue.FindEndProfile);
    }

    private static ModuleFileContent WithProfile(ModuleFileContent content, int plateId, EndProfile? profile) =>
        ModuleRedraw.WithPlateEndProfile(content, plateId, profile, Catalogue) ?? throw new AssertFailedException("Not redrawn.");

    private static ModuleFileContent Offset(ModuleFileContent content, int plateId, double offset) =>
        ModuleRedraw.WithExitOffset(content, content.Module.Drawing.ExitsOn(plateId).Single().Label, offset, Catalogue) ?? throw new AssertFailedException("Not redrawn.");

    [TestMethod]
    public void ModuleCanBeDrawnWithEndPlatesOnly()
    {
        var drawing = PlatesOnly().Module.Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.IsTrue(drawing.EndPlates.All(p => Math.Abs(p.Width - PlateWidth) < Precision));
        Assert.IsEmpty(drawing.Exits);
        Assert.IsEmpty(drawing.TrackElements);
        Assert.AreEqual(ModuleKind.Invalid, drawing.Kind);
        var outline = ModuleGeometry.Outline(drawing, Catalogue.FindEndProfile)!;
        Assert.AreEqual(Length * PlateWidth, Math.Abs(outline.Tessellate().SignedArea), Precision);
    }

    [TestMethod]
    public void ModuleWithEndPlatesOnlyIsWrittenAndRead()
    {
        var json = DrawingFileSerializer.Serialize(PlatesOnly());
        var read = DrawingFileSerializer.DeserializeModule(json).Module.Drawing;

        Assert.HasCount(2, read.EndPlates);
        Assert.IsTrue(read.Sides.All(s => s.FromPlate is not null && s.FromExit is null));
        SchemaValidator.AssertValid(DrawingFileKind.Module, json);
    }

    // The plate keeps its width; the 500 mm profile is centred on the 600 mm plate, and its track runs straight
    // through to the other plate, which has no profile yet.
    [TestMethod]
    public void EndProfileGivenToAPlateKeepsThePlate()
    {
        var content = WithProfile(PlatesOnly(), 1, HandMadeCatalogue.FremoSingle);
        var drawing = content.Module.Drawing;

        var exit = drawing.Exits.Single();
        Assert.AreEqual(1, exit.PlateId);
        Assert.AreEqual(HandMadeCatalogue.FremoSingle.Id, exit.EndProfile!.Id);
        Assert.AreEqual(PlateWidth, drawing.EndPlate(1)!.Width, Precision);
        Assert.HasCount(1, drawing.TrackElements);
        Assert.AreEqual(Length, drawing.TrackElements[0].Routes().Single().Length, Precision);
    }

    [TestMethod]
    public void BothPlatesCanGetEndProfiles()
    {
        var content = WithProfile(WithProfile(PlatesOnly(), 1, HandMadeCatalogue.FremoSingle), 2, HandMadeCatalogue.Mmm480);
        var drawing = content.Module.Drawing;

        Assert.HasCount(2, drawing.Exits);
        Assert.AreEqual(ModuleKind.PassThrough, drawing.Kind);
        Assert.AreEqual(HandMadeCatalogue.Mmm480.Id, drawing.ExitsOn(2).Single().EndProfile!.Id);
        Assert.IsTrue(drawing.EndPlates.All(p => Math.Abs(p.Width - PlateWidth) < Precision));
    }

    [TestMethod]
    public void EndProfileCanBeTakenAway()
    {
        var content = WithProfile(WithProfile(PlatesOnly(), 1, HandMadeCatalogue.FremoSingle), 1, null);
        Assert.IsEmpty(content.Module.Drawing.Exits);
        Assert.HasCount(2, content.Module.Drawing.EndPlates);
    }

    // 100 mm right of the plate's centre as seen from outside the first plate, which faces −X: the track moves to −Y.
    [TestMethod]
    public void EndProfileIsPlacedAlongItsPlateToTheMillimetre()
    {
        var content = WithProfile(WithProfile(PlatesOnly(), 1, HandMadeCatalogue.FremoSingle), 2, HandMadeCatalogue.FremoSingle);
        var moved = Offset(content, 1, 100);
        var drawing = moved.Module.Drawing;

        var exit = drawing.ExitsOn(1).Single();
        Assert.AreEqual(100, exit.PlateOffset, Precision);
        Assert.AreEqual(-100, exit.Pose.Position.Y, Precision);
        Assert.AreEqual(PlateWidth, drawing.EndPlate(1)!.Width, Precision);
        var track = drawing.TrackElements.Single().Routes().Single();
        Assert.AreEqual(-100, track.Start.Y, Precision);
        Assert.AreEqual(0, track.End.Y, Precision);
    }

    // A 500 mm profile placed so that it reaches 50 mm beyond the 600 mm plate: what is beyond isn't part of the end.
    [TestMethod]
    public void PartOfTheProfileBeyondThePlateIsNotThere()
    {
        var content = Offset(WithProfile(PlatesOnly(), 1, HandMadeCatalogue.FremoSingle), 1, 100);
        var drawing = content.Module.Drawing;
        var exit = drawing.Exits.Single();

        var span = ModuleGeometry.PlateSpan(drawing, exit)!.Value;
        Assert.AreEqual(-400, span.From, Precision);
        Assert.AreEqual(200, span.To, Precision);
        var shown = HandMadeCatalogue.FremoSingle.ClippedTo(span);
        Assert.AreEqual(200, shown.Outline!.ToPath().Bounds.Max.X, Precision);
        Assert.IsEmpty(ModuleGeometry.TracksBeyondPlate(drawing, exit, HandMadeCatalogue.FremoSingle));
    }

    [TestMethod]
    public void ModuleDrawnWithEndProfilesHasDrawnPlatesAsWideAsTheProfiles()
    {
        var module = new ModuleTemplate
        {
            Kind = ModuleTemplateKind.Straight,
            Name = "Profiles",
            Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
            EndProfile = HandMadeCatalogue.FremoSingle,
            Straight = Length,
        }.Create(Catalogue).Module!;
        var drawing = module.Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.IsTrue(drawing.EndPlates.All(p => Math.Abs(p.Width - 500) < Precision));
        CollectionAssert.AreEqual(new int?[] { 1, 2 }, drawing.Exits.Select(e => e.PlateId).ToArray());
        Assert.IsTrue(drawing.Sides.All(s => s.FromExit is not null && s.FromPlate is not null), "Sides name the exits too, for readers that don't know plates.");
    }

    // A module drawn with end profiles and no plate width: a new profile on a plate keeps the plate as it is.
    [TestMethod]
    public void PlateOfAModuleDrawnWithEndProfilesKeepsItsWidth()
    {
        var module = new ModuleTemplate
        {
            Kind = ModuleTemplateKind.Straight,
            Name = "Profiles",
            Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
            EndProfile = HandMadeCatalogue.FremoSingle,
            Straight = Length,
        }.Create(Catalogue).Module!;
        var content = WithProfile(ModuleFileContent.Create(module, Catalogue.FindEndProfile), 1, HandMadeCatalogue.Mmm480);

        Assert.AreEqual(500, content.Module.Drawing.EndPlate(1)!.Width, Precision);
        Assert.AreEqual(HandMadeCatalogue.Mmm480.Id, content.Module.Drawing.ExitsOn(1).Single().EndProfile!.Id);
    }

    [TestMethod]
    public void UnknownPlateIsNotRedrawn() =>
        Assert.IsNull(ModuleRedraw.WithPlateEndProfile(PlatesOnly(), 3, HandMadeCatalogue.FremoSingle, Catalogue));
}
