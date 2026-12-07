using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

[TestClass]
public sealed class CataloguePageTests
{
    [TestMethod]
    [DataRow(null), DataRow("DE")]
    public void OutsideSwedenTheMmmEntriesAreNotListed(string? country)
    {
        using var context = new AppTestContext();
        if (country is not null) context.UseCountry(country);
        var page = context.Render<CataloguePage>();

        var standards = page.FindAll(".standards tbody tr.standard").Select(r => r.TextContent).ToArray();
        Assert.IsNotEmpty(standards);
        Assert.IsFalse(standards.Any(s => s.Contains("MMM", StringComparison.Ordinal)), string.Join(" | ", standards));
        Assert.IsEmpty(page.FindAll(".standards tbody tr.add-on"));
        var endProfiles = context.Render<CataloguePage>(p => p.Add(x => x.Section, "endprofiles"));
        Assert.IsNotEmpty(endProfiles.FindAll(".end-profiles tbody tr"));
        Assert.IsLessThan(TestCatalogue.Instance.EndProfiles.Count, endProfiles.FindAll(".end-profiles tbody tr").Count);
    }

    // The catalogue opened without a tab, e.g. from the menu, shows the tab chosen last.
    [TestMethod]
    public void TheCatalogueOpensOnTheTabChosenLast()
    {
        using var context = new AppTestContext();
        var navigation = context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        context.Render<CataloguePage>(p => p.Add(x => x.Section, "endprofiles"));
        Assert.AreEqual("endprofiles", context.Workbench.Values[CataloguePage.TabKey]);

        context.Render<CataloguePage>();
        Assert.EndsWith("catalogue/endprofiles", navigation.Uri);
    }

