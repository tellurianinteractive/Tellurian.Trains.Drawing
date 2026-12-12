using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Editors;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

[TestClass]
public sealed class EndProfileEditorTests
{
    [TestMethod]
    public void NewEndProfileFromTheTemplateOpensInTheEditor()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewEndProfilePage>();

        page.Find("#designation").Change("MY-PROFILE");
        page.Find("#track-count").Change("2");
        page.Find("form").Submit();

        var draft = context.Workbench.Drafts.Values.Single();
        var profile = DrawingFileSerializer.DeserializeEndProfile(draft.Json);
        Assert.AreEqual(DrawingFileKind.EndProfile, draft.Kind);
        Assert.AreEqual("MY-PROFILE", profile.Designation);
        Assert.HasCount(2, profile.Tracks);
        Assert.IsTrue(profile.HasScrewHoles, "Copied from the standard's default profile.");
        Assert.EndsWith($"drawing/{draft.Id}", context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    [TestMethod]
    public void TheTemplateMeasuresThePlateFromTheTrackBed()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewEndProfilePage>();
        double Shown(string id) => double.Parse(page.Find(id).GetAttribute("value")!, System.Globalization.CultureInfo.InvariantCulture);

        Assert.AreEqual(TrackCrossSection.DefaultHeight, Shown("#track-height"), TestTolerance.Precision);
        page.Find("#designation").Change("BED");
        page.Find("#track-height").Change("5");
        page.Find("#height-from-track-bed").Change("104");
        page.Find("form").Submit();

        var profile = DrawingFileSerializer.DeserializeEndProfile(context.Workbench.Drafts.Values.Single().Json);
        Assert.AreEqual(5, profile.TrackHeight);
        Assert.AreEqual(-109, profile.Outline!.ToPath().Bounds.Min.Y, TestTolerance.Precision);
        Assert.AreEqual(-5, profile.Outline!.ToPath().Bounds.Max.Y, TestTolerance.Precision);
    }

