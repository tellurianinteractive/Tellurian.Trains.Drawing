using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>The catalogue's localities: the Module Registry's meeting venues, drawn or to be drawn, and uploaded (CA-7, EX-11).</summary>
[TestClass]
public sealed class CatalogueLocalityTests
{
    private const int RegistryId = 17;

    private static CatalogueLocality Venue(string name = "Folkets hus", string country = "SE") => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Address = "Storgatan 1, 331 30 Värnamo",
        Country = country,
        ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.LocalityId, RegistryId),
    };

    private static void Add(AppTestContext context, params CatalogueLocality[] localities)
    {
        var catalogues = context.Services.GetRequiredService<CatalogueService>();
        var user = catalogues.GetUserAsync().Result;
        catalogues.SaveUserAsync(localities.Aggregate(user, (catalogue, locality) => catalogue.With(locality))).Wait();
    }

    [TestMethod]
    public void TheVenuesOfTheUsersCountryAreListed()
    {
        using var context = new AppTestContext();
        context.UseCountry("SE");
        var drawn = Venue("Sporthallen");
        Add(context, Venue(), drawn.WithDrawing(drawn.NewDrawing(20000, 12000)), Venue("Hallen", country: "DK"));
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "localities"));

        var rows = page.FindAll(".localities tbody tr");
        Assert.HasCount(2, rows, "Not the Danish venue.");
        var undrawn = rows.Single(r => r.TextContent.Contains("Folkets hus"));
        StringAssert.Contains(undrawn.TextContent, "no drawing");
        Assert.IsNotNull(undrawn.QuerySelector("a.create-locality-drawing"));
        var withDrawing = rows.Single(r => r.TextContent.Contains("Sporthallen"));
        Assert.IsNotNull(withDrawing.QuerySelector(".edit-locality"));
        Assert.IsNull(withDrawing.QuerySelector("a.create-locality-drawing"));
    }

    [TestMethod]
    public void WithoutLocalitiesThePageSaysHowToGetThem()
    {
        using var context = new AppTestContext();
        context.UseApiKey();
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "localities"));

        StringAssert.Contains(page.Find("#no-localities").TextContent, "Fetch from the Module Registry");
    }

    [TestMethod]
    public void TheRegistrysVenuesComeWithItsCatalogue()
    {
        using var context = new AppTestContext(withCatalogue: false);
        context.UseCountry("SE");
        context.Registry.Json = ModuleDrawFiles.Serialize(Catalogue.Empty with { Localities = [Venue()] });
        context.UseApiKey();
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "localities"));

        page.Find("#fetch-registry").Click();

        page.WaitForAssertion(() => Assert.HasCount(1, page.FindAll(".localities tbody tr")));
    }

    [TestMethod]
    public void TheDrawingOfAVenueKeepsItsIdentity()
    {
        using var context = new AppTestContext();
        var venue = Venue();
        Add(context, venue);
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(NewLocalityDrawingPage.UrlFor(venue.Id));
        var page = context.Render<NewLocalityDrawingPage>();

        Assert.AreEqual(venue.Name, page.Find("#locality-name").GetAttribute("value"));
        Assert.IsTrue(page.Find("#locality-name").HasAttribute("readonly"));
        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));
        var drawn = DrawingFileSerializer.DeserializeLocalityDrawing(context.Workbench.Drafts.Values.Single().Json);
        Assert.AreEqual((venue.Id, venue.Name, venue.Address), (drawn.Id, drawn.Name, drawn.Address));
        Assert.AreEqual(RegistryId, CatalogueService.ModuleRegistryId(drawn.ExternalReferences), "The Registry id is kept, so the drawing can be uploaded.");
    }

    [TestMethod]
    public async Task ADrawingOfAVenueIsSavedInTheCatalogueAndUploaded()
    {
        using var context = new AppTestContext();
        await context.Services.GetRequiredService<global::Tellurian.Trains.Drawing.App.Settings.SettingsService>().SaveAsync(new() { ApiKey = "secret-key", AcceptedApiKey = "secret-key" });
        var venue = Venue();
        Add(context, venue);
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(ModuleDrawFiles.Serialize(venue.NewDrawing(20000, 12000)));
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue").Click();
        page.WaitForAssertion(() => Assert.IsTrue((context.Services.GetRequiredService<CatalogueService>().GetUserAsync().Result).FindLocality(venue.Id)!.HasDrawing));
        page.Find("#upload-to-registry").Click();

        page.WaitForAssertion(() => StringAssert.Contains(page.Find(".status").TextContent, venue.Name));
        Assert.AreEqual(ModuleRegistryClient.LocalityDrawingAddress(RegistryId), context.Registry.Requests.Single().Address);
        Assert.AreEqual(1, (await context.Services.GetRequiredService<CatalogueService>().GetUserAsync()).FindLocality(venue.Id)!.Drawing!.Revision);
    }

    [TestMethod]
    public async Task ALocalityDrawingThatIsntTheRegistrysHasNoUpload()
    {
        using var context = new AppTestContext();
        var (_, json) = Fakes.TestDrawings.LocalityDrawing();
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(json);
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#save-to-catalogue");
        Assert.IsEmpty(page.FindAll("#upload-to-registry"));
    }
}
