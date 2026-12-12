using System.IO.Compression;
using System.Text;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Tests.Fakes;

namespace Tellurian.Trains.Drawing.App.Tests.Catalogues;

[TestClass]
public sealed class CatalogueServiceTests
{
    private readonly InMemoryWorkbench _workbench = new();
    private readonly FakeFileService _files = new();

    private readonly FakeRegistryHandler _registry = new();

    private CatalogueService Service() => new(_workbench, _files, new global::Tellurian.Trains.Drawing.App.Settings.SettingsService(_workbench), new ModuleRegistryClient(new HttpClient(_registry)));

    private static EndProfile KnownProfile => TestCatalogue.H0(TestCatalogue.FremoSingleTrack);

    private static EndProfile NewProfile() => KnownProfile.Copy("REGISTRY-1");

    /// <summary>The user's catalogue is the test catalogue, as if imported.</summary>
    private void WithTestCatalogue() => _workbench.Values[CatalogueService.UserCatalogueKey] = TestCatalogue.Json;

    [TestMethod]
    public async Task ANewUsersCatalogueIsEmpty()
    {
        var catalogue = await Service().GetAsync();

        Assert.IsEmpty(catalogue.Standards);
        Assert.IsEmpty(catalogue.EndProfiles);
    }

    [TestMethod]
    public async Task AStandardNeedsOnlyANameAndAScale()
    {
        WithTestCatalogue();
        var standard = new ModuleStandard { Id = Guid.NewGuid(), ShortName = "REGISTRY-STANDARD", Scale = new() { ShortName = "H0" }, OperatorSpaceDepth = -1 };

        var problems = await Service().SaveStandardAsync(standard);

        Assert.IsEmpty(problems, "No gauge, and values Module Draw doesn't use, are no problem.");
        var checker = new CatalogueProblems(Service());
        await checker.CheckAsync();
        Assert.IsFalse(checker.Problems.Any(p => p.Id == standard.Id));
    }

    [TestMethod]
    public async Task TheCatalogueIsTheUsersOwn()
    {
        var standard = TestCatalogue.Instance.Standards[0];
        await Service().SaveUserAsync(Catalogue.Empty with { Standards = [standard.With(edited => { edited.MinimumClearance = 999; })] });

        var catalogue = await Service().GetAsync();

        Assert.AreEqual(999, catalogue.FindStandard(standard.Id!.Value)!.MinimumClearance);
        Assert.HasCount(1, catalogue.Standards);
    }

    [TestMethod]
    public async Task ACatalogueFileBringsItsStandardsAddOnsAndOverrides()
    {
        _files.FilesToOpen = [new OpenedFile("test.catalogue.json", AppTestCatalogue.Json)];
        var service = Service();

        var preview = await service.PickImportAsync(ImportSourceKind.Files);
        Assert.IsNotNull(preview);
        Assert.IsTrue(preview.HasEntries);
        Assert.HasCount(AppTestCatalogue.Instance.Standards.Count, preview.Entries.Standards);
        await service.ApplyImportAsync(preview.Items, preview.Entries);

        var user = await Service().GetUserAsync();
        Assert.HasCount(AppTestCatalogue.Instance.Standards.Count, user.Standards);
        Assert.HasCount(AppTestCatalogue.Instance.AddOns.Count, user.AddOns);
        Assert.HasCount(AppTestCatalogue.Instance.Overrides.Count, user.Overrides);
        Assert.HasCount(AppTestCatalogue.Instance.EndProfiles.Count, user.EndProfiles);
    }

    [TestMethod]
    public async Task AnImportedStandardReplacesTheOneWithItsId()
    {
        WithTestCatalogue();
        var standard = TestCatalogue.Instance.Standards[0];
        var changed = TestCatalogue.Instance with { Standards = [standard.With(edited => { edited.MinimumClearance = 999; })], EndProfiles = [], AddOns = [], Overrides = [] };
        _files.FilesToOpen = [new OpenedFile("changed.catalogue.json", DrawingFileSerializer.Serialize(changed))];
        var service = Service();

        var preview = await service.PickImportAsync(ImportSourceKind.Files);
        await service.ApplyImportAsync([], preview!.Entries);

        var user = await Service().GetUserAsync();
        Assert.AreEqual(999, user.FindStandard(standard.Id!.Value)!.MinimumClearance);
        Assert.HasCount(TestCatalogue.Instance.Standards.Count, user.Standards);
    }