    [TestMethod]
    public void DrawingPageShowsTheEditorWithDerivedProperties()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("EDIT-ME");
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#symmetry");
        Assert.AreEqual(profile.ScrewHoles.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), page.Find("#screw-hole-count").TextContent);
        Assert.IsNotNull(page.Find("#save-to-catalogue"));
        Assert.IsNotNull(page.FindComponent<EndProfileEditor>());
    }

    [TestMethod]
    public void OverlappingTracksAreShownAsAProblem()
    {
        using var context = new AppTestContext();
        var source = TestCatalogue.H0(TestCatalogue.FremoSingleTrack);
        var profile = source.Copy("OVERLAPPING").With(edited => { edited.Tracks = [.. source.Tracks, source.Tracks[0].With(t => t.Label = "X")]; });
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#symmetry");
        StringAssert.Contains(page.Find(".end-profile-problems").TextContent, "and X overlap");
    }

    [TestMethod]
    public void PlatePointsInTheSamePlaceAreShownAsAProblem()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("DOUBLE POINT").With(edited =>
        {
            edited.Plate = new PlateShape([new(-100, -10), new(0, -10), new(0, -10), new(100, -10)], -80);
            edited.Tracks = [];
            edited.ScrewHoles = [];
        });
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#symmetry");
        StringAssert.Contains(page.Find(".end-profile-problems").TextContent, "Points 2 and 3 of the plate's top edge are in the same place");
    }

    [TestMethod]
    public void ACatalogueProfileHasNoProblems()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("FINE");
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#symmetry");
        Assert.IsEmpty(page.FindAll(".end-profile-problems"));
    }

    [TestMethod]
    public void MirrorScrewHolesIsUndoable()
    {
        using var context = new AppTestContext();
        var source = TestCatalogue.H0(TestCatalogue.FremoSingleTrack);
        var profile = source.Copy("ONE-SIDED").With(edited => { edited.ScrewHoles = [.. source.ScrewHoles.Where(h => h.Center.X < -1)]; });
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement("#mirror-holes");
        var before = page.Find("#screw-hole-count").TextContent;

        page.Find("#mirror-holes").Click();
        Assert.AreNotEqual(before, page.Find("#screw-hole-count").TextContent);
        page.Find("#undo").Click();
        Assert.AreEqual(before, page.Find("#screw-hole-count").TextContent);
    }

    [TestMethod]
    public void HolesCanBeReappliedFromAnEndProfileOfTheSameStandard()
    {
        using var context = new AppTestContext();
        var source = TestCatalogue.Instance.EndProfiles.First(p => p.HasScrewHoles && p.HasOutline());
        var profile = source.Copy("NO-HOLES").With(edited => { edited.ScrewHoles = [new(new(0, -50), 8)]; });
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement("#reapply-holes");

        page.Find("#holes-from").Change(source.Id.ToString());
        page.Find("#reapply-holes").Click();

        Assert.AreEqual(source.ScrewHoles.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), page.Find("#screw-hole-count").TextContent,
            "The earlier hole is replaced by the source's, which all fit the same plate.");
        page.Find("#undo").Click();
        Assert.AreEqual("1", page.Find("#screw-hole-count").TextContent);
    }

    [TestMethod]
    public void AScrewHoleCanBeMadeAnOptionalGuidePinHole()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("HOLES");
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;
        // The editor reopens with its stored selection (AP-7); a click on the canvas would need JS.
        var state = new EditorState(0, 0, 1, ["ScrewHole:0"]);
        context.Workbench.SetValueAsync(EditorState.StorageKey(draft.Id.ToString()), System.Text.Json.JsonSerializer.Serialize(state, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))).Wait();
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#screw-hole-kind").Change(nameof(ScrewHoleKind.GuidePin));
        page.Find("#screw-hole-optional").Change(true);

        var hole = page.FindComponent<EndProfileEditor>().Instance.Current!.ScrewHoles[0];
        Assert.AreEqual((ScrewHoleKind.GuidePin, true), (hole.Kind, hole.IsOptional));
        Assert.AreEqual("ep-screw-hole guide-pin optional selected", page.Find("circle.guide-pin").GetAttribute("class"));
        page.Find("#undo").Click();
        Assert.IsFalse(page.FindComponent<EndProfileEditor>().Instance.Current!.ScrewHoles[0].IsOptional);
    }

    [TestMethod]
    public async Task SaveToCatalogueStoresTheProfile()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("TO-CATALOGUE");
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement("#save-to-catalogue").Click();

        var user = await context.Services.GetRequiredService<CatalogueService>().GetUserAsync();
        Assert.AreEqual("TO-CATALOGUE", user.FindEndProfile(profile.Id)?.Designation);
    }

    [TestMethod]
    public async Task ARegistryProfileIsUploadedToTheRegistry()
    {
        using var context = new AppTestContext();
        await context.Services.GetRequiredService<global::Tellurian.Trains.Drawing.App.Settings.SettingsService>().SaveAsync(new() { ApiKey = "secret-key", AcceptedApiKey = "secret-key" });
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("REGISTRY-42").With(p =>
            p.ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId, 42));
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#upload-to-registry").Click();

        page.WaitForAssertion(() => StringAssert.Contains(page.Find(".status").TextContent, "REGISTRY-42"));
        Assert.AreEqual(ModuleRegistryClient.EndProfileDrawingAddress(42), context.Registry.Requests.Single().Address);
        Assert.AreEqual(42, CatalogueService.ModuleRegistryId(DrawingFileSerializer.DeserializeEndProfile(context.Registry.Requests.Single().Body!)), "The file names the end profile it is a drawing of.");
    }

    [TestMethod]
    public async Task ARegistryProfileEditedFromTheCatalogueKeepsItsRegistryId()
    {
        using var context = new AppTestContext();
        await context.Services.GetRequiredService<global::Tellurian.Trains.Drawing.App.Settings.SettingsService>().SaveAsync(new() { ApiKey = "secret-key", AcceptedApiKey = "secret-key" });
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).With(p =>
            p.ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId, 7));
        await context.Services.GetRequiredService<CatalogueService>().SaveEndProfileAsync(profile);
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().EditAsync(DrawingFileSerializer.Serialize(profile));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue").Click();
        page.WaitForElement("#upload-to-registry").Click();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Registry.Requests));
        Assert.AreEqual(ModuleRegistryClient.EndProfileDrawingAddress(7), context.Registry.Requests.Single().Address);
        var catalogued = (await context.Services.GetRequiredService<CatalogueService>().GetUserAsync()).FindEndProfile(profile.Id)!;
        Assert.AreEqual(7, CatalogueService.ModuleRegistryId(catalogued));
    }

    [TestMethod]
    public async Task AProfileThatIsntTheRegistrysHasNoUpload()
    {
        using var context = new AppTestContext();
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("MINE")));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue");
        Assert.IsEmpty(page.FindAll("#upload-to-registry"));
    }

    [TestMethod]
    public async Task EditingACatalogueProfileReusesItsDraft()
    {
        using var context = new AppTestContext();
        var documents = context.Services.GetRequiredService<DrawingDocuments>();
        var json = DrawingFileSerializer.Serialize(TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("MINE"));

        var first = await documents.EditAsync(json);
        Assert.IsFalse(first.HasUnsavedChanges);
        var changed = await documents.UpdateAsync(first.Id, json);
        var second = await documents.EditAsync(json);

        Assert.AreEqual(first.Id, second.Id);
        Assert.IsTrue(second.HasUnsavedChanges, "The existing draft with its changes, not a new one.");
        Assert.AreEqual(changed.Modified, second.Modified);
    }

    [TestMethod]
    public async Task UpdateByIdKeepsTheFileNameSetByASave()
    {
        using var context = new AppTestContext();
        var documents = context.Services.GetRequiredService<DrawingDocuments>();
        var json = DrawingFileSerializer.Serialize(TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("SAVED"));
        var stale = await documents.CreateAsync(json);
        context.Files.SaveAsName = "saved.tdendprofile";
        await documents.SaveAsync(stale.Id, saveAs: true);

        var updated = await documents.UpdateAsync(stale.Id, json);

        Assert.AreEqual("saved.tdendprofile", updated.FileName);
    }

    [TestMethod]
    public void MeasuresFollowTheChosenOrigin()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("ORIGIN");
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement("#measure-origin");
        var plate = PlateShape.From(profile)!;
        string FirstPointX() => page.FindAll(".plate-points tbody tr")[0].QuerySelectorAll("input")[0].GetAttribute("value")!;
        Assert.AreEqual(NumberInput.Format(plate.Left, 1, System.Globalization.CultureInfo.CurrentCulture), FirstPointX());

        page.Find("#measure-origin").Change(nameof(MeasureOrigin.PlateLowerLeft));

        Assert.AreEqual("0", FirstPointX(), "The left edge is X = 0 measured from the lower left corner.");
        Assert.AreEqual("\"PlateLowerLeft\"", context.Workbench.Values[Editors.EndProfileEditor.MeasureOriginKey]);
    }
}