    [TestMethod]
    public void ListsTheBuiltInEndProfilesAndStandards()
    {
        using var context = new AppTestContext();
        context.UseCountry("SE");
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "endprofiles"));
        Assert.HasCount(TestCatalogue.Instance.EndProfiles.Count, page.FindAll(".end-profiles tbody tr"));
        Assert.HasCount(TestCatalogue.Instance.Standards.Count, context.Render<CataloguePage>().FindAll(".standards tbody tr.standard"));
        Assert.IsTrue(page.FindAll(".end-profiles .badge").All(b => b.TextContent == "Built in"));
    }

    [TestMethod]
    public void ImportPreviewSelectsNewProfilesAndImportsThem()
    {
        using var context = new AppTestContext();
        var profile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Copy("REGISTRY-1");
        context.Files.FilesToOpen = [new OpenedFile("r.tdendprofile", DrawingFileSerializer.Serialize(profile))];
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "endprofiles"));

        page.Find("#import-files").Click();
        Assert.AreEqual("New", page.Find(".import-preview tbody td:nth-child(3)").TextContent);
        page.Find("#apply-import").Click();

        Assert.IsEmpty(page.FindAll(".import-preview"));
        StringAssert.Contains(page.Find(".status").TextContent, "1");
        Assert.IsTrue(page.FindAll(".end-profiles tbody tr").Any(r => r.TextContent.Contains("REGISTRY-1")));
    }

    [TestMethod]
    public void CopyAddsAUserProfile()
    {
        using var context = new AppTestContext();
        context.UseCountry("SE");
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "endprofiles"));
        // Only a drawn end profile can be copied; the first of the catalogue (scale 0) has no drawing.
        var first = TestCatalogue.Instance.EndProfiles.InCatalogueOrder().First(p => p.HasOutline());

        page.FindAll(".end-profiles tbody tr").First(r => r.QuerySelector(".create-drawing") is null).QuerySelector(".actions button")!.Click();

        StringAssert.Contains(page.Find(".status").TextContent, string.Join(" ", first.Designation, "copy"));
        Assert.HasCount(TestCatalogue.Instance.EndProfiles.Count + 1, page.FindAll(".end-profiles tbody tr"));
    }

    [TestMethod]
    public void AnEmptyCatalogueTellsHowToGetOne()
    {
        using var context = new AppTestContext(withCatalogue: false);
        var page = context.Render<CataloguePage>();

        StringAssert.Contains(page.Find("#catalogue-empty").TextContent, "Import a catalogue file");
        Assert.IsEmpty(page.FindAll(".standards tbody tr"));
    }

    [TestMethod]
    public void ImportingACatalogueFileFillsTheCatalogue()
    {
        using var context = new AppTestContext(withCatalogue: false);
        context.Files.FilesToOpen = [new OpenedFile("test.catalogue.json", TestCatalogue.Json)];
        var page = context.Render<CataloguePage>();

        page.Find("#import-files").Click();
        StringAssert.Contains(page.Find("#import-entries").TextContent, $"{TestCatalogue.Instance.Standards.Count} standards");
        page.Find("#apply-import").Click();

        Assert.IsEmpty(page.FindAll("#catalogue-empty"));
        Assert.IsNotEmpty(page.FindAll(".standards tbody tr"));
    }

    /// <summary>An end profile of the catalogue as the Module Registry gives one it has no drawing of.</summary>
    private static EndProfile Shapeless(AppTestContext context)
    {
        var like = TestCatalogue.H0(TestCatalogue.FremoSingleTrack);
        var profile = new EndProfile
        {
            Id = Guid.NewGuid(), Designation = "REGISTRY-SHAPELESS", Scale = like.Scale, Standards = [.. like.Standards],
            ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences.WithModuleRegistryId(null, Tellurian.Trains.Models.Layouts.ExternalReferences.EndProfileId, 42),
        };
        context.Services.GetRequiredService<CatalogueService>().SaveEndProfileAsync(profile).Wait();
        return profile;
    }

    [TestMethod]
    public void AnEndProfileWithoutAShapeCanBeDrawn()
    {
        using var context = new AppTestContext();
        var profile = Shapeless(context);
        var page = context.Render<CataloguePage>(p => p.Add(x => x.Section, "endprofiles"));

        var row = page.FindAll(".end-profiles tbody tr").Single(r => r.TextContent.Contains(profile.Designation));
        Assert.AreEqual(NewEndProfilePage.Url(profile.Id), row.QuerySelector("a.create-drawing")!.GetAttribute("href"));
        Assert.IsNull(row.QuerySelector(".edit-profile"));
        Assert.DoesNotContain("no drawing", row.TextContent);
    }

    [TestMethod]
    public void TheModuleRegistrysCatalogueIsImportedWithoutPreview()
    {
        using var context = new AppTestContext(withCatalogue: false);
        context.Registry.Json = TestCatalogue.Json;
        context.UseApiKey();
        var page = context.Render<CataloguePage>();

        page.Find("#fetch-registry").Click();

        page.WaitForAssertion(() => StringAssert.Contains(page.Find(".status").TextContent, "Imported from the Module Registry"));
        Assert.IsEmpty(page.FindAll(".import-preview"), "No preview: the Registry is the truth.");
        Assert.HasCount(TestCatalogue.Instance.EndProfiles.Count, context.Services.GetRequiredService<CatalogueService>().GetUserAsync().Result.EndProfiles);
        Assert.HasCount(TestCatalogue.Instance.Standards.Count, context.Services.GetRequiredService<CatalogueService>().GetUserAsync().Result.Standards);
    }

    [TestMethod]
    public void TheImportIsConfirmedAboveTheListOfEndProfiles()
    {
        using var context = new AppTestContext(withCatalogue: false);
        context.Files.FilesToOpen = [new OpenedFile("test.catalogue.json", TestCatalogue.Json)];
        context.UseApiKey();
        var page = context.Render<CataloguePage>();

        page.Find("#import-files").Click();

        var markup = page.Find(".import-preview").OuterHtml;
        StringAssert.Contains(page.Find("#import-confirm-help").TextContent, "Nothing is imported yet");
        Assert.IsLessThan(markup.IndexOf("<table", StringComparison.Ordinal), markup.IndexOf("id=\"apply-import\"", StringComparison.Ordinal));
        Assert.IsLessThan(markup.IndexOf("<table", StringComparison.Ordinal), markup.IndexOf("id=\"import-confirm-help\"", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ARegistryThatCantBeReachedIsShown()
    {
        using var context = new AppTestContext();
        context.Registry.Unreachable = true;
        context.UseApiKey();
        var page = context.Render<CataloguePage>();

        page.Find("#fetch-registry").Click();

        StringAssert.Contains(page.Find(".error").TextContent, "may be down");
    }

    [TestMethod]
    public void AnAnswerTheBrowserBlocksIsExplained()
    {
        using var context = new AppTestContext();
        context.Registry.Blocked = true;
        context.UseApiKey();
        var page = context.Render<CataloguePage>();

        page.Find("#fetch-registry").Click();

        StringAssert.Contains(page.Find(".error").TextContent, "doesn't accept requests from this web address");
    }

    [TestMethod]
    public void TheDrawingOfAnEndProfileWithoutAShapeKeepsItsIdentity()
    {
        using var context = new AppTestContext();
        var profile = Shapeless(context);
        context.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo(NewEndProfilePage.Url(profile.Id));
        var page = context.Render<NewEndProfilePage>();

        Assert.AreEqual(profile.Designation, page.Find("#designation").GetAttribute("value"));
        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));
        var drawn = DrawingFileSerializer.DeserializeEndProfile(context.Workbench.Drafts.Values.Single().Json);
        Assert.AreEqual((profile.Id, profile.Designation, profile.Scale), (drawn.Id, drawn.Designation, drawn.Scale));
        Assert.IsTrue(drawn.HasOutline());
        Assert.AreEqual(42, CatalogueService.ModuleRegistryId(drawn), "The Registry id is kept, so the drawing can be uploaded.");
    }

    [TestMethod]
    public void AModuleExitCantHaveAnEndProfileWithoutAShape()
    {
        using var context = new AppTestContext();
        var profile = Shapeless(context);
        var page = context.Render<NewModulePage>();

        Assert.IsFalse(page.FindAll("option").Any(o => o.TextContent.Contains(profile.Designation)));
    }
}
