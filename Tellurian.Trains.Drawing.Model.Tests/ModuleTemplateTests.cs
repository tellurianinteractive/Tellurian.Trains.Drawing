namespace Tellurian.Trains.Drawing.Model.Tests;

[TestClass]
public sealed class ModuleTemplateTests
{
    private static Catalogue Catalogue => HandMadeCatalogue.Instance;

    private static ModuleTemplate Template(ModuleTemplateKind kind) => new()
    {
        Kind = kind,
        Name = "New module",
        Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
        EndProfile = HandMadeCatalogue.FremoSingle,
        Straight = 1000,
        Radius = 2000,
        Angle = 30,
    };

    private static ModuleMeasures Measures(AutoDrawResult result) =>
        ModuleMeasurement.Derive(result.Module!.Drawing, Catalogue.FindEndProfile);

    [TestMethod]
    public void TemplateKeepsTheNumberThePrefixAndTheOwners()
    {
        var module = (Template(ModuleTemplateKind.Straight) with { Name = "", Number = 12, Prefix = " SFjä ", ModuleOwners = "Stefan Fjällemark, Module Club" }).Create(Catalogue).Module!;
        Assert.AreEqual(12, module.Number);
        Assert.AreEqual("SFjä", module.Prefix);
        Assert.AreEqual("Stefan Fjällemark, Module Club", module.ModuleOwners);
        Assert.AreEqual("SFjä 0012", module.Title);
    }

    [TestMethod]
    public void StraightTemplateHasTwoExitsAndTheGivenLength()
    {
        var result = Template(ModuleTemplateKind.Straight).Create(Catalogue);
        Assert.AreEqual(AutoDrawStatus.Complete, result.Status, string.Join("; ", result.Notes));
        var drawing = result.Module!.Drawing;
        CollectionAssert.AreEqual(new[] { ModuleTemplate.FirstExit, ModuleTemplate.SecondExit }, drawing.Exits.Select(e => e.Label).ToArray());
        Assert.IsTrue(drawing.Exits.All(e => e.EndProfile!.Id == HandMadeCatalogue.FremoSingle.Id));
        Assert.AreEqual(1000, Measures(result).Length!.Value, Precision);
    }

    // The line ends in the module: one end plate, tracks with buffer stops, and nothing to note.
    [TestMethod]
    [DataRow(ModuleTemplateKind.Straight)]
    [DataRow(ModuleTemplateKind.Curve)]
    [DataRow(ModuleTemplateKind.StraightAndCurve)]
    public void EndOfLineTemplateHasOneEnd(ModuleTemplateKind kind)
    {
        var result = (Template(kind) with { EndProfile = HandMadeCatalogue.FremoDouble, IsEndOfLine = true }).Create(Catalogue);
        Assert.AreEqual(AutoDrawStatus.Complete, result.Status, string.Join("; ", result.Notes));
        Assert.IsEmpty(result.Notes);
        var drawing = result.Module!.Drawing;
        Assert.HasCount(1, drawing.EndPlates);
        Assert.AreEqual(ModuleTemplate.FirstExit, drawing.Exits.Single().Label);
        Assert.HasCount(2, drawing.TrackElements.OfType<BufferStop>());
    }

    // End plates only, or a station: one end plate still, without tracks through the module.
    [TestMethod]
    public void EndOfLineTemplateCanBeWithoutEndProfileOrThroughTracks()
    {
        var plate = (Template(ModuleTemplateKind.Straight) with { EndProfile = null, Width = 500, IsEndOfLine = true }).Create(Catalogue);
        Assert.HasCount(1, plate.Module!.Drawing.EndPlates, string.Join("; ", plate.Notes));
        Assert.IsEmpty(plate.Notes);
        Assert.IsEmpty(plate.Module.Drawing.TrackElements);

        var station = (Template(ModuleTemplateKind.Straight) with { IsOperationLocation = true, IsEndOfLine = true }).Create(Catalogue);
        Assert.HasCount(1, station.Module!.Drawing.EndPlates);
        Assert.HasCount(1, station.Module.Drawing.TrackElements, "Only the short track from the end plate.");
    }

    [TestMethod]
    public void CurveTemplateIgnoresTheStraight()
    {
        var parameters = Template(ModuleTemplateKind.Curve).ToParameters();
        Assert.IsNull(parameters.Straight);
        Assert.AreEqual(2000, parameters.Radius);
        var measures = Measures(Template(ModuleTemplateKind.Curve).Create(Catalogue));
        Assert.AreEqual(2000, measures.Radius!.Value, Precision);
        Assert.AreEqual(30, measures.Angle!.Value, Precision);
    }

    [TestMethod]
    public void StraightAndCurveTemplateHasBoth()
    {
        var parameters = Template(ModuleTemplateKind.StraightAndCurve).ToParameters();
        Assert.AreEqual((1000.0, 2000.0, 30.0), (parameters.Straight, parameters.Radius, parameters.Angle));
        Assert.IsTrue(Template(ModuleTemplateKind.StraightAndCurve).Create(Catalogue).IsDrawn);
    }

    [TestMethod]
    public void DoubleTrackProfileGivesTwoThroughTracks() =>
        Assert.AreEqual(2, (Template(ModuleTemplateKind.Straight) with { EndProfile = HandMadeCatalogue.FremoDouble }).ToParameters().NumberOfThroughTracks);

    [TestMethod]
    public void TemplateModuleCanBeSaved()
    {
        var module = Template(ModuleTemplateKind.Curve).Create(Catalogue).Module!;
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, Catalogue.FindEndProfile));
        Assert.AreEqual(module.Id, DrawingFileSerializer.DeserializeModule(json).Module.Id);
    }

    [TestMethod]
    public void TheRegistrysStandardsCanUseTheTemplates()
    {
        var catalogue = TestCatalogue.Instance;
        foreach (var standard in catalogue.Standards)
        {
            var profile = catalogue.EndProfilesOf(standard.Id!.Value).FirstOrDefault(p => p.Tracks.Count == 1);
            if (profile is null) continue;
            var result = (Template(ModuleTemplateKind.Straight) with { Standard = standard, EndProfile = profile }).Create(catalogue);
            Assert.IsTrue(result.IsDrawn, $"{standard.ShortName}: {string.Join("; ", result.Notes)}");
        }
    }
}
