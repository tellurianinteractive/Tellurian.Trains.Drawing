using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.Editing.Tests;

[TestClass]
public sealed class LayoutModulesTests
{
    private const string Fremo = "FREMO/H0-RE";
    private const int RegistryLayoutId = 77;

    private static Catalogue Catalogue => TestCatalogue.Instance;
    private static ModuleStandard Standard => Catalogue.FindStandard(Fremo)!;
    private static EndProfile SingleTrack => TestCatalogue.H0(TestCatalogue.FremoSingleTrack);

    private static LayoutDrawingContent Layout() => new() { PreferredStandard = Standard };

    /// <summary>A straight module, with a station and its tracks when designations are given, each with one track element.</summary>
    private static ModuleFileContent File(string name, int? registryId = null, double length = 1000, params string[] designations)
    {
        var module = new ModuleTemplate { Kind = ModuleTemplateKind.Straight, Name = name, Standard = Standard, EndProfile = SingleTrack, Straight = length }.Create(Catalogue).Module!;
        return Content(module.With(m =>
        {
            if (registryId is int id) m.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, id);
            if (designations.Length == 0) return;
            m.OperationLocation = new Station { Name = name, Signature = name[..1] };
            m.Tracks = [.. designations.Select((d, i) => new StationTrack(i + 1, d))];
            m.Drawing.TrackElements = [.. designations.Select((_, i) => new StraightTrack { Start = new(new(100, 46 * i), Angle.Zero), Length = 500, StationTrackId = i + 1 })];
        }));
    }

    private static ModuleFileContent Content(Module module) => ModuleFileContent.Create(module, Catalogue.FindEndProfile);

    private static string[] DrawnTracks(Module module) =>
        [.. module.Drawing.TrackElements.Select(e => module.Tracks.SingleOrDefault(t => t.Id == e.StationTrackId)?.Designation ?? "-")];

    [TestMethod]
    public void AModuleIsAddedWithWhatItNeedsButNotInALine()
    {
        var layout = Layout();

        var (change, placed) = layout.Take(File("Curve"));

        Assert.AreEqual(LayoutModuleChange.Added, change);
        Assert.AreEqual(1, placed!.Id);
        Assert.IsFalse(placed.IsFromRegistry);
        Assert.AreEqual(SingleTrack.Id, layout.EndProfiles.Single().Id);
        Assert.AreEqual(Standard.Id, layout.Standards.Single().Id);
        Assert.IsNull(layout.FindEntry(placed.Id));
    }

    [TestMethod]
    public void AModuleIsThereOnlyOnce()
    {
        var layout = Layout();
        var file = File("Curve");
        layout.Take(file);

        var (change, placed) = layout.Take(Content(file.Module.With(m => m.Name = "Curve 30")));

        Assert.AreEqual(LayoutModuleChange.Updated, change);
        Assert.AreEqual("Curve 30", layout.Modules.Single().Module.Name);
        Assert.AreEqual(1, placed!.Id);
    }

    [TestMethod]
    public void TwoRegisteredModulesDrawnFromTheSameDrawingAreTwoModules()
    {
        var layout = Layout();
        var first = File("Curve", registryId: 1);
        layout.Take(first, RegistryLayoutId);

        var (change, _) = layout.Take(Content(first.Module.With(m => m.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, 2))), RegistryLayoutId);

        Assert.AreEqual(LayoutModuleChange.Added, change);
        Assert.HasCount(2, layout.Modules);
    }

    [TestMethod]
    public void AModuleOfAnotherScaleIsNotTaken()
    {
        var layout = Layout();
        var file = File("N module");

        var (change, placed) = layout.Take(Content(file.Module.With(m => m.Standard = Standard.With(s => s.Scale = new() { ShortName = "N", Denominator = 160 }))));

        Assert.AreEqual(LayoutModuleChange.OtherScale, change);
        Assert.IsNull(placed);
        Assert.IsEmpty(layout.Modules);
    }

    [TestMethod]
    public void AFileDoesNotReplaceAModuleFromTheRegistry()
    {
        var layout = Layout();
        layout.Take(File("Tellby", registryId: 5), RegistryLayoutId);

        var (change, placed) = layout.Take(File("Tellby from a file", registryId: 5));

        Assert.AreEqual(LayoutModuleChange.IsFromRegistry, change);
        Assert.AreEqual("Tellby", placed!.Module.Name);

        (change, placed) = layout.Take(File("Tellby from a file", registryId: 5), isRegistryUsed: false);

        Assert.AreEqual(LayoutModuleChange.Updated, change, "unless the user exchanges files with the Registry by hand");
        Assert.AreEqual("Tellby from a file", placed!.Module.Name);
        Assert.IsTrue(placed.IsFromRegistry, "a user of the Registry can still update it from there");
    }

    [TestMethod]
    public void AModuleFromAFileBecomesTheRegistrysWhenItIsDownloaded()
    {
        var layout = Layout();
        layout.Take(File("Tellby", registryId: 5));

        var (change, placed) = layout.Take(File("Tellby registered", registryId: 5), RegistryLayoutId);

        Assert.AreEqual(LayoutModuleChange.Updated, change);
        Assert.IsTrue(placed!.IsFromRegistry);
        Assert.AreEqual(RegistryLayoutId, placed.RegistryLayoutId);
    }

    [TestMethod]
    public void AnUpdatedStationKeepsItsIdsInTheLayout()
    {
        var layout = Layout();
        layout.Take(File("Aby", registryId: 1, designations: ["1", "2"]), RegistryLayoutId);
        layout.Take(File("Tellby", registryId: 2, designations: ["1", "2", "3"]), RegistryLayoutId);
        var placed = layout.Modules.Last();
        var before = placed.Module.Tracks.ToDictionary(t => t.Designation, t => t.Id);
        CollectionAssert.AreEquivalent(new[] { 3, 4, 5 }, before.Values);

        // Track 2 is gone, 1 and 3 have changed places and 4 is new.
        layout.Take(File("Tellby", registryId: 2, designations: ["3", "1", "4"]), RegistryLayoutId);

        var tracks = placed.Module.Tracks.ToDictionary(t => t.Designation, t => t.Id);
        Assert.AreEqual(before["1"], tracks["1"]);
        Assert.AreEqual(before["3"], tracks["3"]);
        CollectionAssert.DoesNotContain(new[] { 1, 2, before["1"], before["3"] }, tracks["4"]);
        Assert.AreEqual(2, placed.Id);
        Assert.AreEqual(2, placed.Module.OperationLocation!.Id);
        Assert.HasCount(2, layout.Layout.OperationLocations);
        CollectionAssert.AreEqual(new[] { "3", "1", "4" }, DrawnTracks(placed.Module));
    }

    [TestMethod]
    public void StationsWithoutSignatureAreNotMixedUp()
    {
        static ModuleFileContent Unsigned(string name, int id) =>
            File(name, id, designations: ["1"]) is var file ? Content(file.Module.With(m => m.OperationLocation!.Signature = "")) : null!;
        var layout = Layout();
        layout.Take(Unsigned("Aby", 1), RegistryLayoutId);
        layout.Take(Unsigned("Tellby", 2), RegistryLayoutId);

        layout.Take(Unsigned("Tellby", 2), RegistryLayoutId);

        CollectionAssert.AreEquivalent(new[] { "Aby", "Tellby" }, layout.Layout.OperationLocations.Select(l => l.Name).ToArray());
    }

    [TestMethod]
    public void AModuleComesOutAsItWasTakenIn()
    {
        var layout = Layout();
        layout.Take(File("Aby", designations: ["1", "2"]));
        var file = File("Tellby", registryId: 2, designations: ["1", "2", "3"]);
        var (_, placed) = layout.Take(file, RegistryLayoutId);

        var copy = layout.Copy();
        var taken = copy.FileOf(copy.FindModule(placed!.Id)!);

        Assert.AreEqual(ModuleDrawFilesText(file), ModuleDrawFilesText(taken));
        Assert.AreEqual(5, layout.Modules.SelectMany(m => m.Module.Tracks).Select(t => t.Id).Distinct().Count(), "the layout is unchanged");
    }

    private static string ModuleDrawFilesText(ModuleFileContent file) => DrawingFileSerializer.Serialize(file);

    [TestMethod]
    public void ARemovedModuleTakesWhatOnlyItUsedWithIt()
    {
        var layout = Layout();
        var (_, aby) = layout.Take(File("Aby", designations: ["1"]));
        layout.Take(File("Curve"));

        Assert.IsTrue(layout.Remove(aby!.Id));

        Assert.AreEqual("Curve", layout.Modules.Single().Module.Name);
        Assert.IsEmpty(layout.Layout.OperationLocations);
        Assert.HasCount(1, layout.EndProfiles, "the curve uses it too");
        Assert.IsTrue(layout.Remove(layout.Modules.Single().Id));
        Assert.IsEmpty(layout.EndProfiles);
        Assert.IsFalse(layout.Remove(99));
    }

    [TestMethod]
    public void AModuleInALineIsNotRemoved()
    {
        var layout = Layout();
        var (_, placed) = layout.Take(File("Curve"));
        layout.Add(new Line { Entries = [new() { ModuleId = placed!.Id }] });

        Assert.IsFalse(layout.Remove(placed.Id));

        Assert.HasCount(1, layout.Modules);
    }

    [TestMethod]
    public void ALaterRevisionOfAnEndProfileReplacesTheLayouts()
    {
        var layout = Layout();
        var file = File("Curve");
        layout.Take(file);
        var later = SingleTrack.With(p => p.Revision = SingleTrack.Revision + 1);

        layout.Take(ModuleFileContent.Create(File("Straight").Module, _ => later));
        layout.Take(File("Third"));

        Assert.AreEqual(later.Revision, layout.EndProfiles.Single().Revision);
    }

    [TestMethod]
    public void ADrawingMadeForAModuleKeepsWhatTheModuleIs()
    {
        var layout = Layout();
        var registered = new Module { Name = "Tellby", Prefix = "SF", Number = 12, HasFremoDesignation = true, ModuleOwners = "Stefan", Standard = Standard, Revision = 3, ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, 9) };
        registered.OperationLocation = new Station { Name = "Tellby", Signature = "Tby", Tracks = [new(4, "2"), new(5, "1")] };
        var (_, placed) = layout.Take(new() { Module = registered }, RegistryLayoutId);
        Assert.IsFalse(placed!.Module.HasDrawing);
        var drawn = File("Another module", registryId: 1, designations: ["1", "3"]);

        var file = drawn.AsDrawingOf(placed);

        Assert.AreEqual("Tellby", file.Module.Name);
        Assert.AreEqual(("SF", 12, "Stefan", 3), (file.Module.Prefix, file.Module.Number, file.Module.ModuleOwners, file.Module.Revision));
        Assert.AreEqual(9, file.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
        Assert.IsNotNull(file.Module.Id);
        Assert.AreNotEqual(drawn.Module.Id, file.Module.Id);
        Assert.HasCount(2, file.Module.Drawing.Exits);
        Assert.AreEqual("Tby", file.Module.OperationLocation!.Signature);
        CollectionAssert.AreEqual(new[] { "2", "1" }, file.Module.Tracks.Select(t => t.Designation).ToArray(), "the station's tracks, not those of the drawing");
        CollectionAssert.AreEqual(new[] { "1", "-" }, DrawnTracks(file.Module));
        Assert.AreEqual("Another module", drawn.Module.Name, "the drawing isn't changed");

        layout.Take(DrawingFileSerializer.DeserializeModule(DrawingFileSerializer.Serialize(file)), RegistryLayoutId);
        Assert.IsTrue(layout.Modules.Single().Module.HasDrawing);
    }
}
