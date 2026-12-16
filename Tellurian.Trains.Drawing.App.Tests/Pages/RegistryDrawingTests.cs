using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Tests.Fakes;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>Adding or replacing a drawing in the Module Registry from the drawing's page, without a file in between (EX-11).</summary>
[TestClass]
public sealed class RegistryDrawingTests
{
    private const int ModuleId = 12;

    private static string Module(int? registryId, int revision = 0, string name = "My drawing")
    {
        var module = new ModuleTemplate { Kind = ModuleTemplateKind.Straight, Name = name, Standard = TestCatalogue.Instance.FindStandard(TestCatalogue.FremoH0)!, EndProfile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack), Straight = 1000 }
            .Create(TestCatalogue.Instance).Module!.With(m =>
            {
                m.Revision = revision;
                if (registryId is int id) m.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, id);
            });
        return DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, TestCatalogue.Instance.FindEndProfile));
    }

    private static async Task<(Draft Draft, IRenderedComponent<DrawingPage> Page)> OpenAsync(AppTestContext context, string json)
    {
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(json);
        return (draft, context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id)));
    }

    private static void AnswerModules(AppTestContext context, bool hasDrawing = false)
    {
        context.Registry.Answers["GET modules/owners"] = () => (HttpStatusCode.OK, """[{"kind":"person","id":1,"name":"Stefan"},{"kind":"group","id":3,"name":"Module Club"}]""");
        context.Registry.Answers["GET modules"] = () => context.Registry.Requested[^1].Query.StartsWith("?groupId=3", StringComparison.Ordinal)
            ? (HttpStatusCode.OK, """[{"id":30,"name":"Clubby","scale":"H0","hasDrawing":false}]""")
            : (HttpStatusCode.OK, $$"""[{"id":{{ModuleId}},"name":"Tellby","configurationLabel":"Short","scale":"H0","hasDrawing":{{(hasDrawing ? "true" : "false")}}},{"id":13,"name":"N module","scale":"N","hasDrawing":false}]""");
    }

    [TestMethod]
    public async Task ARegistryModuleIsUploadedAsItsNextRevision()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        var (draft, page) = await OpenAsync(context, Module(ModuleId, revision: 4));

        page.Find("#upload-to-registry").Click();

        page.WaitForAssertion(() => Assert.AreEqual("My drawing is saved in the Module Registry, as revision 5.", page.Find(".status").TextContent));
        var (method, address, _, body) = context.Registry.Requests.Single();
        Assert.AreEqual((HttpMethod.Post, ModuleRegistryClient.ModuleDrawingAddress(ModuleId)), (method, address));
        Assert.AreEqual(5, DrawingFileSerializer.DeserializeModule(body!).Module.Revision);
        Assert.IsFalse(context.Workbench.Drafts[draft.Id].HasUnsavedChanges, "saved in the Registry");

        page.Find("#upload-to-registry").Click();
        page.WaitForAssertion(() => Assert.HasCount(2, context.Registry.Requests));
        Assert.AreEqual(6, DrawingFileSerializer.DeserializeModule(context.Registry.Requests[^1].Body!).Module.Revision, "the editor goes on from the uploaded revision");
    }

    [TestMethod]
    public async Task SavedInTheRegistryCountsAsSavedAlsoWhenItHasAFile()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        var (draft, page) = await OpenAsync(context, Module(ModuleId, revision: 4));
        context.Workbench.Drafts[draft.Id] = context.Workbench.Drafts[draft.Id] with { FileName = "tellby.module.json", HasUnsavedChanges = true };
        page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.Find("#upload-to-registry").Click();

        page.WaitForAssertion(() => Assert.IsFalse(context.Workbench.Drafts[draft.Id].HasUnsavedChanges));
        Assert.IsNotNull(page.Find(".badge.saved"));
    }

    [TestMethod]
    public async Task ARefusedModuleIsNotChanged()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        var (draft, page) = await OpenAsync(context, Module(ModuleId, revision: 4));
        context.Registry.Answers[$"POST modules/{ModuleId}/drawing"] = () => (HttpStatusCode.Conflict, """{"title":"The drawing is older."}""");

        page.Find("#upload-to-registry").Click();

        page.WaitForAssertion(() => Assert.Contains("The drawing is older.", page.Find(".drawing-notices .error").TextContent));
        Assert.AreEqual(4, DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts[draft.Id].Json).Module.Revision);
        Assert.IsTrue(context.Workbench.Drafts[draft.Id].HasUnsavedChanges);
    }

    [TestMethod]
    public async Task ADrawingIsGivenToAModuleWithoutOne()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        AnswerModules(context);
        var (draft, page) = await OpenAsync(context, Module(null));
        Assert.IsEmpty(page.FindAll("#upload-to-registry"));

        page.Find("#choose-registry-target").Click();
        page.WaitForElement("#registry-choice");
        CollectionAssert.AreEqual(new[] { "Choose…", "Tellby Short (no drawing)" }, page.FindAll("#registry-choice option").Select(o => o.TextContent).ToArray(), "only modules of the scale");
        Assert.IsTrue(page.Find("#save-to-registry").HasAttribute("disabled"));
        page.Find("#registry-choice").Change(ModuleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        page.Find("#save-to-registry").Click();

        page.WaitForAssertion(() => Assert.Contains("saved in the Module Registry", page.Find(".status").TextContent));
        var module = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts[draft.Id].Json).Module;
        Assert.AreEqual(("Tellby", "Short", (int?)ModuleId), (module.Name, module.ConfigurationLabel, module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId)));
        Assert.IsNotEmpty(page.FindAll("#upload-to-registry"), "from now on it is the Registry's module");
        Assert.IsEmpty(page.FindAll("#registry-target"));
    }

    [TestMethod]
    public async Task TheModulesOfAGroupCanBeChosen()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        AnswerModules(context);
        var (_, page) = await OpenAsync(context, Module(null));
        page.Find("#choose-registry-target").Click();

        page.WaitForElement("#registry-choice");
        page.Find("#owner-search").Input("cl");
        page.Find("#owner-matches button").Click();

        page.WaitForAssertion(() => Assert.Contains("Clubby", page.Find("#registry-choice").TextContent));
    }

    [TestMethod]
    public async Task ReplacingADrawingIsConfirmed()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        AnswerModules(context, hasDrawing: true);
        context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var (_, page) = await OpenAsync(context, Module(null));
        page.Find("#choose-registry-target").Click();
        page.WaitForElement("#registry-choice").Change(ModuleId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.AreEqual("Replace the drawing", page.Find("#save-to-registry").TextContent.Trim());

        page.Find("#save-to-registry").Click();

        Assert.IsTrue(context.Registry.Requests.All(r => r.Method == HttpMethod.Get), "declined, so nothing is saved");
    }

    [TestMethod]
    public async Task AnEndProfileDrawingReplacesTheRegistrys()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var entry = TestCatalogue.H0(TestCatalogue.FremoSingleTrack);
        var registryId = CatalogueService.ModuleRegistryId(entry)!.Value;
        var mine = TestCatalogue.H0(TestCatalogue.FremoSingleTrackFlat).Copy("MINE");
        var (draft, page) = await OpenAsync(context, DrawingFileSerializer.Serialize(mine));

        page.Find("#choose-registry-target").Click();
        page.WaitForElement("#registry-choice").Change(registryId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        page.Find("#save-to-registry").Click();
        page.WaitForAssertion(() => Assert.HasCount(1, context.Registry.Requests));

        var uploaded = DrawingFileSerializer.DeserializeEndProfile(context.Registry.Requests.Single().Body!);
        Assert.AreEqual((entry.Id, entry.Designation, entry.Revision + 1), (uploaded.Id, uploaded.Designation, uploaded.Revision));
        Assert.AreEqual(ModuleRegistryClient.EndProfileDrawingAddress(registryId), context.Registry.Requests.Single().Address);
        page.WaitForAssertion(() => Assert.EndsWith($"drawing/{entry.Id}", context.Services.GetRequiredService<NavigationManager>().Uri));
        Assert.IsFalse(context.Workbench.Drafts.ContainsKey(draft.Id));
        Assert.AreEqual(entry.Revision + 1, (await context.Services.GetRequiredService<CatalogueService>().GetUserAsync()).FindEndProfile(entry.Id)!.Revision);
    }

    [TestMethod]
    public async Task ALocalityDrawingIsGivenToAVenueWithoutOne()
    {
        await using var context = new AppTestContext();
        context.UseApiKey();
        var venue = new CatalogueLocality { Id = Guid.NewGuid(), Name = "Folkets hus", Address = "Storgatan 1", Country = "SE", ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.LocalityId, 8) };
        var catalogues = context.Services.GetRequiredService<CatalogueService>();
        await catalogues.SaveUserAsync(await catalogues.GetUserAsync() with { Localities = [venue] });
        var (_, page) = await OpenAsync(context, TestDrawings.LocalityDrawing("Hall sketch").Json);

        page.Find("#choose-registry-target").Click();
        page.WaitForElement("#registry-choice").Change("8");
        page.Find("#save-to-registry").Click();
        page.WaitForAssertion(() => Assert.HasCount(1, context.Registry.Requests));

        var uploaded = DrawingFileSerializer.DeserializeLocalityDrawing(context.Registry.Requests.Single().Body!);
        Assert.AreEqual((venue.Id, "Folkets hus", "Storgatan 1", 8), (uploaded.Id, uploaded.Name, uploaded.Address, CatalogueService.ModuleRegistryId(uploaded.ExternalReferences)));
        Assert.IsTrue((await catalogues.GetUserAsync()).FindLocality(venue.Id)!.HasDrawing);
    }

    [TestMethod]
    public async Task WithoutAnApiKeyTheRegistryItemIsShownButCantBeChosen()
    {
        await using var context = new AppTestContext();
        var (_, page) = await OpenAsync(context, Module(null));

        Assert.IsEmpty(page.FindAll("#upload-to-registry"));
        Assert.IsTrue(page.Find("#choose-registry-target").HasAttribute("disabled"));
        page.Find("#choose-registry-target").Click();
        Assert.IsEmpty(page.FindAll("#registry-choice"));
        Assert.IsEmpty(context.Registry.Requests);
    }
}
