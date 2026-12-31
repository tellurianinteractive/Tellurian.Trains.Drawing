using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Editors;
using Tellurian.Trains.Drawing.App.Layouts;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Translations;
using Tellurian.Trains.Drawing.Components.Layouts;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>Placing modules in the locality on the page: from the list, by typed measures and by dragging, with the checks and the page printed.</summary>
[TestClass]
public sealed class LayoutPlacingTests
{
    private static ModuleStandard Standard => TestCatalogue.Instance.FindStandard(TestCatalogue.FremoH0)!;

    private static ModuleFileContent Module(string name, ModuleTemplateKind kind = ModuleTemplateKind.Straight) =>
        ModuleFileContent.Create(
            new ModuleTemplate { Kind = kind, Name = name, Standard = Standard, EndProfile = TestCatalogue.H0(TestCatalogue.FremoSingleTrack), Straight = 1000, Radius = 2000, Angle = 30 }.Create(TestCatalogue.Instance).Module!,
            TestCatalogue.Instance.FindEndProfile);

    private static (Guid Id, IRenderedComponent<DrawingPage> Page) Open(AppTestContext context)
    {
        var layout = new LayoutDrawingContent { PreferredStandard = Standard };
        layout.Include(Standard);
        foreach (var name in new[] { "Alfa", "Beta" }) layout.Take(Module(name));
        layout.Take(Module("Curve", ModuleTemplateKind.Curve));
        layout.Take(new() { Module = new() { Name = "Undrawn", Standard = Standard } });
        var plan = new LayoutDrawing { Id = Guid.NewGuid(), Name = "Autumn", Locality = LocalityDrawing.Rectangle("Club hall", 10000, 6000), Layout = layout };
        context.Workbench.Drafts[plan.Id] = new() { Id = plan.Id, Kind = DrawingFileKind.Layout, Name = plan.Name, Json = DrawingFileSerializer.Serialize(plan), Modified = context.Time.GetUtcNow() };
        return (plan.Id, context.Render<DrawingPage>(p => p.Add(d => d.Id, plan.Id)));
    }

    private static LayoutDrawing Current(IRenderedComponent<DrawingPage> page) => page.FindComponent<LayoutDrawingEditor>().Instance.Current!;

    private static void Place(IRenderedComponent<DrawingPage> page, string name)
    {
        var id = Current(page).Layout.Modules.Single(m => m.Module.Name == name).Id;
        page.Find($".place-module[data-module='{id}']").Click();
    }

    private static string[] Order(IRenderedComponent<DrawingPage> page) => [.. page.FindAll("#layout-order .link").Select(b => b.TextContent)];

