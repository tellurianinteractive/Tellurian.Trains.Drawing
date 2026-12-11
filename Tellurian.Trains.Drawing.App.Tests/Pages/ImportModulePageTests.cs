using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>A module imported from a DXF file, given end profiles that fit its tracks, and created as a draft.</summary>
[TestClass]
public sealed class ImportModulePageTests
{
    [TestMethod]
    public void ImportedModuleGetsFittingEndProfilesAndBecomesADraft()
    {
        using var context = new AppTestContext();
        context.Files.FilesToOpen = [new OpenedFile("Straight.dxf", StraightModuleDxf())];
        var page = context.Render<ImportModulePage>();

        page.Find(".toolbar button").Click();

        page.WaitForAssertion(() => Assert.HasCount(2, page.FindAll(".import-plate")));
        Assert.AreEqual("Straight", page.Find("#name").GetAttribute("value"));
        foreach (var plate in new[] { 1, 2 })
        {
            Assert.IsNotEmpty(page.FindAll($"#fit-{plate} option"), "Single-track end profiles fit the track.");
            page.Find($"#add-{plate}").Click();
            page.WaitForAssertion(() => Assert.HasCount(1, page.FindAll($"#plate-{plate} .import-plate-profiles li")));
            Assert.IsEmpty(page.FindAll($"#fit-{plate}"), "The plate's only track has its end profile.");
        }

        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));
        var draft = context.Workbench.Drafts.Values.Single();
        Assert.AreEqual("Straight", draft.Name);
        var module = DrawingFileSerializer.DeserializeModule(draft.Json).Module;
        Assert.HasCount(2, module.Drawing.Exits);
        Assert.IsNotNull(module.Standard);
        Assert.EndsWith($"drawing/{draft.Id}", context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    [TestMethod]
    public void SketchUpUsersAreOfferedSkp2ModuleFromTheAppsOwnSite()
    {
        using var context = new AppTestContext();
        var page = context.Render<ImportModulePage>();

        var link = page.Find("#skp2module a");

        Assert.AreEqual(ImportModulePage.Skp2ModuleDownload, link.GetAttribute("href"));
        Assert.IsTrue(link.HasAttribute("download"), "A download, not a page of the app.");
    }

    [TestMethod]
    public void TheDeployPutsSkp2ModuleWhereThePageLinks()
    {
        var workflow = File.ReadAllText(Path.Combine(RepositoryPaths.Root, ".github", "workflows", "build-and-deploy.yml"));

        Assert.Contains($"publish/wwwroot/{ImportModulePage.Skp2ModuleDownload}", workflow, StringComparison.Ordinal);
    }

    [TestMethod]
    public void AFileThatIsntAModuleIsReported()
    {
        using var context = new AppTestContext();
        context.Files.FilesToOpen = [new OpenedFile("Notes.dxf", "These are notes.\nNot a drawing.")];
        var page = context.Render<ImportModulePage>();

        page.Find(".toolbar button").Click();

        page.WaitForAssertion(() => Assert.AreEqual("No module could be made from Notes.dxf.", page.Find(".error").TextContent));
        Assert.Contains("The file can't be read as a DXF drawing. Save the drawing as an ASCII DXF file.", page.Find(".import-findings").TextContent);
        Assert.IsEmpty(page.FindAll(".import-plate"));
    }

    [TestMethod]
    public void ACancelledPickerChangesNothing()
    {
        using var context = new AppTestContext();
        context.Files.FilesToOpen = null;
        var page = context.Render<ImportModulePage>();

        page.Find(".toolbar button").Click();

        Assert.IsEmpty(page.FindAll(".error"));
        Assert.IsEmpty(page.FindAll(".import-preview"));
    }

    /// <summary>A 1000 × 500 mm box with a track along its middle from end to end, as lines of a DXF file.</summary>
    private static string StraightModuleDxf()
    {
        (double, double, double, double)[] lines = [(0, 0, 1000, 0), (1000, 0, 1000, 500), (1000, 500, 0, 500), (0, 500, 0, 0), (0, 250, 1000, 250)];
        var entities = string.Concat(lines.Select(l => string.Create(CultureInfo.InvariantCulture,
            $"0\nLINE\n8\n0\n10\n{l.Item1}\n20\n{l.Item2}\n11\n{l.Item3}\n21\n{l.Item4}\n")));
        return $"0\nSECTION\n2\nENTITIES\n{entities}0\nENDSEC\n0\nEOF\n";
    }
}
