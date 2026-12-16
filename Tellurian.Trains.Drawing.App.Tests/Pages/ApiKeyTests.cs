using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>Fetching from and uploading to the Module Registry need the user's API key (AP-8): without a valid one, the buttons aren't shown.</summary>
[TestClass]
public sealed class ApiKeyTests
{
    [TestMethod]
    public void WithoutAnApiKeyFetchingIsNotShown()
    {
        using var context = new AppTestContext();
        var page = context.Render<CataloguePage>();

        page.WaitForElement("#import-files");
        Assert.IsEmpty(page.FindAll("#fetch-registry, #api-key-needed"));
    }

    [TestMethod]
    public void WithAnApiKeyTheCatalogueCanBeFetched()
    {
        using var context = new AppTestContext();
        context.UseApiKey();
        var page = context.Render<CataloguePage>();

        Assert.IsFalse(page.Find("#fetch-registry").HasAttribute("disabled"));
    }

    [TestMethod]
    public async Task WithoutAnApiKeyARegistryEndProfileCantBeUploaded()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("REGISTRY-42").With(p =>
            p.ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId, 42));
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue");
        AssertDisabled(page.Find("#upload-to-registry"));
        Assert.IsEmpty(page.FindAll("#choose-registry-target, #api-key-needed"));
        page.Find("#upload-to-registry").Click();
        Assert.IsEmpty(context.Registry.Requests);
    }

    [TestMethod]
    public async Task WithoutAnApiKeyARegistryLocalityDrawingCantBeUploaded()
    {
        using var context = new AppTestContext();
        var drawing = LocalityDrawing.Rectangle("Folkets hus", 20000, 12000);
        drawing.ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.LocalityId, 17);
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(ModuleDrawFiles.Serialize(drawing));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue");
        AssertDisabled(page.Find("#upload-to-registry"));
        Assert.IsEmpty(page.FindAll("#choose-registry-target, #api-key-needed"));
    }

    /// <summary>A Module Registry item of the File menu is shown without a valid key, but can't be chosen, and tells why.</summary>
    private static void AssertDisabled(AngleSharp.Dom.IElement item)
    {
        Assert.IsTrue(item.HasAttribute("disabled"));
        Assert.Contains("API key", item.GetAttribute("title"));
    }

    [TestMethod]
    public async Task ADrawingThatIsntTheRegistrysNeedsNoApiKey()
    {
        using var context = new AppTestContext();
        var (_, json) = Fakes.TestDrawings.LocalityDrawing();
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(json);
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue");
        Assert.IsEmpty(page.FindAll("#api-key-needed"));
    }

    /// <summary>Without a key, a drawing downloaded on the Registry's own pages is opened, changed, saved and uploaded there as a file.</summary>
    [TestMethod]
    [DataRow(DrawingFileKind.EndProfile), DataRow(DrawingFileKind.Locality), DataRow(DrawingFileKind.Module)]
    public async Task ADownloadedFileIsOpenedChangedAndSavedWithoutAnApiKey(DrawingFileKind kind)
    {
        await using var context = new AppTestContext();
        var references = new Func<string, Dictionary<string, System.Text.Json.JsonElement>>(key => Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, key, 42));
        var standard = TestCatalogue.Instance.FindStandard(TestCatalogue.FremoH0)!;
        var json = kind switch
        {
            DrawingFileKind.EndProfile => ModuleDrawFiles.Serialize(TestCatalogue.H0(TestCatalogue.FremoSingleTrack).With(p => p.ExternalReferences = references(Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId))),
            DrawingFileKind.Locality => ModuleDrawFiles.Serialize(LocalityDrawing.Rectangle("Folkets hus", 20000, 12000).With(l => l.ExternalReferences = references(Tellurian.Trains.Models.Layouts.ExternalReferences.LocalityId))),
            _ => ModuleDrawFiles.Serialize(ModuleFileContent.Create(
                new ModuleTemplate { Kind = ModuleTemplateKind.Straight, Name = "Tellby", Standard = standard, EndProfile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack), Straight = 1000 }
                    .Create(TestCatalogue.Instance).Module!.With(m => m.ExternalReferences = references(Tellurian.Trains.Models.Layouts.ExternalReferences.ModuleId)), TestCatalogue.Instance.FindEndProfile)),
        };
        context.Files.FilesToOpen = [new("downloaded.json", json, "handle")];
        var documents = context.Services.GetRequiredService<DrawingDocuments>();
        var draft = (await documents.OpenAsync()).Drafts.Single();
        await documents.UpdateAsync(draft.Id, json);
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save").Click();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Files.Saves));
        Assert.AreEqual("handle", context.Files.Saves[0].HandleId);
        Assert.AreEqual(42, RegistryDrawingService.RegistryIdOf(context.Workbench.Drafts[draft.Id] with { Json = context.Files.Saves[0].Text }), "the Registry recognises the file when it is uploaded there");
        Assert.IsEmpty(context.Registry.Requests);
    }
}