    [TestMethod]
    public void ModulesAreJoinedOneAfterTheOther()
    {
        using var context = new AppTestContext();
        var (id, page) = Open(context);
        Assert.AreEqual("Place", page.FindAll(".place-module")[0].TextContent);
        Assert.IsTrue(page.FindAll(".place-module").Single(b => b.ParentElement!.TextContent.Contains("Undrawn", StringComparison.Ordinal)).HasAttribute("disabled"));

        Place(page, "Alfa");
        Assert.AreEqual("Join", page.FindAll(".place-module")[0].TextContent, "its free end is chosen");
        Place(page, "Curve");
        Place(page, "Beta");

        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Order(page));
        Assert.HasCount(3, page.FindAll(".editor-canvas .drawing-canvas .lm-module"));
        Assert.HasCount(2, page.FindAll(".joint-mark"));
        Assert.HasCount(1, page.FindAll(".place-module"), "only the one without a drawing is left");
        context.Time.Advance(TimeSpan.FromMinutes(1));
        page.WaitForAssertion(() => Assert.HasCount(3, DrawingFileSerializer.DeserializeLayoutDrawing(context.Workbench.Drafts[id].Json).Layout.Lines.Single().Entries));
    }

    private static int IdOf(IRenderedComponent<DrawingPage> page, string name) => Current(page).Layout.Modules.Single(m => m.Module.Name == name).Id;

    private static void Drag(IRenderedComponent<DrawingPage> page, string name, string to)
    {
        page.Find($"[data-drag-module='{IdOf(page, name)}']").DragStart();
        if (to != ".layout-modules") page.Find(to).DragEnter();
        page.Find(to).Drop();
    }

    [TestMethod]
    public void AModuleIsDraggedIntoALineAndToAnotherPlaceInIt()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);

        Drag(page, "Alfa", ".drop-line");
        Drag(page, "Beta", ".drop-gap:last-child");
        Drag(page, "Curve", ".drop-gap:first-child");
        CollectionAssert.AreEqual(new[] { "Curve", "Alfa", "Beta" }, Order(page));
        Assert.HasCount(1, page.FindAll(".layout-line"));
        Assert.HasCount(1, page.FindAll(".place-module"), "only the one without a drawing is left in the collection");

        Drag(page, "Curve", $".line-module[data-drag-module='{IdOf(page, "Alfa")}']");
        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Order(page), "dropped on a module it comes after it");
        Assert.IsEmpty(page.FindAll(".over, .dragged"));

        Drag(page, "Beta", ".drop-line");
        Assert.HasCount(2, page.FindAll(".layout-line"));
        page.Find("#undo").Click();
        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Order(page));
    }

    [TestMethod]
    public void TheListsAreSideBySideAndAModuleIsDraggedBack()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Assert.HasCount(2, page.FindAll(".layout-lists > .pane"));
        Assert.IsFalse(page.Find(".add-modules").HasAttribute("open"), "there are modules already");
        foreach (var name in new[] { "Alfa", "Curve", "Beta" }) Place(page, name);

        Drag(page, "Curve", ".layout-modules");

        CollectionAssert.AreEqual(new[] { "Alfa", "Beta" }, Order(page));
        Assert.HasCount(2, page.FindAll(".place-module"));
        Drag(page, "Undrawn", ".drop-line");
        Assert.HasCount(1, page.FindAll(".layout-line"), "a module without a drawing can't be placed");
    }

    [TestMethod]
    public void SeveralModulesAreMovedTurnedAndTakenOutTogether()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        foreach (var name in new[] { "Alfa", "Curve", "Beta" }) Place(page, name);
        void Click(int row, bool ctrl = false, bool shift = false) => page.FindAll("#layout-order .link")[row].Click(new MouseEventArgs { CtrlKey = ctrl, ShiftKey = shift });
        Click(1);
        Assert.IsEmpty(page.FindAll("#selected-modules"));

        Click(2, shift: true);
        Assert.AreEqual("2 modules selected", page.Find("#selected-modules").TextContent);
        Assert.HasCount(2, page.FindAll(".line-module.selected"));
        Assert.HasCount(2, page.FindAll(".editor-canvas .lm-module.selected"));
        Assert.IsTrue(page.Find("#move-modules-later").HasAttribute("disabled"), "they are last");

        page.FindAll(".row-earlier")[2].Click();
        CollectionAssert.AreEqual(new[] { "Curve", "Beta", "Alfa" }, Order(page));
        page.Find("#flip-modules").Click();
        CollectionAssert.AreEqual(new[] { "Beta", "Curve", "Alfa" }, Order(page));
        Assert.HasCount(2, page.FindAll(".line-module.selected"), "still chosen");
        Drag(page, "Curve", ".drop-last");
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta", "Curve" }, Order(page));

        Click(1);
        Click(0, ctrl: true);
        Click(1, ctrl: true);
        Click(2, ctrl: true);
        Assert.IsTrue(page.Find("#flip-modules").HasAttribute("disabled"), "they don't follow each other");
        Press(page, "Delete");
        CollectionAssert.AreEqual(new[] { "Beta" }, Order(page));
        page.Find("#undo").Click();
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta", "Curve" }, Order(page), "one change");
        Click(0);
        Click(2, ctrl: true);
        page.FindAll(".row-take-out")[2].Click();
        CollectionAssert.AreEqual(new[] { "Beta" }, Order(page), "also by the button of one of them");
    }

    [TestMethod]
    public void AGroupOfModulesIsMadeMovedAndDissolved()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        foreach (var name in new[] { "Alfa", "Curve", "Beta" }) Place(page, name);
        string[] Modules() => [.. page.FindAll(".line-module .link").Select(b => b.TextContent)];
        page.FindAll("#layout-order .link")[1].Click();
        page.FindAll("#layout-order .link")[2].Click(new MouseEventArgs { ShiftKey = true });
        Assert.AreEqual("Group 1", page.Find("#new-group-name").GetAttribute("value"));
        page.Find("#new-group-name").Change("Station");
        page.Find("#group-modules").Click();

        Assert.AreEqual("Station", Current(page).Layout.ModuleGroups.Single().Name);
        Assert.AreEqual("Station", page.Find(".line-group .link").TextContent);
        Assert.HasCount(2, page.FindAll(".line-module.in-group"));
        Assert.HasCount(2, page.FindAll(".editor-canvas .lm-module-group.selected path"));
        Assert.HasCount(1, page.FindAll(".drawing-canvas .lm-label.module-group"));

        page.Find(".line-group .row-earlier").Click();
        CollectionAssert.AreEqual(new[] { "Curve", "Beta", "Alfa" }, Modules());
        Drag(page, "Beta", ".drop-last");
        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Modules(), "a dragged module brings its group");
        page.Find(".line-group .row-flip").Click();
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta", "Curve" }, Modules());

        page.Find(".group-fold").Click();
        CollectionAssert.AreEqual(new[] { "Alfa" }, Modules());
        page.Find(".group-fold").Click();
        page.FindAll(".line-module .link")[1].Click();
        Assert.HasCount(1, page.FindAll(".line-module.selected"));
        page.Find("#select-group").Click();
        Assert.HasCount(2, page.FindAll(".line-module.selected"));

        page.Find("#show-module-groups").Change(false);
        Assert.IsEmpty(page.FindAll(".lm-module-group, .lm-label.module-group"));
        page.Find("#ungroup-modules").Click();
        Assert.IsEmpty(Current(page).Layout.ModuleGroups);
        Assert.IsEmpty(page.FindAll(".line-group"));
        page.Find("#undo").Click();
        Assert.HasCount(1, page.FindAll(".line-group"));
    }

    [TestMethod]
    public void AModuleIsJoinedToTheEndChosenInItsList()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");
        var keyboard = page.FindComponent<Tellurian.Trains.Drawing.Components.Keyboard.EditorKeyboard>().Instance;
        page.InvokeAsync(() => keyboard.KeyDown("Escape", ctrl: false, shift: false, alt: false, meta: false)).Wait();
        Place(page, "Beta");
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta" }, Order(page), "joined also with nothing chosen");
        var (alfa, beta) = (IdOf(page, "Alfa"), IdOf(page, "Beta"));
        page.FindAll("#layout-order .link")[1].Click();
        Assert.AreEqual(ExitReference.To(alfa, ExitPlace.Right).ToString(), page.Find("#attached-to").GetAttribute("value"));

        page.Find("#attached-to").Change(ExitReference.To(alfa, ExitPlace.Left).ToString());

        Assert.IsNotNull(LayoutScene.Of(Current(page)).FindJoint(ExitReference.To(alfa, ExitPlace.Left)));
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta" }, Order(page), "the list stays");
        page.Find("#attached-to").Change(string.Empty);
        Assert.HasCount(2, Current(page).Anchors);
        Assert.AreEqual(beta, page.FindComponent<LayoutPlanView>().Instance.Pointer.ModuleId);
        page.Find("#attached-to").Change(ExitReference.To(alfa, ExitPlace.Right).ToString());
        Assert.HasCount(1, Current(page).Anchors);
    }

    [TestMethod]
    public void AModuleIsMovedTurnedAndTakenOutByTheButtonsInItsLine()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        foreach (var name in new[] { "Alfa", "Curve", "Beta" }) Place(page, name);

        page.FindAll(".row-later")[0].Click();
        CollectionAssert.AreEqual(new[] { "Curve", "Alfa", "Beta" }, Order(page));
        page.FindAll(".row-earlier")[2].Click();
        CollectionAssert.AreEqual(new[] { "Curve", "Beta", "Alfa" }, Order(page));
        var wasTurned = Current(page).Layout.FindEntry(IdOf(page, "Curve"))!.IsTurned;
        page.FindAll(".row-flip")[0].Click();
        Assert.AreNotEqual(wasTurned, Current(page).Layout.FindEntry(IdOf(page, "Curve"))!.IsTurned);
        page.FindAll(".row-take-out")[1].Click();
        CollectionAssert.AreEqual(new[] { "Curve", "Alfa" }, Order(page));
    }

    [TestMethod]
    public void TheNextModuleIsInsertedAfterTheOneChosenInALine()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");
        Place(page, "Beta");

        page.FindAll("#layout-order .link")[0].Click();
        Assert.AreEqual("Insert", page.FindAll(".place-module")[0].TextContent);
        Place(page, "Curve");

        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Order(page));
    }

    [TestMethod]
    public void AModuleIsInsertedInAChosenJointAndTakenOutAgain()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");
        Place(page, "Beta");

        page.Find(".joint-button").Click();
        Assert.Contains("Alfa", page.Find("#chosen-joint").TextContent);
        Assert.AreEqual("Fits", page.Find("#joint-fit").TextContent);
        Assert.AreEqual("Insert", page.FindAll(".place-module")[0].TextContent);
        Place(page, "Curve");
        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Order(page));

        page.Find("#take-out").Click();
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta" }, Order(page));
        page.Find("#undo").Click();
        CollectionAssert.AreEqual(new[] { "Alfa", "Curve", "Beta" }, Order(page));
    }

    [TestMethod]
    public void TheGroupIsPlacedByTypedMeasures()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");

        page.Find("#placement-x").Change("2");
        page.Find("#placement-y").Change("1.5");
        var alfa = Current(page).Layout.Modules.Single(m => m.Module.Name == "Alfa").Id;
        Assert.IsTrue(Current(page).Placement().Find(alfa)!.Pose.Position.IsCloseTo(new(2000, 1500)));

        page.Find("#add-measures").Click();
        page.Find("#setup-first-distance").Change("1");
        Assert.AreEqual(1000, AnchorMeasures.Of(Current(page), Current(page).Anchors.Single())!.First.Distance, 1e-3);
        Assert.HasCount(2, page.FindAll(".print-sheet .setup-measure"));
    }

    [TestMethod]
    public void TheReportListsThePlacedModulesByTheResponsiblePerson()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Assert.IsTrue(page.Find("#report-modules-by-person").HasAttribute("disabled"), "nothing is placed");
        Place(page, "Alfa");

        page.Find("#report-modules-by-person").Click();

        Assert.HasCount(1, page.FindAll(".report-page"));
        Assert.AreEqual("Responsible person not given (1)", page.Find(".report-person").TextContent);
        CollectionAssert.AreEqual(new[] { "Alfa", "", Standard.ShortName, "1,000" }, page.FindAll(".report-page td").Select(c => c.TextContent).ToArray());

        page.Find("#report-close").Click();
        Assert.IsEmpty(page.FindAll(".report-view"));

        page.Find("#responsible-person input").Change("Anna");
        page.Find("#report-modules-by-person").Click();
        Assert.AreEqual("Anna (1)", page.Find(".report-person").TextContent);
    }

    [TestMethod]
    public void TheCollectionIsNarrowedByWhatIsTyped()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        string[] Shown() => [.. page.FindAll(".layout-modules .link").Select(b => b.TextContent)];
        Assert.HasCount(4, Shown());

        page.Find("#module-search").Input("bet");
        CollectionAssert.AreEqual(new[] { "Beta" }, Shown());
        page.Find("#module-search").Input("Rotebro");
        Assert.IsEmpty(Shown());
        Assert.HasCount(1, page.FindAll("#no-modules-found"));
        page.Find("#module-search").Input("");
        Assert.HasCount(4, Shown());
    }

    [TestMethod]
    public async Task AGroupIsDraggedToAnotherAndJoinedToIt()
    {
        await using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");
        page.Find("#only-unplaced").Change(false);
        Drag(page, "Beta", ".drop-line");
        Assert.HasCount(2, Current(page).Anchors);
        page.Find("#placement-y").Change("1");
        var canvas = page.FindComponent<DrawingCanvas>().Instance;
        var scene = LayoutScene.Of(Current(page));
        var (alfa, beta) = (scene.Modules[0], scene.Modules[1]);
        var from = beta.Outline!.Bounds.Center;
        var to = alfa.Outline!.Bounds.Center + new Vector(1010, 5);

        await page.InvokeAsync(() => canvas.PointerDown(from.X, from.Y, 0, 0, 0, 1, 0, "mouse"));
        await page.InvokeAsync(() => canvas.PointerMove(to.X, to.Y, 100, 0, -1, 1, 0, "mouse"));
        Assert.HasCount(1, page.FindAll(".snap-mark"));
        await page.InvokeAsync(() => canvas.PointerUp(to.X, to.Y, 100, 0, 0, 0, 0, "mouse"));

        Assert.HasCount(1, Current(page).Anchors);
        CollectionAssert.AreEqual(new[] { "Alfa", "Beta" }, Order(page));
    }

    [TestMethod]
    public async Task AGroupIsTurnedByItsHandle()
    {
        await using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");
        Place(page, "Beta");
        var view = page.FindComponent<LayoutPlanView>().Instance;
        var canvas = page.FindComponent<DrawingCanvas>().Instance;
        var handle = TurnHandle.Of(Current(page), LayoutScene.Of(Current(page)), page.FindComponent<LayoutMarks>().Instance.Tolerance).Single();
        var to = handle.Centre + (handle.Grip - handle.Centre).Rotated(new(30));
        Assert.HasCount(1, page.FindAll(".turn-handle"));

        await page.InvokeAsync(() => canvas.PointerDown(handle.Grip.X, handle.Grip.Y, 0, 0, 0, 1, 0, "mouse"));
        await page.InvokeAsync(() => canvas.PointerMove(to.X, to.Y, 100, 0, -1, 1, 0, "mouse"));
        Assert.AreEqual("30°", page.Find(".turn-angle").TextContent.Trim());
        await page.InvokeAsync(() => canvas.PointerUp(to.X, to.Y, 100, 0, 0, 0, 0, "mouse"));

        Assert.IsNull(view.Pointer.Turning);
        Assert.AreEqual(30, Current(page).Anchors.Single().Pose.Heading.Degrees, 1e-6);
        page.Find("#undo").Click();
        Assert.AreEqual(0, Current(page).Anchors.Single().Pose.Heading.Degrees, 1e-6);
    }

    [TestMethod]
    public void WhatIsWrongIsListedAndPointedOut()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");

        page.Find("#placement-x").Change("9.5");
        context.Time.Advance(TimeSpan.FromSeconds(1));

        page.WaitForAssertion(() => Assert.AreEqual("Alfa goes through a wall or stands outside the locality.", page.Find("#layout-findings li").TextContent.Trim()));
        Assert.HasCount(1, page.FindAll(".editor-canvas .drawing-canvas .lm-module.error"));
        Assert.IsEmpty(page.FindAll(".layout-pointed"));
        page.Find("#layout-findings .link").Click();
        page.WaitForAssertion(() => Assert.HasCount(1, page.FindAll(".layout-pointed")));
    }

    [TestMethod]
    public async Task AWalkingPathIsDrawnChosenAndGivenAWidthOfItsOwn()
    {
        await using var context = new AppTestContext();
        var (_, page) = Open(context);
        page.Find("#least-aisle").Change("100");
        page.Find("#draw-walking-paths").Click();
        page.Find("#paths-free").Change(true);
        var canvas = page.FindComponent<DrawingCanvas>().Instance;

        await page.InvokeAsync(() => canvas.PointerDown(1000, 1000, 0, 0, 0, 1, 0, "mouse"));
        await page.InvokeAsync(() => canvas.PointerMove(4000, 1000, 100, 0, -1, 0, 0, "mouse"));
        Assert.AreEqual("vector-effect: none", page.Find(".walking-path-preview").GetAttribute("style"));
        await page.InvokeAsync(() => canvas.PointerDown(4000, 1000, 100, 0, 0, 1, 0, "mouse"));
        await page.InvokeAsync(() => canvas.PointerDown(4000, 1000, 100, 0, 0, 1, 0, "mouse"));

        var path = Current(page).WalkingPaths.Single();
        Assert.IsNull(path.Width);
        Assert.AreEqual(1000, Current(page).Settings.WalkingPathWidth, 1e-6, "the file tells the width of paths without one");
        Assert.AreEqual("1000", page.Find(".walking-path").GetAttribute("stroke-width"));
        Assert.AreEqual("vector-effect: none", page.Find(".walking-path").GetAttribute("style"), "as wide in the drawing at every zoom, not in pixels");

        page.Find("#stop-walking-paths").Click();
        await page.InvokeAsync(() => canvas.PointerDown(2500, 1300, 0, 0, 0, 1, 0, "mouse"));
        Assert.AreEqual("Walking path 1", page.Find("#selected-walking-path").TextContent.Trim());

        page.Find("#walking-path-width").Change("60");
        Assert.AreEqual(600, Current(page).WalkingPaths.Single().Width!.Value, 1e-6);
        Assert.HasCount(1, page.FindAll("#walking-path-narrow"));

        page.Find("#walking-path-default-width").Change(true);
        Assert.IsNull(Current(page).WalkingPaths.Single().Width);
        page.Find("#least-aisle").Change("120");
        Assert.AreEqual("1200", page.Find(".walking-path").GetAttribute("stroke-width"), "a path without a width of its own follows the clearance");

        page.Find("#delete-walking-path").Click();
        Assert.IsEmpty(Current(page).WalkingPaths);
        page.Find("#undo").Click();
        Assert.HasCount(1, Current(page).WalkingPaths);

        // Last, since the time that runs the checks also saves the draft, whose showing can come between finding a control and using it.
        await page.InvokeAsync(() => canvas.PointerDown(2500, 1300, 0, 0, 0, 1, 0, "mouse"));
        page.Find("#walking-path-width").Change("60");
        context.Time.Advance(TimeSpan.FromSeconds(1));
        page.WaitForAssertion(() => StringAssert.StartsWith(page.Find("#layout-findings li").TextContent.Trim(), "Walking path 1 is only"));
    }

    [TestMethod]
    public async Task AChosenWalkingPathIsDeletedWithTheDeleteKey()
    {
        await using var context = new AppTestContext();
        var (_, page) = Open(context);
        page.Find("#draw-walking-paths").Click();
        page.Find("#paths-free").Change(true);
        var canvas = page.FindComponent<DrawingCanvas>().Instance;
        await page.InvokeAsync(() => canvas.PointerDown(1000, 1000, 0, 0, 0, 1, 0, "mouse"));
        await page.InvokeAsync(() => canvas.PointerDown(4000, 1000, 100, 0, 0, 1, 0, "mouse"));
        await page.InvokeAsync(() => canvas.PointerDown(4000, 1000, 100, 0, 0, 1, 0, "mouse"));
        Assert.HasCount(1, Current(page).WalkingPaths);

        Press(page, "Delete");
        Assert.IsEmpty(Current(page).WalkingPaths, "the path just drawn, also while drawing");
        page.Find("#undo").Click();
        page.Find("#stop-walking-paths").Click();
        await page.InvokeAsync(() => canvas.PointerDown(2500, 1000, 0, 0, 0, 1, 0, "mouse"));
        Press(page, "Delete");

        Assert.IsEmpty(Current(page).WalkingPaths);
    }

    [TestMethod]
    public async Task AWalkingPathIsAddedAlongTheSideOfAModule()
    {
        await using var context = new AppTestContext();
        var (_, page) = Open(context);
        Place(page, "Alfa");
        var plan = Current(page);
        var alfa = LayoutScene.Of(plan).Modules.Single();
        var side = alfa.Placed.Module.Drawing.Sides[0].Path.ToPath().Transformed(alfa.Placement);
        var middle = side.PoseAt(side.Length / 2);
        var outside = middle.Position - middle.Left * 100;

        page.Find("#draw-walking-paths").Click();
        Assert.IsTrue(page.Find("#paths-along-sides").HasAttribute("checked"), "along the sides of the modules, unless chosen otherwise");
        var canvas = page.FindComponent<DrawingCanvas>().Instance;
        await page.InvokeAsync(() => canvas.PointerDown(outside.X, outside.Y, 0, 0, 0, 1, 0, "mouse"));

        Assert.AreEqual(WalkingPathAttachment.AlongSide(alfa.Id, 0), Current(page).WalkingPaths.Single().Attachment);
        Assert.IsEmpty(page.FindAll(".editor-canvas .walking-path-centre"), "a strip along the module, without a centre line");

        page.Find("#stop-walking-paths").Click();
        await page.InvokeAsync(() => canvas.PointerDown(outside.X, outside.Y, 0, 0, 0, 1, 0, "mouse"));
        Assert.AreEqual("Along Alfa", page.Find("#walking-path-module").TextContent.Trim());

        page.Find("#draw-walking-paths").Click();
        await page.InvokeAsync(() => canvas.PointerDown(outside.X, outside.Y, 0, 0, 0, 1, 0, "mouse"));
        Assert.IsEmpty(Current(page).WalkingPaths, "another click on the side takes its path away");
    }

    [TestMethod]
    public void AZoneIsAddedFromTheDrawMenuAndChanged()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);

        page.Find("#draw-zones").Click();
        var side = page.Find(".editor-side").InnerHtml;
        Assert.IsLessThan(side.IndexOf("layout-lists", StringComparison.Ordinal), side.IndexOf("zone-pane", StringComparison.Ordinal), "above the lists, where it is seen");
        page.Find("#add-zone-by-measures").Click();

        var reserved = Current(page).ReservedAreas.Single();
        Assert.AreEqual("Reserved area", page.Find("#selected-zone").TextContent.Trim());
        Assert.HasCount(1, page.FindAll(".lm-zone.reserved.selected"));
        Assert.AreEqual("Reserved area", page.Find(".lm-zone-labels text").TextContent, "a zone without a text is labelled by its kind");
        Assert.AreEqual("6 m²", page.Find(".editor-canvas .drawing-canvas .lm-zone-labels .lm-zone-area").TextContent, "its size under it");
        Assert.AreEqual("Area: 6 m²", page.Find("#zone-area").TextContent.Trim());
        CollectionAssert.AreEquivalent(new[] { "3 m", "2 m" }, page.FindAll(".editor-canvas .drawing-canvas .lm-zone-measure .dimension-text").Select(t => t.TextContent).ToArray(), "its width and depth");

        page.Find(".zone-pane input").Change("N scale layout");
        Assert.AreEqual("N scale layout", Current(page).ReservedAreas.Single().Label);
        Assert.AreEqual("N scale layout", page.Find(".lm-zone-labels text").TextContent);

        page.Find("#zone-kind").Change("Public");
        Assert.IsEmpty(Current(page).ReservedAreas);
        Assert.AreEqual("N scale layout", Current(page).PublicAreas.Single().Label);
        Assert.AreEqual("N scale layout", page.Find("#selected-zone").TextContent.Trim(), "still chosen");
        Assert.AreEqual(reserved.Area, Current(page).PublicAreas.Single().Area);

        page.Find("#delete-zone").Click();
        Assert.IsEmpty(Current(page).PublicAreas);
        Assert.IsEmpty(page.FindAll(".zone-pane"));
    }

    [TestMethod]
    public async Task ADraggedCornerOfAZoneIsChosenInItsListAndShowsItsMeasures()
    {
        using var context = new AppTestContext();
        var (_, page) = Open(context);
        var canvas = page.FindComponent<DrawingCanvas>().Instance;
        page.Find("#draw-zones").Click();
        page.Find("#add-zone-by-measures").Click();
        page.Find("#area-add-corner").Click();
        Assert.HasCount(5, page.FindAll(".zone-corner"));
        Assert.HasCount(5, page.FindAll(".area-corner-number"));
        Assert.HasCount(1, page.FindAll(".zone-corner.selected"));

        var from = PathCorners.From(Current(page).ReservedAreas.Single().Area).Corners[3];
        await page.InvokeAsync(() => canvas.PointerDown(from.X, from.Y, 0, 0, 0, 1, 0, "mouse"));
        Assert.AreEqual("4", page.Find("#area-corners tr.selected button").TextContent.Trim());
        Assert.IsTrue(page.FindAll(".zone-corner")[3].ClassList.Contains("selected"));

        await page.InvokeAsync(() => canvas.PointerMove(from.X + 1000, from.Y + 500, 100, 0, -1, 1, 0, "mouse"));
        string X() => page.FindAll("#area-corners tr.selected input")[0].GetAttribute("value")!;
        var expected = Tellurian.Trains.Models.Drawings.Components.NumberInput.Format((from.X + 1000) / 1000, 3, System.Globalization.CultureInfo.CurrentCulture);
        Assert.AreEqual(expected, X(), "while it is dragged");
        Assert.AreEqual(expected, page.Find("#area-x").GetAttribute("value"));
        Assert.IsTrue(from.IsCloseTo(PathCorners.From(Current(page).ReservedAreas.Single().Area).Corners[3]), "not changed until it is released");

        await page.InvokeAsync(() => canvas.PointerUp(from.X + 1000, from.Y + 500, 100, 0, 0, 0, 0, "mouse"));
        Assert.IsTrue(new Point(from.X + 1000, from.Y + 500).IsCloseTo(PathCorners.From(Current(page).ReservedAreas.Single().Area).Corners[3]));
        Assert.AreEqual(expected, X());

        page.FindAll("#area-corners tbody button")[1].Click();
        Assert.IsTrue(page.FindAll(".zone-corner")[1].ClassList.Contains("selected"), "a corner chosen in the list is chosen in the drawing");
    }

    private static void Press(IRenderedComponent<DrawingPage> page, string key)
    {
        var keyboard = page.FindComponent<Tellurian.Trains.Drawing.Components.Keyboard.EditorKeyboard>().Instance;
        page.InvokeAsync(() => keyboard.KeyDown(key, false, false, alt: false, meta: false)).Wait();
    }

    [TestMethod]
    public void EveryFindingAndFitHasAText()
    {
        using var context = new AppTestContext();
        var texts = context.Services.GetRequiredService<Texts>();

        foreach (var code in Enum.GetValues<LayoutFindingCode>()) Assert.AreNotEqual($"LayoutFinding_{code}", texts[$"LayoutFinding_{code}"]);
        foreach (var obstacle in Enum.GetValues<PlacingObstacle>()) Assert.AreNotEqual($"PlacingObstacle_{obstacle}", texts[$"PlacingObstacle_{obstacle}"]);
        foreach (var marker in Enum.GetValues<JointMarker>()) Assert.AreNotEqual($"Fit_{marker}", texts[$"Fit_{marker}"]);
        foreach (var side in Enum.GetValues<ExitSide>()) Assert.AreNotEqual($"LayoutEnd_{side}", texts[$"LayoutEnd_{side}"]);
    }
    [TestMethod]
    public void AnEndIsCalledByItsLetter()
    {
        using var context = new AppTestContext();
        var texts = context.Services.GetRequiredService<Texts>();
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ImportedModules.layoutdrawing.json")));
        plan.Layout.CompleteEnds();
        var placed = plan.Layout.Modules.First(m => m.Module.Drawing.Exits.Count > 0);
        var exit = placed.Module.Drawing.Exits[0];
        var layoutTexts = new LayoutTexts(texts, plan);

        Assert.AreEqual(exit.Label, layoutTexts.End(ExitReference.To(placed.Id, ExitPlace.Of(placed.Module.Drawing, exit)!)));
        Assert.AreEqual($"{placed.Module.Title}, {exit.Label}", layoutTexts.EndOfModule(ExitReference.To(placed.Id, ExitPlace.Of(placed.Module.Drawing, exit)!)));
        Assert.AreEqual("left end 9", layoutTexts.End(ExitReference.To(placed.Id, new ExitPlace(ExitSide.Left, 9))), "an end that isn't in the drawing any more");
    }
    [TestMethod]
    public void EndsThatDoNotFitAreToldWithTheirEndProfiles()
    {
        using var context = new AppTestContext();
        var layout = new LayoutDrawingContent { PreferredStandard = Standard };
        layout.Include(Standard);
        var (alfa, beta) = (layout.Take(Module("Alfa")).Placed!.Id, layout.Take(Module("Beta")).Placed!.Id);
        var plan = new LayoutDrawing { Id = Guid.NewGuid(), Name = "Autumn", Locality = LocalityDrawing.Rectangle("Club hall", 10000, 6000), Layout = layout };
        var (first, second) = (ExitReference.To(alfa, ExitPlace.Right), ExitReference.To(beta, ExitPlace.Left));
        var texts = new LayoutTexts(context.Services.GetRequiredService<Texts>(), plan);
        var profile = layout.FindEndProfile(layout.FindModule(alfa)!.Module.Drawing.Exits[0].EndProfile!.Id)!.Designation;

        Assert.AreEqual(profile, texts.EndProfile(first));
        Assert.AreEqual($"Alfa, {texts.End(first)} ({profile})", texts.EndOfModuleAndProfile(first));
        Assert.AreEqual($"Alfa, {texts.End(first)} ({profile}) and Beta, {texts.End(second)} ({profile}) don't fit each other.",
            texts.Finding(new(LayoutFindingCode.JointDoesNotFit, alfa, Point.Origin, beta, first, OtherExit: second)));
        Assert.AreEqual("Alfa and Beta have too few legs to stand together.",
            texts.Finding(new(LayoutFindingCode.TooFewLegs, alfa, Point.Origin, beta, first, OtherExit: second)), "not about the end profiles");
    }

    /// <summary>Connected modules are drawn as one element named by their line's id, and a floating label as one named by its module's id.</summary>
    [TestMethod]
    public void AFloatingLabelOfAModuleWithTheSameIdAsALineIsShown()
    {
        using var context = new AppTestContext();
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Grimslöv H0.layoutdrawing.json")));
        plan.Layout.CompleteEnds();
        LayoutPlanCommands.FreeUnplaced(plan);
        // The main line with the id of one of the modules placed.
        var anchor = plan.Anchors[0];
        var id = LayoutScene.Of(plan).Modules.First(m => plan.Layout.Lines.All(l => l.Id != m.Id)).Id;
        plan.Layout.Lines.Single(l => l.Id == anchor.LineId).Id = id;
        anchor.LineId = id;
        var modules = LayoutScene.Of(plan).Modules;
        Assert.IsTrue(modules.Any(m => m.Group == id) && modules.Any(m => m.Id == id));
        LayoutDrawing With(ModuleLabelPlacement placement) => LayoutPlanCommands.SetLabelPlacement(id, placement).Apply(plan);
        var (without, with) = (With(ModuleLabelPlacement.OnModule), With(ModuleLabelPlacement.Floating));

        var shown = context.Render<LayoutPlanContent>(p => p.Add(c => c.Plan, without).Add(c => c.Scene, LayoutScene.Of(without)));
        Assert.IsEmpty(shown.FindAll($"[data-label='{id}']"));
        shown.Render(p => p.Add(c => c.Plan, with).Add(c => c.Scene, LayoutScene.Of(with)));

        Assert.HasCount(1, shown.FindAll($"[data-label='{id}']"));
        Assert.HasCount(modules.Select(m => m.Group).Distinct().Count(), shown.FindAll(".layout-group"));
    }

    [TestMethod]
    public void AnEndOnTheLowerSideIsCalledByItsLetterOnly()
    {
        using var context = new AppTestContext();
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Grimslöv H0.layoutdrawing.json")));
        plan.Layout.CompleteEnds();
        var station = plan.Layout.Modules.Single(m => m.Module.Name == "Charlottendal");
        var lower = station.Module.Drawing.Exit("C")!;
        var texts = new LayoutTexts(context.Services.GetRequiredService<Texts>(), plan);

        Assert.AreEqual(ExitSide.Down, lower.Direction);
        Assert.AreEqual("C", texts.End(ExitReference.To(station.Id, ExitPlace.Of(station.Module.Drawing, lower)!)));
    }
}