    [TestMethod]
    public async Task EndProfilesAreAddedToTheCatalogue()
    {
        WithTestCatalogue();
        var service = Service();

        await service.AddEndProfilesAsync([NewProfile()]);

        Assert.IsNotNull((await Service().GetUserAsync()).FindEndProfile("REGISTRY-1", KnownProfile.Scale));
    }

    [TestMethod]
    public async Task ImportedFilesAreComparedWithTheCatalogue()
    {
        WithTestCatalogue();
        _files.FilesToOpen =
        [
            new OpenedFile("new.tdendprofile", DrawingFileSerializer.Serialize(NewProfile())),
            new OpenedFile("same.tdendprofile", DrawingFileSerializer.Serialize(KnownProfile)),
            new OpenedFile("bad.tdendprofile", "{"),
        ];

        var preview = await Service().PickImportAsync(ImportSourceKind.Files);

        Assert.IsNotNull(preview);
        CollectionAssert.AreEqual(new[] { EndProfileImportStatus.New, EndProfileImportStatus.Unchanged }, preview.Items.Select(i => i.Status).ToArray());
        Assert.AreEqual("bad.tdendprofile", preview.Problems.Single().Name);
    }

    [TestMethod]
    public async Task EndProfilesAreImportedFromAZipArchive()
    {
        var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry("profiles/new.tdendprofile").Open(), Encoding.UTF8);
            writer.Write(DrawingFileSerializer.Serialize(NewProfile()));
        }
        _files.ArchiveToOpen = buffer.ToArray();

        var preview = await Service().PickImportAsync(ImportSourceKind.Archive);

        Assert.AreEqual("REGISTRY-1", preview?.Items.Single().Imported.Designation);
    }

    [TestMethod]
    public async Task CancelledImportReturnsNull() =>
        Assert.IsNull(await Service().PickImportAsync(ImportSourceKind.Files));

    [TestMethod]
    public async Task AppliedImportIsStoredInTheUserCatalogue()
    {
        _files.FilesToOpen = [new OpenedFile("new.tdendprofile", DrawingFileSerializer.Serialize(NewProfile()))];
        var service = Service();
        var preview = await service.PickImportAsync(ImportSourceKind.Files);

        await service.ApplyImportAsync(preview!.Items);

        var user = await Service().GetUserAsync();
        Assert.AreEqual("REGISTRY-1", user.EndProfiles.Single().Designation);
    }

    [TestMethod]
    public async Task CopyAndDeleteAUserProfile()
    {
        WithTestCatalogue();
        var service = Service();
        var copy = await service.CopyEndProfileAsync(KnownProfile.Id, "MY-PROFILE");
        Assert.IsNotNull((await service.GetAsync()).FindEndProfile(copy.Id));

        await service.DeleteEndProfileAsync(copy.Id);

        Assert.IsNull((await service.GetAsync()).FindEndProfile(copy.Id));
        Assert.IsNotNull((await service.GetAsync()).FindEndProfile(KnownProfile.Id));
    }

    [TestMethod]
    public async Task ExportSavesTheUserCatalogueAsANewFile()
    {
        WithTestCatalogue();
        var service = Service();
        await service.CopyEndProfileAsync(KnownProfile.Id, "MY-PROFILE");
        _files.SaveAsName = "mine.tdcatalogue";

        var saved = await service.ExportAsync();

        Assert.AreEqual("mine.tdcatalogue", saved?.Name);
        var (text, suggested, _, saveAs) = _files.Saves.Single();
        Assert.AreEqual((CatalogueService.ExportFileName, true), (suggested, saveAs));
        Assert.IsTrue(DrawingFileSerializer.DeserializeCatalogue(text).EndProfiles.Any(p => p.Designation == "MY-PROFILE"));
        Assert.AreEqual(ModuleDrawVersion.Current, DrawingFileSerializer.ReadHeader(text).AppVersion, "Exported by this version of Module Draw.");
    }

    [TestMethod]
    public void CopyNamesAreUnique()
    {
        var name = string.Join(" ", KnownProfile.Designation, "copy");
        var catalogue = TestCatalogue.Instance with { EndProfiles = [.. TestCatalogue.Instance.EndProfiles, KnownProfile.Copy(name)] };
        Assert.AreEqual(string.Join(" ", name, "2"), CatalogueService.CopyName(KnownProfile.Designation, KnownProfile.Scale, catalogue, "copy"));
    }

    [TestMethod]
    public async Task TheModuleRegistrysCatalogueIsFetchedForTheScaleAndCountryInTheSettings()
    {
        await new global::Tellurian.Trains.Drawing.App.Settings.SettingsService(_workbench).SaveAsync(new() { Scale = "H0", CountryId = global::Tellurian.Trains.Drawing.App.Settings.Countries.All.Single(c => c.Code == "SE").Id, ApiKey = "secret-key", AcceptedApiKey = "secret-key" });
        _registry.Json = TestCatalogue.Json;

        var preview = await Service().FetchFromModuleRegistryAsync();

        Assert.AreEqual(new Uri(ModuleRegistryClient.CatalogueUrl + "?scale=H0&country=SE"), _registry.Requested.Single());
        Assert.AreEqual("secret-key", _registry.Requests.Single().ApiKey, "The catalogue is fetched with the API key.");
        Assert.IsTrue(preview.HasEntries);
        Assert.HasCount(TestCatalogue.Instance.EndProfiles.Count, preview.Items);
        Assert.IsEmpty(preview.Problems);
    }

    [TestMethod]
    public async Task WithoutScaleAndCountryTheWholeCatalogueIsFetched()
    {
        await WithApiKeyAsync();
        _registry.Json = TestCatalogue.Json;

        await Service().FetchFromModuleRegistryAsync();

        Assert.AreEqual(new Uri(ModuleRegistryClient.CatalogueUrl), _registry.Requested.Single());
    }

    [TestMethod]
    [DataRow(false), DataRow(true)]
    public async Task ARegistryThatCantBeReachedIsReported(bool unreachable)
    {
        await WithApiKeyAsync();
        _registry.Unreachable = unreachable;
        _registry.Status = System.Net.HttpStatusCode.ServiceUnavailable;

        var ex = await Assert.ThrowsExactlyAsync<ModuleRegistryException>(() => Service().FetchFromModuleRegistryAsync());
        Assert.AreEqual(unreachable ? ModuleRegistryFailure.Unreachable : ModuleRegistryFailure.ErrorAnswer, ex.Failure);
    }

    [TestMethod]
    public async Task AnAnswerTheBrowserBlocksIsToldFromAnUnreachableRegistry()
    {
        await WithApiKeyAsync();
        _registry.Blocked = true;

        var ex = await Assert.ThrowsExactlyAsync<ModuleRegistryException>(() => Service().FetchFromModuleRegistryAsync());
        Assert.AreEqual(ModuleRegistryFailure.Blocked, ex.Failure);
        Assert.AreEqual((HttpMethod.Head, new Uri(ModuleRegistryClient.SiteUrl)), (_registry.Requests[^1].Method, _registry.Requests[^1].Address), "not under /api, where a call without a key counts towards a block");
    }

    [TestMethod]
    public async Task WithoutANetworkConnectionTheRegistryIsNotProbed()
    {
        _registry.Unreachable = true;
        var client = new ModuleRegistryClient(new HttpClient(_registry), () => Task.FromResult(false));

        var ex = await Assert.ThrowsExactlyAsync<ModuleRegistryException>(() => client.FetchAsync(null, null, "secret-key"));
        Assert.AreEqual(ModuleRegistryFailure.Offline, ex.Failure);
        Assert.HasCount(1, _registry.Requests);
    }

    [TestMethod]
    public async Task WithoutAnApiKeyTheCatalogueIsNotFetched()
    {
        var ex = await Assert.ThrowsExactlyAsync<ModuleRegistryException>(() => Service().FetchFromModuleRegistryAsync());

        Assert.AreEqual(ModuleRegistryFailure.NoApiKey, ex.Failure);
        Assert.IsEmpty(_registry.Requests);
    }

    [TestMethod]
    [DataRow(System.Net.HttpStatusCode.Unauthorized), DataRow(System.Net.HttpStatusCode.Forbidden)]
    public async Task AnApiKeyTheRegistryDoesntAcceptIsReported(System.Net.HttpStatusCode answer)
    {
        await WithApiKeyAsync();
        _registry.Status = answer;

        var ex = await Assert.ThrowsExactlyAsync<ModuleRegistryException>(() => Service().FetchFromModuleRegistryAsync());

        Assert.AreEqual(ModuleRegistryFailure.NotAllowed, ex.Failure);
    }

    /// <summary>A drawn profile that is the Registry's end profile 42, in the user's catalogue at <paramref name="revision"/>.</summary>
    private async Task<EndProfile> RegistryProfileAsync(int revision = 3)
    {
        var profile = KnownProfile.Copy("REGISTRY-42").With(p =>
        {
            p.Revision = revision;
            p.ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId, 42);
        });
        await Service().SaveEndProfileAsync(profile);
        return profile;
    }

    private async Task WithApiKeyAsync() =>
        await new global::Tellurian.Trains.Drawing.App.Settings.SettingsService(_workbench).SaveAsync(new() { ApiKey = "secret-key", AcceptedApiKey = "secret-key" });

    [TestMethod]
    public async Task ADrawingIsUploadedToTheRegistryAsANewRevision()
    {
        var profile = await RegistryProfileAsync(revision: 3);
        await WithApiKeyAsync();
        _registry.Json = """{"endProfileId":42,"widthMillimeter":500,"heightMillimeter":200}""";

        var (result, uploaded) = await Service().UploadToModuleRegistryAsync(profile);

        Assert.AreEqual(DrawingUploadStatus.Saved, result.Status);
        var request = _registry.Requests.Single();
        Assert.AreEqual((HttpMethod.Post, ModuleRegistryClient.EndProfileDrawingAddress(42), "secret-key"), (request.Method, request.Address, request.ApiKey));
        Assert.AreEqual(4, DrawingFileSerializer.DeserializeEndProfile(request.Body!).Revision);
        Assert.AreEqual(4, uploaded!.Revision);
        Assert.AreEqual(4, (await Service().GetUserAsync()).FindEndProfile(profile.Id)!.Revision);
    }

    [TestMethod]
    public async Task TheRevisionIsHigherThanTheCataloguesCopy()
    {
        var profile = await RegistryProfileAsync(revision: 7);
        await WithApiKeyAsync();

        await Service().UploadToModuleRegistryAsync(profile.With(p => p.Revision = 2));

        Assert.AreEqual(8, DrawingFileSerializer.DeserializeEndProfile(_registry.Requests.Single().Body!).Revision);
    }

    [TestMethod]
    public async Task WithoutAnApiKeyNothingIsSent()
    {
        var profile = await RegistryProfileAsync();

        var (result, uploaded) = await Service().UploadToModuleRegistryAsync(profile);

        Assert.AreEqual(DrawingUploadStatus.NoApiKey, result.Status);
        Assert.IsNull(uploaded);
        Assert.IsEmpty(_registry.Requests);
    }

    [TestMethod]
    public async Task AProfileThatIsntTheRegistrysIsNotSent()
    {
        await WithApiKeyAsync();

        var (result, _) = await Service().UploadToModuleRegistryAsync(NewProfile());

        Assert.AreEqual(DrawingUploadStatus.NotInRegistry, result.Status);
        Assert.IsEmpty(_registry.Requests);
    }

    [TestMethod]
    [DataRow(System.Net.HttpStatusCode.Conflict, DrawingUploadStatus.Conflict)]
    [DataRow(System.Net.HttpStatusCode.Forbidden, DrawingUploadStatus.NotAllowed)]
    [DataRow(System.Net.HttpStatusCode.Unauthorized, DrawingUploadStatus.NotAllowed)]
    [DataRow(System.Net.HttpStatusCode.BadRequest, DrawingUploadStatus.Refused)]
    public async Task ARefusedUploadTellsWhyAndLeavesTheCatalogue(System.Net.HttpStatusCode answer, DrawingUploadStatus expected)
    {
        var profile = await RegistryProfileAsync(revision: 3);
        await WithApiKeyAsync();
        _registry.Status = answer;
        _registry.Json = """{"title":"The drawing is older than the stored one.","status":409,"key":"EndProfileDrawingIsOlder"}""";

        var (result, uploaded) = await Service().UploadToModuleRegistryAsync(profile);

        Assert.AreEqual(expected, result.Status);
        Assert.AreEqual("The drawing is older than the stored one.", result.Message);
        Assert.IsNull(uploaded);
        Assert.AreEqual(3, (await Service().GetUserAsync()).FindEndProfile(profile.Id)!.Revision);
    }

    private static readonly Guid VenueId = new("3f0f4d0e-6a52-4f55-b2a6-2a9d1c1e0a77");

    /// <summary>A meeting venue of the Registry, as fetched, without a drawing or with one at <paramref name="revision"/>.</summary>
    private async Task<CatalogueLocality> RegistryVenueAsync(int? revision = null)
    {
        var venue = new CatalogueLocality
        {
            Id = VenueId,
            Name = "Folkets hus",
            Address = "Storgatan 1, 331 30 Värnamo",
            Country = "SE",
            ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.LocalityId, 17),
        };
        if (revision is int r) venue = venue.WithDrawing(venue.NewDrawing(20000, 12000).With(d => d.Revision = r));
        await Service().SaveUserAsync(Catalogue.Empty with { Localities = [venue] });
        return venue;
    }

    [TestMethod]
    public async Task ADrawingOfAVenueIsSavedAsTheVenuesDrawing()
    {
        var venue = await RegistryVenueAsync();

        await Service().SaveLocalityDrawingAsync(venue.NewDrawing(30000, 15000));

        var saved = (await Service().GetUserAsync()).Localities.Single();
        Assert.AreEqual("Storgatan 1, 331 30 Värnamo", saved.Address);
        Assert.AreEqual(30000.0 * 15000, saved.Drawing!.FloorArea, TestTolerance.Precision);
    }

    [TestMethod]
    public async Task ADrawingOfAVenueIsUploadedToTheRegistryAsANewRevision()
    {
        var venue = await RegistryVenueAsync(revision: 2);
        await WithApiKeyAsync();
        _registry.Json = """{"localityId":17}""";

        var (result, uploaded) = await Service().UploadToModuleRegistryAsync(venue.Drawing!);

        Assert.AreEqual(DrawingUploadStatus.Saved, result.Status);
        var request = _registry.Requests.Single();
        Assert.AreEqual((HttpMethod.Post, ModuleRegistryClient.LocalityDrawingAddress(17), "secret-key"), (request.Method, request.Address, request.ApiKey));
        Assert.AreEqual(3, DrawingFileSerializer.DeserializeLocalityDrawing(request.Body!).Revision);
        Assert.AreEqual(3, uploaded!.Revision);
        Assert.AreEqual(3, (await Service().GetUserAsync()).FindLocality(VenueId)!.Drawing!.Revision);
    }

    [TestMethod]
    public async Task ALocalityDrawingThatIsntTheRegistrysIsNotSent()
    {
        await WithApiKeyAsync();

        var (result, _) = await Service().UploadToModuleRegistryAsync(LocalityDrawing.Rectangle("Club room", 8000, 5000));

        Assert.AreEqual(DrawingUploadStatus.NotInRegistry, result.Status);
        Assert.IsEmpty(_registry.Requests);
    }

    [TestMethod]
    public async Task ARefusedLocalityDrawingLeavesTheCatalogue()
    {
        var venue = await RegistryVenueAsync(revision: 2);
        await WithApiKeyAsync();
        _registry.Status = System.Net.HttpStatusCode.Conflict;
        _registry.Json = """{"title":"The locality drawing is older.","status":409}""";

        var (result, uploaded) = await Service().UploadToModuleRegistryAsync(venue.Drawing!);

        Assert.AreEqual(DrawingUploadStatus.Conflict, result.Status);
        Assert.IsNull(uploaded);
        Assert.AreEqual(2, (await Service().GetUserAsync()).FindLocality(VenueId)!.Drawing!.Revision);
    }

    [TestMethod]
    public async Task AVenueIsDeleted()
    {
        await RegistryVenueAsync();

        await Service().DeleteLocalityAsync(VenueId);

        Assert.IsEmpty((await Service().GetUserAsync()).Localities);
    }
}
