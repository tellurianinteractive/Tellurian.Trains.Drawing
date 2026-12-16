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

    private static EndProfile B96 => TestCatalogue.H0(TestCatalogue.FremoSingleTrack);

    /// <summary>A 1000 mm straight module with 600 mm end plates and no end profiles, open in the editor.</summary>
    private static IRenderedComponent<DrawingPage> OpenPlatesOnly(AppTestContext context)
    {
        AutoDrawExit a = new() { Label = "A", Direction = ExitSide.Left, EndProfile = string.Empty };
        var module = ModuleAutoDraw.Create(new() { Name = "Plates", Standard = "FREMO/H0-RE", Straight = 1000, PlateWidth = PlateWidth, Exits = [a, a with { Label = "B", Direction = ExitSide.Right }] }, TestCatalogue.Instance).Module!;
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, TestCatalogue.Instance.FindEndProfile));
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
    public void PlatesWithoutEndProfilesAreProblems()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);

        var warnings = context.Services.GetRequiredService<DrawingProblems>().Warnings;

        CollectionAssert.IsSubsetOf(new[] { "End plate 1 has no end profile: give it under Ends.", "End plate 2 has no end profile: give it under Ends." }, warnings.ToList());
        Assert.AreEqual("Something here needs fixing: 2", page.Find("#pane-problems-moduleends").GetAttribute("title"));
    }

    [TestMethod]
    public void EndProfilesAreShownBesideThePlatesWhenAsked()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        Assert.IsEmpty(page.FindAll(".md-missing-profile"));

        page.Find("#show-end-profiles").Change(true);

        // On screen and on the print sheet, a rectangle beside each plate without an end profile.
        Assert.HasCount(4, page.FindAll(".md-missing-profile"));
        StringAssert.Contains(page.Markup, "End profile missing");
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
    public void SelectedEndPlateShowsItsCornersAsHandles()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        Assert.IsEmpty(page.FindAll("rect.editor-handle"));

        Click(page, Point.Origin);

        Assert.HasCount(2, page.FindAll("rect.editor-handle"));
    }

    [TestMethod]
    public void EndPlateIsMadeWiderInTheEndsPane()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        var middle = Drawing(page).EndPlate(1)!.Pose.Position;

        page.Find("#end-plate-width-1").Change("700");

        var plate = Drawing(page).EndPlate(1)!;
        Assert.AreEqual(700, plate.Width, TestTolerance.Precision);
        Assert.AreEqual(0, middle.DistanceTo(plate.Pose.Position), TestTolerance.Precision, "It keeps its middle.");
        Assert.AreEqual(PlateWidth, Drawing(page).EndPlate(2)!.Width, TestTolerance.Precision, "The other plate is as it was.");
    }

    [TestMethod]
    public void SelectedEndPlateIsDeleted()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        Assert.IsEmpty(page.FindAll("#delete-end-plate-1"), "Only a selected plate can be deleted.");
        Click(page, Point.Origin);

        page.Find("#delete-end-plate-1").Click();

        Assert.IsNull(Drawing(page).EndPlate(1));
        Assert.HasCount(1, Drawing(page).EndPlates);
        Assert.IsEmpty(page.FindAll("#delete-end-plate-2"), "The last plate can't be deleted.");
    }

    [TestMethod]
    public void DraggedEndPlateMovesAlongItself()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        var plate = Drawing(page).EndPlate(1)!;
        Click(page, Point.Origin);

        var canvas = page.FindComponent<DrawingCanvas>();
        canvas.InvokeAsync(() => canvas.Instance.PointerDown(0, 0, 0, 0, 0, 1, 0, "mouse")).Wait();
        canvas.InvokeAsync(() => canvas.Instance.PointerMove(30, 100, 0, 0, 0, 1, 0, "mouse")).Wait();
        canvas.InvokeAsync(() => canvas.Instance.PointerUp(30, 100, 0, 0, 0, 0, 0, "mouse")).Wait();

        var moved = Drawing(page).EndPlate(1)!;
        Assert.AreEqual(0, (plate.Pose.Position + new Vector(0, 100)).DistanceTo(moved.Pose.Position), TestTolerance.Precision, "Only along the plate.");
        Assert.AreEqual(plate.Width, moved.Width, TestTolerance.Precision);
    }

    [TestMethod]
    public void NewOperationLocationIsDrawnWithOnlyTheStraightTracksFromTheEnds()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewModulePage>();

        page.Find("#name").Change("Tellby");
        page.Find("#operation-location").Change(true);
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.HasCount(1, context.Workbench.Drafts));

        var module = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts.Values.Single().Json).Module;
        Assert.HasCount(2, module.Drawing.Exits);
        Assert.HasCount(2, module.Drawing.TrackElements, "A straight track from each end plate, for the single-track end profiles.");
        Assert.IsTrue(module.Drawing.TrackElements.All(t => Math.Abs(t.TrackLength - ModuleAutoDraw.DefaultEndTrackLength) < TestTolerance.Precision));
        Assert.AreEqual("Tellby", module.OperationLocation?.Name);
        Assert.IsEmpty(module.Tracks, "No station tracks are made of them.");
    }

    [TestMethod]
    public void EndProfileIsChosenForAPlateAndPlacedAlongIt()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);

        page.Find("#end-profile-plate-1").Change(B96.Id.ToString());

        var exit = Drawing(page).ExitsOn(1).Single();
        Assert.AreEqual(B96.Id, exit.EndProfile!.Id);
        Assert.AreEqual(PlateWidth, Drawing(page).EndPlate(1)!.Width, TestTolerance.Precision);

        var fromUpperEdge = page.Find("#from-upper-edge-A");
        Assert.AreEqual("0", fromUpperEdge.GetAttribute("value"), "A plate's first end profile is placed at the module's upper edge.");
        fromUpperEdge.Input("12.5");
        fromUpperEdge.Change("12.5");

        Assert.AreEqual(12.5, UpperEdge(page, "A"), TestTolerance.Precision);
        page.Find("#undo").Click();
        Assert.AreEqual(0, UpperEdge(page, "A"), TestTolerance.Precision, "Moving can be undone.");
    }

    [TestMethod]
    public void SecondEndProfileIsAddedBelowTheFirstOnItsPlate()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        page.Find("#end-profile-plate-1").Change(B96.Id.ToString());

        page.Find("#add-end-profile-1").Click();

        var onPlate = Drawing(page).ExitsOn(1);
        Assert.HasCount(2, onPlate);
        Assert.AreEqual("C", onPlate[1].Label, "B is the label of the other plate, which has no end profile yet.");
        Assert.AreEqual(EndProfileAnalysis.PlateWidth(B96), UpperEdge(page, "C"), TestTolerance.Precision, "Right below the first.");
        page.Find("#from-upper-edge-C").Change("300.5");
        Assert.AreEqual(300.5, UpperEdge(page, "C"), TestTolerance.Precision);

        page.Find("#end-profile-C").Change(string.Empty);
        Assert.HasCount(1, Drawing(page).ExitsOn(1), "The added end profile can be taken away again.");
    }

    private static double UpperEdge(IRenderedComponent<DrawingPage> page, string label)
    {
        var drawing = Drawing(page);
        var exit = drawing.Exit(label)!;
        return Tellurian.Trains.Drawing.Editing.Modules.ModuleEnds.FromUpperEdge(drawing, exit, TestCatalogue.Instance.FindEndProfile(exit.EndProfile!.Id))!.Value;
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

        var fromUpperEdge = page.Find("#from-upper-edge-A");
        fromUpperEdge.Input("-300");
        fromUpperEdge.Change("-300");

        Assert.IsNotNull(page.Find("#track-beyond-A"));
    }

    // As in a drawing that crashed the editor: two end profiles that don't both fit on the plate, the second starting at
    // the plate's lower corner, so nothing of it with a width is on the plate.
    [TestMethod]
    public void AnEndProfileBeyondThePlateIsAProblemAndTheModuleStillOpens()
    {
        using var context = new AppTestContext();
        var page = OpenPlatesOnly(context);
        page.Find("#end-profile-plate-1").Change(B96.Id.ToString());

        var fromUpperEdge = page.Find("#from-upper-edge-A");
        fromUpperEdge.Input("600");
        fromUpperEdge.Change("600");

        Assert.IsNotNull(page.Find("#track-beyond-A"));
        Assert.Contains("End A: its end profile has a track outside end plate 1. Move the end profile or widen the plate under Ends.",
            context.Services.GetRequiredService<DrawingProblems>().Warnings);
    }
}
