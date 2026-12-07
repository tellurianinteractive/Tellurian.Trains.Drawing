using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>
/// The catalogue in tabs: standards with their add-ons, end profiles with their overrides, and localities; and the
/// Module Registry's catalogue imported at once, since the Registry is the truth.
/// </summary>
[TestClass]
public sealed class CatalogueTabsTests
{
    private static IRenderedComponent<CataloguePage> Render(AppTestContext context, string? section = null) =>
        context.Render<CataloguePage>(p => p.Add(x => x.Section, section));

    [TestMethod]
    [DataRow(null, "standards", ".standards", null)]
    [DataRow("standards", "standards", ".standards", null)]
    [DataRow("endprofiles", "endprofiles", ".end-profiles", ".overrides")]
    [DataRow("localities", "localities", ".localities", null)]
    [DataRow("unknown", "standards", ".standards", null)]
    public void EachTabShowsItsOwnEntries(string? section, string active, string shown, string? alsoShown)
    {
        using var context = new AppTestContext();
        var page = Render(context, section);

        Assert.AreEqual("page", page.Find($"#tab-{active}").GetAttribute("aria-current"));
        Assert.HasCount(1, page.FindAll(".tabs a.active"));
        var sections = new[] { ".standards", ".end-profiles", ".overrides", ".localities" };
        foreach (var selector in sections)
        {
            var expected = selector == shown || selector == alsoShown;
            Assert.AreEqual(expected, page.FindAll(selector).Count > 0, selector);
        }
    }

    [TestMethod]
    public void EachStandardHasItsAddOnsBelowItInOneList()
    {
        using var context = new AppTestContext();
        context.UseCountry("SE");
        var catalogues = context.Services.GetRequiredService<CatalogueService>();
        var orphan = new StandardAddOn { Id = Guid.NewGuid(), BaseStandardId = Guid.NewGuid(), ShortName = "ORPHAN" };
        catalogues.SaveUserAsync(catalogues.GetUserAsync().Result.With(orphan)).Wait();
        var catalogue = catalogues.GetForChoicesAsync().Result;
        var page = Render(context);

        var rows = page.FindAll(".standards tbody tr").ToList();
        Assert.IsNotEmpty(catalogue.AddOns.Where(a => a.Id != orphan.Id), "The test needs add-ons with a standard.");
        foreach (var addOn in catalogue.AddOns.Where(a => a.Id != orphan.Id))
        {
            var row = rows.FindIndex(r => r.ClassList.Contains("add-on") && r.TextContent.Contains(addOn.ShortName, StringComparison.Ordinal));
            var standard = rows.FindLastIndex(row, r => r.ClassList.Contains("standard"));
            StringAssert.Contains(rows[standard].TextContent, catalogue.FindStandard(addOn.BaseStandardId)!.ShortName, addOn.ShortName);
        }
        var last = rows[^1];
        StringAssert.Contains(last.TextContent, "ORPHAN");
        Assert.IsNotNull(last.QuerySelector(".warning"), "An add-on whose standard is missing says so.");
        Assert.IsEmpty(page.FindAll(".add-ons"), "No separate list of add-ons.");
    }

    [TestMethod]
    public void TheTabsLeadToTheirAddresses()
    {
        using var context = new AppTestContext();
        var page = Render(context);

        CollectionAssert.AreEqual(new[] { "catalogue/standards", "catalogue/endprofiles", "catalogue/localities" },
            page.FindAll(".tabs a").Select(a => a.GetAttribute("href")).ToArray());
    }

    [TestMethod]
    public void TheEndProfilesAreListedByScaleStandardAndDesignation()
    {
        using var context = new AppTestContext();
        context.UseCountry("SE");
        var page = Render(context, "endprofiles");

        var designations = page.FindAll(".end-profiles tbody tr td:nth-child(3)").Select(td => td.TextContent).ToArray();
        CollectionAssert.AreEqual(TestCatalogue.Instance.EndProfiles.InCatalogueOrder().Select(p => p.Designation).ToArray(), designations);
    }

    [TestMethod]
    public void TheRegistrysCatalogueReplacesWhatDiffersWithoutAsking()
    {
        using var context = new AppTestContext();
        context.UseApiKey();
        // The Registry's end profile with the same designation and scale as one of the user's, but other tracks: a file
        // import would leave the choice to the user; from the Registry it is taken.
        var mine = TestCatalogue.H0(TestCatalogue.FremoDoubleTrack);
        var registrys = mine.Copy(mine.Designation).With(p =>
        {
            p.Id = mine.Id;
            p.Tracks = [.. p.Tracks.Take(1)];
        });
        context.Registry.Json = ModuleDrawFiles.Serialize(Catalogue.Empty with { EndProfiles = [registrys] });
        var page = Render(context, "endprofiles");

        page.Find("#fetch-registry").Click();

        page.WaitForAssertion(() => StringAssert.Contains(page.Find(".status").TextContent, "1 end profiles"));
        Assert.IsEmpty(page.FindAll(".import-preview"));
        Assert.HasCount(1, context.Services.GetRequiredService<CatalogueService>().GetUserAsync().Result.FindEndProfile(mine.Id)!.Tracks);
    }
}
