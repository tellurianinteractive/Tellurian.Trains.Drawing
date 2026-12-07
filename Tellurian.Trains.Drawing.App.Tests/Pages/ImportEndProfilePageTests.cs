using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>An end profile of the catalogue drawn anew from a DXF drawing, and opened as a draft to check and upload.</summary>
[TestClass]
public sealed class ImportEndProfilePageTests
{
    private const string Designation = "FREMO-H0-B96";

    [TestMethod]
    public void TheDrawingReplacesTheShapeOfTheEndProfileChosenAndBecomesADraft()
    {
        using var context = new AppTestContext();
        var existing = SampleCatalogue.Instance.EndProfiles.Single(p => p.Designation == Designation);
        context.Files.FilesToOpen = [new OpenedFile("B96.dxf", EndPlateDxf())];
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(ImportEndProfilePage.UrlFor(existing.Id));
        var page = context.Render<ImportEndProfilePage>();

        page.Find(".toolbar button").Click();

        page.WaitForAssertion(() => Assert.IsNotNull(page.Find("#imported-profile")));
        Assert.IsNotNull(page.Find("#current-profile"), "The end profile as it is now, to compare with.");
        Assert.Contains("The rails aren't drawn: rail top is taken to be 4 mm above the track bed.", page.Find(".import-findings").TextContent);

        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));
        var draft = context.Workbench.Drafts.Values.Single();
        var profile = DrawingFileSerializer.DeserializeEndProfile(draft.Json);
        Assert.AreEqual(existing.Id, profile.Id, "The same end profile, so saving it replaces the one in the catalogue.");
        Assert.AreEqual(Designation, profile.Designation, StringComparer.Ordinal);
        Assert.AreEqual(400, profile.Plate!.Width, TestTolerance.Precision);
        Assert.HasCount(1, profile.Tracks);
        Assert.EndsWith($"drawing/{draft.Id}", context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    [TestMethod]
    public void AFileWithoutAnEndPlateIsReported()
    {
        using var context = new AppTestContext();
        context.Files.FilesToOpen = [new OpenedFile("Notes.dxf", "These are notes.\nNot a drawing.")];
        var page = context.Render<ImportEndProfilePage>();

        page.Find(".toolbar button").Click();

        page.WaitForAssertion(() => Assert.AreEqual("No end profile could be made from Notes.dxf.", page.Find(".error").TextContent));
        Assert.IsEmpty(page.FindAll("#imported-profile"));
    }

    /// <summary>A plate 400 wide and 100 high with a track bed 40 wide raised 5 at its middle.</summary>
    private static string EndPlateDxf()
    {
        (double, double)[] corners = [(0, 0), (400, 0), (400, 100), (220, 100), (220, 105), (180, 105), (180, 100), (0, 100)];
        var lines = corners.Select((c, i) => (c, corners[(i + 1) % corners.Length]));
        var entities = string.Concat(lines.Select(l => string.Create(CultureInfo.InvariantCulture,
            $"0\nLINE\n8\n0\n10\n{l.Item1.Item1}\n20\n{l.Item1.Item2}\n11\n{l.Item2.Item1}\n21\n{l.Item2.Item2}\n")));
        return $"0\nSECTION\n2\nENTITIES\n{entities}0\nENDSEC\n0\nEOF\n";
    }
}
