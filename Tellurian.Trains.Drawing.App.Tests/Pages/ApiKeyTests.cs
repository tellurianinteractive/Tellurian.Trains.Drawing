using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>Fetching from and uploading to the Module Registry need the user's API key (AP-8): without it, the buttons are disabled and the page says why.</summary>
[TestClass]
public sealed class ApiKeyTests
{
    [TestMethod]
    public void WithoutAnApiKeyTheCatalogueCantBeFetched()
    {
        using var context = new AppTestContext();
        var page = context.Render<CataloguePage>();

        Assert.IsTrue(page.Find("#fetch-registry").HasAttribute("disabled"));
        StringAssert.Contains(page.Find("#api-key-needed").TextContent, "API key");
        Assert.IsNotNull(page.Find("#api-key-needed").QuerySelector($"a[href='{SettingsPage.Url}']"));
        Assert.AreEqual("How to get an API key", page.Find("#api-key-needed #help-settings").GetAttribute("title"));
    }

    [TestMethod]
    public void WithAnApiKeyTheCatalogueCanBeFetched()
    {
        using var context = new AppTestContext();
        context.UseApiKey();
        var page = context.Render<CataloguePage>();

        Assert.IsFalse(page.Find("#fetch-registry").HasAttribute("disabled"));
        Assert.IsEmpty(page.FindAll("#api-key-needed"));
    }

    [TestMethod]
    public async Task WithoutAnApiKeyARegistryEndProfileCantBeUploaded()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("REGISTRY-42").With(p =>
            p.ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId, 42));
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        Assert.IsTrue(page.WaitForElement("#upload-to-registry").HasAttribute("disabled"));
        page.WaitForElement("#api-key-needed");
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

        Assert.IsTrue(page.WaitForElement("#upload-to-registry").HasAttribute("disabled"));
        page.WaitForElement("#api-key-needed");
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
}
