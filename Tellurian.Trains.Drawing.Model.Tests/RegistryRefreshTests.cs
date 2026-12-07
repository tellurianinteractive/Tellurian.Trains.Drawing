namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// Fetching the Module Registry's catalogue (<see cref="TestCatalogue"/>) again into a catalogue fetched from it before:
/// what has the same id is updated, nothing is added. The user's catalogue is made from the Registry's as it was
/// fetched before the Registry gave extended standards, and when it gave five MMM end profiles another standard.
/// </summary>
[TestClass]
public sealed class RegistryRefreshTests
{
    /// <summary>The MMM end profiles that had another standard when the user's catalogue was fetched.</summary>
    private static readonly string[] Restandardised = ["1F280", "1F480", "1F680", "1S280", "1S480"];

    private static readonly Catalogue User = FetchedBefore(TestCatalogue.Instance);

    private static Catalogue FetchedBefore(Catalogue registry)
    {
        var mmm2R = registry.FindStandard("MMM-2R")!;
        return registry with
        {
            Standards = [.. registry.Standards.Select(s => s.With(edited => edited.ExtendsStandardId = null))],
            EndProfiles = [.. registry.EndProfiles.Select(p => Restandardised.Contains(p.Designation) ? p.With(edited => edited.Standards = [new(mmm2R.Id!.Value, mmm2R.ShortName)]) : p)],
        };
    }

    private static (IReadOnlyList<EndProfileImportItem> Items, Catalogue After) Refresh()
    {
        var result = DrawingImport.FromFiles([ImportSource.FromText("Module Registry.catalogue.json", TestCatalogue.Json)], EndProfileImport.Kinds);
        var items = EndProfileImport.Compare(EndProfileImport.Read(result.Files).Profiles, User);
        return (items, EndProfileImport.Apply(User, EndProfileImport.Entries(result.Files), items.Where(i => i.IsChosenByDefault)));
    }

    [TestMethod]
    public void NothingIsAdded()
    {
        var (_, after) = Refresh();

        Assert.HasCount(User.Standards.Count, after.Standards);
        Assert.HasCount(User.EndProfiles.Count, after.EndProfiles);
        Assert.IsTrue(after.EndProfiles.Select(p => p.Id).ToHashSet().SetEquals(User.EndProfiles.Select(p => p.Id)));
    }

    [TestMethod]
    public void TheRegistrysEndProfilesThatDifferAreAlwaysUpdated()
    {
        var (items, after) = Refresh();

        var updates = items.Where(i => i.Status == EndProfileImportStatus.Updated).ToList();
        Assert.HasCount(Restandardised.Length, updates);
        Assert.IsTrue(updates.All(i => i.IsAlwaysApplied && i.IsChosenByDefault));
        Assert.IsFalse(items.Any(i => i.Status == EndProfileImportStatus.Changed));
        foreach (var update in updates)
            Assert.IsTrue(after.FindEndProfile(update.Imported.Id)!.Standards.Select(s => s.Id).ToHashSet().SetEquals(update.Imported.Standards.Select(s => s.Id)), update.Imported.Designation);
    }

    [TestMethod]
    public void StandardsGetTheStandardTheyExtend()
    {
        var (_, after) = Refresh();

        var mmm2r = after.Standards.Single(s => s.ShortName == "MMM-2R");
        Assert.AreEqual(after.Standards.Single(s => s.ShortName == "MMM").Id, mmm2r.ExtendsStandardId);
        Assert.AreEqual(mmm2r.Id, after.Standards.Single(s => s.ShortName == "MMM-2R/SSM").ExtendsStandardId);
    }

    [TestMethod]
    public void TheRegistryCanClearAStandardsValues()
    {
        var mmm = User.Standards.Single(s => s.ShortName == "MMM");
        var user = User.With(mmm.With(s => s.ExtendsStandardId = User.Standards.Single(o => o.ShortName == "SIH0").Id));
        var fromRegistry = mmm.With(s => s.ExtendsStandardId = null);

        var after = EndProfileImport.Apply(user, Catalogue.Empty with { Standards = [fromRegistry] }, []);

        Assert.IsNull(after.FindStandard(mmm.Id!.Value)!.ExtendsStandardId);
    }

