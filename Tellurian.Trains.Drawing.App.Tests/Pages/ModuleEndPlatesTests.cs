using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Editors;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Models.Drawings.Components;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>
/// A module drawn with its end plates before it has end profiles: made on the New module page, and given end profiles
/// in the module editor by choosing one for a plate, placed along it to the millimetre.
/// </summary>
[TestClass]
public sealed class ModuleEndPlatesTests
{
    private const double PlateWidth = 600;

    private static EndProfile B96 => SampleCatalogue.Instance.FindEndProfile("FREMO-H0-B96", "H0")!;

    /// <summary>A 1000 mm straight module with 600 mm end plates and no end profiles, open in the editor.</summary>
    private static IRenderedComponent<DrawingPage> OpenPlatesOnly(AppTestContext context)
    {
        AutoDrawExit a = new() { Label = "A", Direction = ExitSide.Left, EndProfile = string.Empty };
        var module = ModuleAutoDraw.Create(new() { Name = "Plates", Standard = "FREMO/H0-RE", Straight = 1000, PlateWidth = PlateWidth, Exits = [a, a with { Label = "B", Direction = ExitSide.Right }] }, SampleCatalogue.Instance).Module!;
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, SampleCatalogue.Instance.FindEndProfile));
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(json).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement(".ends-pane");
        return page;
    }

    private static ModuleDrawing Drawing(IRenderedComponent<DrawingPage> page) => page.FindComponent<ModuleEditor>().Instance.Current!.Module.Drawing;

    private static void Click(IRenderedComponent<DrawingPage> page, Point at)
    {
        var canvas = page.FindComponent<DrawingCanvas>();
        canvas.InvokeAsync(() => canvas.Instance.PointerDown(at.X, at.Y, 0, 0, 0, 1, 0, "mouse")).Wait();
        canvas.InvokeAsync(() => canvas.Instance.PointerUp(at.X, at.Y, 0, 0, 0, 0, 0, "mouse")).Wait();
    }

    [TestMethod]
    public void NewModuleCanBeMadeWithEndPlatesOnly()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewModulePage>();

        page.Find("#name").Change("Plates");
        page.Find("#endProfile").Change(Guid.Empty.ToString());
        Assert.IsNotNull(page.Find("#end-plates-only"));
        Assert.IsEmpty(page.FindAll("#secondEndProfile"), "Without end profiles there is no second one to choose.");
        page.Find("#width").Change("600");
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));

        var drawing = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts.Values.Single().Json).Module.Drawing;
        Assert.IsEmpty(drawing.Exits);
        Assert.HasCount(2, drawing.EndPlates);
        Assert.IsTrue(drawing.EndPlates.All(p => Math.Abs(p.Width - PlateWidth) < TestTolerance.Precision));
    }

    [TestMethod]
    public void EndPlatesOnlyNeedTheirWidth()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewModulePage>();

        page.Find("#endProfile").Change(Guid.Empty.ToString());
        page.Find("form").Submit();

        CollectionAssert.Contains(page.FindAll(".error li").Select(e => e.TextContent).ToList(), "Enter the width of the end plates.");
        Assert.IsEmpty(context.Workbench.Drafts);
    }

    [TestMethod]
    public void PlatesWithoutEndProfilesAreListed()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);

        Assert.AreEqual("End plate 1", page.Find("label[for=end-profile-plate-1]").TextContent);
        Assert.AreEqual(string.Empty, page.Find("#end-profile-plate-1").GetAttribute("value"));
        Assert.IsNotNull(page.Find("#end-profile-plate-2"));
    }

    [TestMethod]
    public void ClickingAnEndPlateSelectsIt()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);

        Click(page, Point.Origin);

        Assert.Contains("selected", page.Find("label[for=end-profile-plate-1]").ClassName ?? string.Empty);
        Assert.HasCount(1, page.FindAll(".editor-selected-plate"));
    }

    [TestMethod]
    public void EndProfileIsChosenForAPlateAndPlacedAlongIt()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);

        page.Find("#end-profile-plate-1").Change(B96.Id.ToString());

        var exit = Drawing(page).ExitsOn(1).Single();
        Assert.AreEqual(B96.Id, exit.EndProfile.Id);
        Assert.AreEqual(PlateWidth, Drawing(page).EndPlate(1)!.Width, TestTolerance.Precision);

        var offset = page.Find(".ends-pane .number-field-input");
        Assert.AreEqual("300", offset.GetAttribute("value"), "Centred on the plate.");
        offset.Input("250");
        offset.Change("250");

        Assert.AreEqual(-50, Drawing(page).ExitsOn(1).Single().PlateOffset, TestTolerance.Precision);
        page.Find("#undo").Click();
        Assert.AreEqual(0, Drawing(page).ExitsOn(1).Single().PlateOffset, TestTolerance.Precision, "Moving can be undone.");
    }

    [TestMethod]
    public void EndProfileCanBeTakenAwayFromAPlate()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        page.Find("#end-profile-plate-1").Change(B96.Id.ToString());

        page.Find("#end-profile-A").Change(string.Empty);

        Assert.IsEmpty(Drawing(page).Exits);
        Assert.IsNotNull(page.Find("#end-profile-plate-1"));
    }

    [TestMethod]
    public void TrackOutsideThePlateIsReported()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        page.Find("#end-profile-plate-1").Change(B96.Id.ToString());

        var offset = page.Find(".ends-pane .number-field-input");
        offset.Input("0");
        offset.Change("0");

        Assert.IsNotNull(page.Find("#track-beyond-plate-1"));
    }
}