    [TestMethod]
    public void AStandardIsMatchedByItsRegistryIdAndGetsTheRegistrysId()
    {
        var mmm = User.Standards.Single(s => s.ShortName == "MMM");
        var formerId = Guid.NewGuid();
        var user = User.WithoutStandard(mmm.Id!.Value).With(mmm.With(s => { s.Id = formerId; s.ShortName = "MMM old name"; }));
        user = user with { EndProfiles = [.. user.EndProfiles.Select(p => p.With(e => e.Standards = [.. p.Standards.Select(r => r.Id == mmm.Id ? new(formerId, "MMM old name") : r)]))] };

        var after = EndProfileImport.Apply(user, Catalogue.Empty with { Standards = [mmm] }, []);

        Assert.IsNull(after.FindStandard(formerId));
        Assert.AreEqual("MMM", after.FindStandard(mmm.Id!.Value)!.ShortName);
        Assert.IsFalse(after.EndProfiles.Any(p => p.Standards.Any(r => r.Id == formerId)));
    }

    [TestMethod]
    public void AnEndProfileIsMatchedByItsRegistryIdAndGetsTheRegistrysId()
    {
        var registrys = User.EndProfiles.First();
        var formerId = Guid.NewGuid();
        var user = User with { EndProfiles = [.. User.EndProfiles.Select(p => p.Id == registrys.Id ? p.With(e => { e.Id = formerId; e.Designation = "Wrong name"; }) : p)] };

        var item = EndProfileImport.Compare([registrys], user).Single();
        var after = EndProfileImport.Apply(user, [item]);

        Assert.AreEqual(EndProfileImportStatus.Updated, item.Status);
        Assert.IsNull(after.FindEndProfile(formerId));
        Assert.AreEqual(registrys.Designation, after.FindEndProfile(registrys.Id)!.Designation);
        Assert.AreEqual(formerId, EndProfileImport.Merges([item]).Single().Key);
    }

    [TestMethod]
    public void TheRegistryIdsAreKeptWhenTheCatalogueIsExported()
    {
        var (_, after) = Refresh();

        var exported = DrawingFileSerializer.DeserializeCatalogue(DrawingFileSerializer.Serialize(after));

        Assert.IsTrue(exported.EndProfiles.All(p => EndProfileImport.RegistryId(p) is not null));
        Assert.IsTrue(exported.Standards.All(s => StandardMerge.RegistryId(s) is not null));
        foreach (var profile in User.EndProfiles)
            Assert.AreEqual(EndProfileImport.RegistryId(profile), EndProfileImport.RegistryId(exported.FindEndProfile(profile.Id)!), profile.Designation);
    }

    [TestMethod]
    public void AnOlderRevisionOfAProfileNotFromTheRegistryIsNotChosenByDefault()
    {
        var existing = User.EndProfiles.First(p => p.HasOutline()).With(p => { p.Revision = 5; p.ExternalReferences = null; });
        var older = existing.With(p => { p.Revision = 4; p.Designation += " OLD"; });

        var item = EndProfileImport.Compare([older], User.With(existing)).Single();

        Assert.AreEqual(EndProfileImportStatus.Changed, item.Status);
        Assert.IsFalse(item.IsChosenByDefault);
    }

    [TestMethod]
    public void TheRegistrysProfileWithoutADrawingKeepsTheCatalogueDrawing()
    {
        var drawn = User.EndProfiles.First(p => p.HasOutline());
        var shapeless = drawn.With(p => { p.Outline = null; p.Plate = null; p.GroundLine = null; p.Tracks = []; p.ScrewHoles = []; p.Designation += " NEW"; });

        var item = EndProfileImport.Compare([shapeless], User).Single();

        Assert.AreEqual(EndProfileImportStatus.Updated, item.Status);
        Assert.IsTrue(item.Imported.HasOutline());
        Assert.AreEqual(shapeless.Designation, item.Imported.Designation);
    }
}
