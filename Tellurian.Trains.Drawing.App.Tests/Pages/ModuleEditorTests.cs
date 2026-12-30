using System.Globalization;
using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;
using Tellurian.Trains.Drawing.App.Catalogues;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Editors;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

[TestClass]
public sealed class ModuleEditorTests
{
    private const double Length = 2000;

    /// <summary>A straight module that is a station, with the station track of its through track; or plain line.</summary>
    private static IRenderedComponent<DrawingPage> OpenStraightModule(AppTestContext context, bool isStation = true) =>
        OpenModule(context, isStation, straight: Length);

    /// <summary>A curve of 30° with radius 2000 mm, plain line.</summary>
    private static IRenderedComponent<DrawingPage> OpenCurveModule(AppTestContext context) =>
        OpenModule(context, isStation: false, straight: 0, radius: 2000, angle: 30);

    private static IRenderedComponent<DrawingPage> OpenModule(AppTestContext context, bool isStation, double straight, double? radius = null, double? angle = null)
    {
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = straight, Radius = radius, Angle = angle, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        // The editor gives a station without station tracks the list of its generated tracks, measured, when it is opened.
        if (isStation) module = module.With(c => c.OperationLocation = Tellby);
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, catalogue.FindEndProfile));
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(json).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement(".sections-pane");
        return page;
    }

    [TestMethod]
    public void ADraftThatCantBeReadShowsWhyAndKeepsItsFileActions()
    {
        using var context = new AppTestContext();
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = Length, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        var file = System.Text.Json.Nodes.JsonNode.Parse(DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, catalogue.FindEndProfile)))!;
        // As a development build wrote it: the drawing's exits in another shape.
        file["content"]!["module"]!["drawing"]!["exits"] = "W, E";
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(file.ToJsonString()).Result;

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#draft-unreadable");
        Assert.IsEmpty(page.FindAll(".sections-pane"), "No editor for a drawing that can't be read.");
        Assert.IsNotNull(page.Find("#save"));
        Assert.IsNotNull(page.Find("#discard"));
    }

    private static Tellurian.Trains.Models.Layouts.Station Tellby => new() { Name = "Tellby", Signature = "Tby" };

    [TestMethod]
    public void APlainLineModuleHasNoStationTracksAndNeedsNone()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context, isStation: false);

        Assert.IsEmpty(page.FindComponent<ModuleEditor>().Instance.Current!.Module.Tracks);
        Assert.IsEmpty(Warnings(context));
    }

    private static Point OnTrack(IRenderedComponent<DrawingPage> page, double distance) =>
        page.FindComponent<ModuleEditor>().Instance.Current!.Module.Drawing.MainPath!.ToPath().PoseAt(distance).Position;

    /// <summary>A click in the drawing, as the canvas script reports it: in module millimetres.</summary>
    /// <summary>The validation warnings of the open module, shown by the problems indicator.</summary>
    private static IReadOnlyList<string> Warnings(AppTestContext context) => context.Services.GetRequiredService<DrawingProblems>().Warnings;

    private static void Click(IRenderedComponent<DrawingPage> page, Point at)
    {
        var canvas = page.FindComponent<DrawingCanvas>();
        canvas.InvokeAsync(() => canvas.Instance.PointerDown(at.X, at.Y, 0, 0, 0, 1, 0, "mouse")).Wait();
        canvas.InvokeAsync(() => canvas.Instance.PointerUp(at.X, at.Y, 0, 0, 0, 0, 0, "mouse")).Wait();
    }

    /// <summary>A right-click in the drawing at <paramref name="at"/>, module millimetres, and <paramref name="screen"/>, canvas pixels.</summary>
    private static void RightClick(IRenderedComponent<DrawingPage> page, Point at, Point screen)
    {
        var canvas = page.FindComponent<DrawingCanvas>();
        canvas.InvokeAsync(() => canvas.Instance.PointerDown(at.X, at.Y, screen.X, screen.Y, 2, 2, 0, "mouse")).Wait();
        canvas.InvokeAsync(() => canvas.Instance.PointerUp(at.X, at.Y, screen.X, screen.Y, 2, 0, 0, "mouse")).Wait();
    }

    [TestMethod]
    public void ATrackIsSplitFromItsMenuAtItsPoints()
    {
        using var context = new AppTestContext();
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = Length, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        module = module.With(m => m.Drawing = m.Drawing.With(d =>
            d.TrackElements = [new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new Point(100, 0), new Point(1000, 0), new Point(1900, 0)]) }]));
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, catalogue.FindEndProfile))).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement(".sections-pane");
        IReadOnlyList<TrackElement> Tracks() => page.FindComponent<ModuleEditor>().Instance.Current!.Module.Drawing.TrackElements;

        RightClick(page, new(500, 0), new(120, 80));
        var menu = page.WaitForElement("#track-menu");
        StringAssert.Contains(menu.GetAttribute("style"), "left: 120px; top: 80px", StringComparison.Ordinal);
        Assert.IsNotNull(page.Find(".track-pane"), "The track is selected.");
        Press(page, "Escape");
        Assert.IsEmpty(page.FindAll("#track-menu"));

        RightClick(page, new(500, 0), new(120, 80));
        page.Find("#track-menu-split").Click();
        Assert.HasCount(2, Tracks());
        Assert.AreSequenceEqual(new Point[] { new(100, 0), new(1000, 0) }, Tellurian.Trains.Drawing.Editing.Modules.ModuleTrackPlan.Points(Tracks()[0]), "Split at its point, not where it was clicked.");
        Assert.IsEmpty(page.FindAll("#track-menu"));

        RightClick(page, new(1500, 0), new(300, 80));
        Assert.IsTrue(page.Find("#track-menu-split").HasAttribute("disabled"), "Nothing meets the line between its ends.");
        page.Find("#track-menu-track").Click();
        Assert.IsEmpty(page.FindAll("#track-menu"));
        Assert.IsNotNull(page.Find(".track-pane #track-length"));
    }

    [TestMethod]
    public void APartOfATrackIsMarkedFromItsMenuMadeAStationTrackAndHighlightedInTheTracksPane()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context, isStation: false);
        Module Current() => page.FindComponent<ModuleEditor>().Instance.Current!.Module;

        RightClick(page, OnTrack(page, 1000), new(120, 80));
        Assert.IsTrue(page.Find("#track-menu-split").HasAttribute("disabled"), "Nothing meets the track.");
        page.Find("#track-menu-part").Click();
        Assert.IsEmpty(page.FindAll("#track-menu"));
        Click(page, OnTrack(page, 400));
        Assert.IsEmpty(page.FindAll("#make-track-part"), "Only its start is chosen.");
        Click(page, OnTrack(page, 1500));
        Assert.HasCount(2, page.FindAll(".editor-track-part-end"));
        page.Find("#track-part-after").Change("600");
        page.Find("#make-track-part").Click();

        Assert.HasCount(3, Current().Drawing.TrackElements);
        Assert.AreEqual(1.0, Current().Tracks.Single().Length, 1e-9);
        Assert.IsEmpty(page.FindAll(".track-part-pane"), "Back to selecting, with the part selected.");
        Assert.HasCount(1, page.FindAll(".module-tracks tr.selected"));
        Assert.AreEqual("1", page.Find(".track-elements tr.selected select").GetAttribute("value"));

        int Scrolls() => context.JSInterop.Invocations.Count(i => i.Identifier == "showSelectedRow");
        var before = Scrolls();
        Click(page, OnTrack(page, 200));
        Assert.AreEqual(before + 1, Scrolls(), "Scrolled to once for the newly selected track.");
        page.Find("#show-end-profiles").Change(true);
        Assert.AreEqual(before + 1, Scrolls(), "Not again while the same track is selected.");
        Assert.AreEqual(string.Empty, page.Find(".track-elements tr.selected select").GetAttribute("value"), "The piece before it is on no track.");
        Assert.IsEmpty(page.FindAll(".module-tracks tr.selected"));

        page.Find("#undo").Click();
        Assert.HasCount(1, Current().Drawing.TrackElements, "One step back undoes it all.");
        Assert.IsEmpty(Current().Tracks);
    }

    [TestMethod]
    public void ASlipFollowsItsCrossingWhileATrackIsDragged()
    {
        using var context = new AppTestContext();
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = Length, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        // A track along the module and a diagonal crossing it at (1000, 0), marked as a single slip.
        var (from, to) = (new Point(800, -100), new Point(1200, 100));
        module = module.With(m => m.Drawing = m.Drawing.With(d =>
        {
            d.TrackElements = [new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new Point(100, 0), new Point(1900, 0)]) }, new FlexTrack { Id = 2, Path = PathDrawing.Polyline([from, to]) }];
            d.CrossingSlips = [new CrossingSlips { At = new Point(1000, 0), Toward = CrossingSlips.ObtuseAngles(Angle.Zero, (to - from).Direction)[0].Degrees }];
        }));
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, catalogue.FindEndProfile))).Result;
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement(".sections-pane");
        double BarMiddle() => page.FindAll(".md-slip").Select(l => (double.Parse(l.GetAttribute("x1")!, CultureInfo.InvariantCulture) + double.Parse(l.GetAttribute("x2")!, CultureInfo.InvariantCulture)) / 2).First();
        var before = BarMiddle();

        // The diagonal's upper end dragged 60 mm down, not dropped: it now crosses the other track at about 1086 mm.
        var canvas = page.FindComponent<DrawingCanvas>();
        canvas.InvokeAsync(() => canvas.Instance.PointerDown(to.X, to.Y, 0, 0, 0, 1, 0, "mouse")).Wait();
        canvas.InvokeAsync(() => canvas.Instance.PointerMove(to.X, to.Y - 60, 0, 0, 0, 1, 0, "mouse")).Wait();

        var crossingNow = from.X + (to.X - from.X) * (0 - from.Y) / (to.Y - 60 - from.Y);
        page.WaitForAssertion(() => Assert.AreEqual(crossingNow - 1000 + before, BarMiddle(), 2 * TestTolerance.SvgRounding, "the bar keeps its place beside the moving crossing"));
        Assert.AreEqual(1000, page.FindComponent<ModuleEditor>().Instance.Current!.Module.Drawing.CrossingSlips.Single().At.X, TestTolerance.Precision, "nothing is changed until the drop");
    }

    [TestMethod]
    public void EndProfilesChangedInTheCatalogueAreUpdatedWhenTheModuleOpens()
    {
        using var context = new AppTestContext();
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = Length, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, catalogue.FindEndProfile));
        var documents = context.Services.GetRequiredService<DrawingDocuments>();
        var draft = documents.CreateAsync(json).Result;
        var profile = DrawingFileSerializer.DeserializeModule(json).EndProfiles.Single();
        context.Services.GetRequiredService<CatalogueService>().SaveEndProfileAsync(profile.With(edited => { edited.ShortName = "CHANGED"; })).Wait();

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#updated-end-profiles");
        StringAssert.Contains(page.Find("#updated-end-profiles").TextContent, profile.Designation);
        var stored = context.Workbench.Drafts[draft.Id];
        Assert.IsTrue(stored.HasUnsavedChanges, "Saving the module puts the new end profile in its file.");
        Assert.AreEqual("CHANGED", DrawingFileSerializer.DeserializeModule(stored.Json).FindEndProfile(profile.Id)?.ShortName);
    }

    [TestMethod]
    public void AnEndCanBeWiredForBothTwoAndThreeRail()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        Assert.IsTrue(page.Find("#rail-system-W-TwoRail").HasAttribute("checked"));
        Assert.IsTrue(page.Find("#rail-system-W-TwoRail").HasAttribute("disabled"), "The only rail system an end is wired for can't be taken away.");
        Assert.IsFalse(page.Find("#rail-system-W-ThreeRail").HasAttribute("checked"));

        page.Find("#rail-system-W-ThreeRail").Change(true);

        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail, RailSystem.ThreeRail }, editor.Current!.Module.Drawing.Exit("W")!.RailSystems);
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail }, editor.Current!.Module.Drawing.Exit("E")!.RailSystems);
        Assert.IsFalse(page.Find("#rail-system-W-TwoRail").HasAttribute("disabled"));
        page.Find("#undo").Click();
        CollectionAssert.AreEqual(new[] { RailSystem.TwoRail }, editor.Current!.Module.Drawing.Exit("W")!.RailSystems, "Wiring can be undone.");
    }

    [TestMethod]
    public void AnEndCanBeFlippedAndTheEndewenderFollows()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        var before = editor.Current!.Module.IsEndProfileSwitcher;

        page.Find("#flip-end-E").Click();

        Assert.AreNotEqual(before, editor.Current!.Module.IsEndProfileSwitcher);
        Assert.AreEqual(!before, page.Find("#endewender").HasAttribute("checked"));
        page.Find("#undo").Click();
        Assert.AreEqual(before, editor.Current!.Module.IsEndProfileSwitcher, "Flipping can be undone.");
    }

    [TestMethod]
    public void ThroughTracksCanBeTakenAwayForAStationAndBroughtBack()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        Assert.IsNotEmpty(editor.Current!.Module.Drawing.TrackElements);

        page.Find("#draw-through-tracks").Change(false);

        Assert.IsTrue(editor.Current!.Module.Drawing.TrackElements.All(t => Math.Abs(t.TrackLength - ModuleAutoDraw.DefaultEndTrackLength) < TestTolerance.Precision),
            "Only the straight tracks from the ends are left.");
        page.Find("#end-track-length").Change("35");
        Assert.IsTrue(editor.Current!.Module.Drawing.TrackElements.All(t => Math.Abs(t.TrackLength - 35) < TestTolerance.Precision));
        page.Find("#undo").Click();
        Assert.IsFalse(page.Find("#draw-through-tracks").HasAttribute("checked"));
        page.Find("#undo").Click();
        Assert.IsTrue(ModuleRedraw.DrawsThroughTracks(editor.Current!), "Taking them away can be undone.");
        Assert.IsTrue(editor.Current!.Module.Drawing.TrackElements.Any(t => t.TrackLength > ModuleAutoDraw.DefaultEndTrackLength), "The through tracks are back.");
    }

    // A station's track drawn with the track tool between the inner ends of the straight tracks from the end plates, then
    // a point of it typed exactly, in millimetres from the module's lower left corner.
    [TestMethod]
    public void TrackIsDrawnBetweenTheStraightTracksFromTheEndsAndItsPointsTyped()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        page.Find("#draw-through-tracks").Change(false);
        var ends = ModuleGeometry.FreeTrackEnds(editor.Current!.Module.Drawing, TestCatalogue.Instance.FindEndProfile).OrderBy(p => p.X).ToArray();
        Assert.HasCount(2, ends, "The inner ends of the straight tracks from the end plates.");

        page.Find("#tool-track").Click();
        Click(page, ends[0]);
        Click(page, new Point((ends[0].X + ends[1].X) / 2, ends[0].Y + 40));
        Click(page, ends[1]);
        Press(page, "Enter");

        var drawing = editor.Current!.Module.Drawing;
        var track = drawing.TrackElements[^1];
        Assert.HasCount(3, Tellurian.Trains.Drawing.Editing.Modules.ModuleTrackPlan.Points(track));
        Assert.IsEmpty(ModuleGeometry.FreeTrackEnds(drawing, TestCatalogue.Instance.FindEndProfile), "Joined to both straight tracks.");
        Assert.IsTrue(page.Find("#draw-through-tracks").HasAttribute("disabled"), "Drawn by hand, the module isn't redrawn from its template.");

        page.Find("#tool-select").Click();
        Click(page, new Point((ends[0].X * 3 + ends[1].X) / 4, ends[0].Y + 20));
        Assert.IsNotNull(page.Find(".track-pane"));
        var origin = Tellurian.Trains.Drawing.Editing.Modules.ModuleCoordinates.Origin(editor.Current!);
        page.Find("#track-point-1-y").Change("123.4");
        Assert.AreEqual(origin.Y + 123.4, Tellurian.Trains.Drawing.Editing.Modules.ModuleTrackPlan.Points(editor.Current!.Module.Drawing.TrackElements[^1])[1].Y, TestTolerance.Precision);
    }

    // The view panned and zoomed is remembered at once, and the module opens with it again instead of fitted.
    [TestMethod]
    public void TheModuleOpensWithTheViewItHadLast()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var canvas = page.FindComponent<DrawingCanvas>();
        canvas.InvokeAsync(() => canvas.Instance.ViewChanged(321, 54, 1.75, canvas.Instance.Viewport.Width, canvas.Instance.Viewport.Height)).Wait();
        Assert.IsTrue(context.Workbench.Values.ContainsKey(EditorState.StorageKey(page.Instance.Id.ToString())), "Stored at once.");

        var reopened = context.Render<DrawingPage>(p => p.Add(x => x.Id, page.Instance.Id));
        reopened.WaitForElement(".sections-pane");

        var view = reopened.FindComponent<ModuleView>().Instance.View;
        Assert.AreEqual(new Point(321, 54), view.Center);
        Assert.AreEqual(1.75, view.Scale, TestTolerance.Precision);
    }

    // A pane collapses to its heading with the button in its upper right corner, which is remembered, and expands again.
    [TestMethod]
    public void APaneCollapsesToItsHeadingAndExpandsAgain()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        Assert.IsNotNull(page.Find(".ends-pane #draw-through-tracks"));

        page.Find("#pane-toggle-moduleends").Click();
        Assert.IsEmpty(page.FindAll(".ends-pane #draw-through-tracks"), "Only the heading is shown.");
        Assert.AreEqual("false", page.Find("#pane-toggle-moduleends").GetAttribute("aria-expanded"));
        Assert.AreEqual("ModuleEnds", context.Workbench.Values[Tellurian.Trains.Drawing.App.Editors.PaneStates.Key], "It is remembered.");
        Assert.IsNotNull(page.Find(".sections-pane h2 + *"), "The other panes stay as they are.");

        page.Find("#pane-toggle-moduleends").Click();
        Assert.IsNotNull(page.Find(".ends-pane #draw-through-tracks"));
        Assert.AreEqual(string.Empty, context.Workbench.Values[Tellurian.Trains.Drawing.App.Editors.PaneStates.Key]);
    }

    // A track added to the list has no track elements: the Tracks pane gets a warning sign, which stays while it is collapsed.
    [TestMethod]
    public void APaneWithSomethingToFixHasAWarningSignAlsoWhenCollapsed()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        Assert.IsEmpty(page.FindAll("#pane-problems-moduletracks"));

        page.Find("#add-track").Click();
        Assert.IsNotNull(page.Find("#pane-problems-moduletracks"));
        Assert.IsEmpty(page.FindAll("#pane-problems-moduleends"), "Only the pane where it is fixed.");

        page.Find("#pane-toggle-moduletracks").Click();
        Assert.IsNotNull(page.Find("#pane-problems-moduletracks"), "Also while collapsed.");
    }

    // The track plan pane shows the total track length, and no problems are reported; a track drawn at a right angle from
    // the middle of another isn't a turnout: it is reported in the problems indicator, flagged on the pane and marked in the drawing.
    [TestMethod]
    public void TrackPlanPaneShowsTheLengthAndWhereTracksDoNotMeetAsATurnout()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        StringAssert.Contains(page.Find("#total-track-length").TextContent, "2000");
        Assert.IsEmpty(Warnings(context));

        page.Find("#draw-through-tracks").Change(false);
        var ends = ModuleGeometry.FreeTrackEnds(editor.Current!.Module.Drawing, TestCatalogue.Instance.FindEndProfile).OrderBy(p => p.X).ToArray();
        page.Find("#tool-track").Click();
        Click(page, ends[0]);
        Click(page, ends[1]);
        Press(page, "Enter");
        Assert.IsEmpty(page.FindAll("#pane-problems-moduletrackplan"), "Joined end to end.");

        var middle = Point.Lerp(ends[0], ends[1], 0.5);
        Click(page, middle);
        Click(page, new Point(middle.X, middle.Y + 150));
        Press(page, "Enter");
        Assert.HasCount(1, Warnings(context).Where(w => w.StartsWith("Three tracks meet, but not as a turnout", StringComparison.Ordinal)));
        Assert.IsNotNull(page.Find("#pane-problems-moduletrackplan"));
        Assert.HasCount(1, page.FindAll(".editor-problem"));
    }

    // Measured from the upper right corner, a point typed 100 mm in from it lies 100 mm left of and below that corner; a
    // track copied parallel to the left lies the c/c distance from it; and the grid spacing and corner are remembered.
    [TestMethod]
    public void PointsAreTypedFromTheChosenCornerAndTracksCopiedParallel()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        page.Find("#draw-through-tracks").Change(false);
        page.Find("#snap-grid").Change("1");
        page.Find("#measure-corner").Change(nameof(Tellurian.Trains.Drawing.Editing.Modules.ModuleCorner.UpperRight));
        Assert.AreEqual("1", context.Workbench.Values[ModuleEditor.GridSpacingKey]);
        Assert.AreEqual("UpperRight", context.Workbench.Values[ModuleEditor.CornerKey]);

        var ends = ModuleGeometry.FreeTrackEnds(editor.Current!.Module.Drawing, TestCatalogue.Instance.FindEndProfile).OrderBy(p => p.X).ToArray();
        page.Find("#tool-track").Click();
        Click(page, ends[0]);
        Click(page, ends[1]);
        Press(page, "Enter");
        page.Find("#tool-select").Click();
        Click(page, Point.Lerp(ends[0], ends[1], 0.5));

        page.Find("#track-point-0-x").Change("100");
        var corner = Tellurian.Trains.Drawing.Editing.Modules.ModuleCoordinates.Origin(editor.Current!, Tellurian.Trains.Drawing.Editing.Modules.ModuleCorner.UpperRight);
        var points = () => Tellurian.Trains.Drawing.Editing.Modules.ModuleTrackPlan.Points(editor.Current!.Module.Drawing.TrackElements[^1]);
        Assert.AreEqual(corner.X - 100, points()[0].X, TestTolerance.Precision);

        var before = points();
        page.Find("#parallel-distance").Change("50");
        page.Find("#parallel-left").Click();
        var copy = points();
        Assert.AreEqual(50, Measure.PointToSegment(copy[0], before[0], before[1]), 1e-6, "A new track 50 mm from it.");
    }

    // The work order for a new end: a line of the outline is selected, made an end plate, given an end profile in the Ends
    // pane, though the module, drawn by hand now, isn't redrawn, and a track is drawn from it. Then a corner is put on the
    // lower side and typed 50 mm higher.
    [TestMethod]
    public void OutlineGetsACornerAndAnEndPlateOnASide()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        var drawing = editor.Current!.Module.Drawing;
        var side = Enumerable.Range(0, drawing.Sides.Count).MaxBy(i => Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(drawing, i).Average(p => p.Y));
        var corners = Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(drawing, side);

        page.Find("#tool-outline").Click();
        Click(page, Point.Lerp(corners[0], corners[1], 0.3));
        Assert.IsNotNull(page.Find(".outline-pane #add-outline-corner"), "The line is selected.");
        page.Find("#add-end-plate").Click();
        Assert.HasCount(3, editor.Current!.Module.Drawing.EndPlates, "The selected line is an end plate.");
        Assert.AreEqual(corners[0].DistanceTo(corners[1]), editor.Current!.Module.Drawing.EndPlates[^1].Width, TestTolerance.Precision, "From corner to corner.");

        var plateId = editor.Current!.Module.Drawing.EndPlates[^1].Id;
        page.Find($"#end-profile-plate-{plateId}").Change(B96.Id.ToString());
        Assert.AreEqual(B96.Id, editor.Current!.Module.Drawing.ExitsOn(plateId).Single().EndProfile!.Id, "It gets an end profile without redrawing.");
        Assert.IsTrue(page.Find("#draw-through-tracks").HasAttribute("disabled"), "Drawn by hand, the module isn't redrawn.");
        var label = editor.Current!.Module.Drawing.ExitsOn(plateId).Single().Label;
        Assert.AreEqual("No end profile", page.Find($"#end-profile-{label} option").TextContent, "It is taken away by the first choice.");
        page.Find($"#end-profile-{label}").Change(string.Empty);
        Assert.IsEmpty(editor.Current!.Module.Drawing.ExitsOn(plateId));
        page.Find("#undo").Click();
        Assert.HasCount(1, editor.Current!.Module.Drawing.ExitsOn(plateId));

        page.Find("#tool-track").Click();
        var profileTrack = ModuleGeometry.TrackPositions(editor.Current!.Module.Drawing.ExitsOn(plateId).Single(), B96).Single().Position;
        var plate = editor.Current!.Module.Drawing.EndPlate(plateId)!;
        Click(page, profileTrack);
        Click(page, plate.Pose.Advanced(-100).Position);
        Press(page, "Enter");
        var track = Tellurian.Trains.Drawing.Editing.Modules.ModuleTrackPlan.Points(editor.Current!.Module.Drawing.TrackElements[^1]);
        Assert.AreEqual(0, profileTrack.DistanceTo(track[0]), TestTolerance.Precision, "The track is drawn from the new end's track.");

        // The other long side gets a corner.
        side = Enumerable.Range(0, editor.Current!.Module.Drawing.Sides.Count).MinBy(i => Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(editor.Current!.Module.Drawing, i).Average(p => p.Y));
        corners = Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(editor.Current!.Module.Drawing, side);
        page.Find("#tool-outline").Click();
        Click(page, Point.Lerp(corners[0], corners[1], 0.1));
        page.Find("#add-outline-corner").Click();
        var y = page.Find("#outline-corner-y");
        var shownY = double.Parse(y.GetAttribute("value")!, System.Globalization.CultureInfo.InvariantCulture);
        y.Change((shownY + 50).ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.IsTrue(Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(editor.Current!.Module.Drawing, side).Max(p => p.Y) > corners.Max(p => p.Y) + 49,
            "The corner is 50 mm higher.");
    }

    [TestMethod]
    public void OutlineCornerTypedOntoTheSidesEndIsListedAsAProblem()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var drawing = page.FindComponent<ModuleEditor>().Instance.Current!.Module.Drawing;
        var side = Enumerable.Range(0, drawing.Sides.Count).MaxBy(i => Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(drawing, i).Average(p => p.Y));
        var corners = Tellurian.Trains.Drawing.Editing.Modules.ModuleOutline.Corners(drawing, side);
        var before = Warnings(context).Count;

        page.Find("#tool-outline").Click();
        Click(page, Point.Lerp(corners[0], corners[1], 0.3));
        page.Find("#add-outline-corner").Click();
        page.Find("#outline-corner-x").Change("0");

        Assert.HasCount(before + 1, Warnings(context));
        Assert.HasCount(1, Warnings(context).Where(w => w.StartsWith("A line of the outline has no length (0; ", StringComparison.Ordinal)));
        Assert.IsNotNull(page.Find("#pane-problems-moduleoutline"));
    }

    private static EndProfile B96 => TestCatalogue.H0(TestCatalogue.FremoSingleTrack);

    [TestMethod]
    public void AnotherEndProfileRedrawsTheModule()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        var other = TestCatalogue.H0(TestCatalogue.FremoSingleTrackFlat);
        Assert.AreNotEqual(other.Id, editor.Current!.Module.Drawing.Exit("W")!.EndProfile!.Id);

        page.Find("#end-profile-W").Change(other.Id.ToString());

        Assert.AreEqual(other.Id, editor.Current!.Module.Drawing.Exit("W")!.EndProfile!.Id);
        Assert.AreEqual("Tellby", editor.Current.Module.Name);
        Assert.IsEmpty(page.FindAll("#flip-curve"), "A straight module has no curve to flip.");
    }

    [TestMethod]
    public void AModuleHasItsThroughTrackInTheListAndMoreCanBeAdded()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;

        var through = editor.Current!.Module.Tracks.Single();
        Assert.AreEqual(("1", true, true, Length / 1000, false), (through.Designation, through.IsMain, through.IsScheduled, through.Length, through.IsStub), "The through track runs from end to end.");
        Assert.AreEqual("2 m", page.Find(".track-length").TextContent);
        Assert.IsEmpty(Warnings(context));

        page.Find("#add-track").Click();

        var added = editor.Current!.Module.Tracks[1];
        Assert.AreEqual(("2", true, 0d), (added.Designation, added.IsScheduled, added.Length));
        Assert.AreEqual("Track 2", page.Find("#track-title").TextContent);
        StringAssert.Contains(string.Join(" | ", Warnings(context)), "Track 2 has no track elements");

        Assert.AreEqual(2, added.Id, "A new track gets the lowest id that no track has.");
        page.Find(".element-track").Change(added.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Assert.AreEqual(Length / 1000, editor.Current!.Module.Tracks[1].Length, "The element now gives the added track its length.");
        StringAssert.Contains(string.Join(" | ", Warnings(context)), "Track 1 has no track elements");

        page.Find("#undo").Click();
        Assert.AreEqual(through.Id, editor.Current!.Module.Drawing.TrackElements[0].StationTrackId, "Each change can be undone.");
    }

    [TestMethod]
    public void AStationWithoutStationTracksGetsItsListWhenOpened()
    {
        using var context = new AppTestContext();
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = Length, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        var drawing = module.Drawing.With(edited => edited.TrackElements = [.. module.Drawing.TrackElements.Select(e => e.With(edited => edited.StationTrackId = null))]);
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module.With(c => { c.Tracks = []; c.Drawing = drawing; c.OperationLocation = Tellby; }), catalogue.FindEndProfile));
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(json).Result;

        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement(".sections-pane");

        var track = page.FindComponent<ModuleEditor>().Instance.Current!.Module.Tracks.Single();
        Assert.AreEqual(("1", Length / 1000), (track.Designation, track.Length));
        Assert.IsEmpty(Warnings(context));
    }

    [TestMethod]
    public void TrackPropertiesAreEnteredInThePane()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        page.Find(".track-link").Click();
        Tellurian.Trains.Models.Layouts.StationTrack Track() => editor.Current!.Module.Tracks.Single();

        page.Find("#track-direction").Change(nameof(Tellurian.Trains.Models.Layouts.TrackDirection.RightToLeft));
        page.Find("#track-main").Change(true);
        page.Find("#track-lockable").Change(true);
        page.Find("#track-scheduled").Change(false);

        Assert.AreEqual((Tellurian.Trains.Models.Layouts.TrackDirection.RightToLeft, true, true, false), (Track().Direction, Track().IsMain, Track().IsLockable, Track().IsScheduled));
        CollectionAssert.AreEqual(
            new[] { "Both directions", "From W to E", "From E to W" },
            page.FindAll("#track-direction option").Select(o => o.TextContent).ToArray(),
            "Directions are offered by the names of the module's ends.");
    }

    [TestMethod]
    public void LengthAndStubFollowTheDrawingUntilTheUserEntersThem()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        page.Find(".track-link").Click();
        Tellurian.Trains.Models.Layouts.StationTrack Track() => editor.Current!.Module.Tracks.Single();
        Assert.IsTrue(page.Find("#track-stub").HasAttribute("disabled"));

        page.Find("#track-length-drawn").Change(false);
        page.Find("#track-stub-drawn").Change(false);
        page.Find("#track-stub").Change(true);

        Assert.IsTrue(Track() is { IsLengthEntered: true, IsStubEntered: true });
        Assert.AreEqual((Length / 1000, true), (Track().Length, Track().IsStub));

        page.Find("#track-stub-drawn").Change(true);
        Assert.IsFalse(Track().IsStubEntered);
        Assert.IsFalse(Track().IsStub);
    }

    [TestMethod]
    public void ARemovedTrackLeavesItsElementInTheDrawing()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        page.Find(".track-link").Click();
        var elements = editor.Current!.Module.Drawing.TrackElements.Count;

        page.Find("#remove-track").Click();

        StringAssert.Contains(string.Join(" | ", Warnings(context)), "An operation location has at least one");

        Assert.IsEmpty(editor.Current!.Module.Tracks);
        Assert.HasCount(elements, editor.Current.Module.Drawing.TrackElements);
        Assert.IsNull(editor.Current.Module.Drawing.TrackElements[0].StationTrackId);
        Assert.IsTrue(page.Find("#remove-track").HasAttribute("disabled"));
    }

    [TestMethod]
    public void TracksAreStoredInTheDraftWithTheirLengths()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        var editor = page.FindComponent<ModuleEditor>();
        page.Find(".track-link").Click();
        page.Find("#track-lockable").Change(true);

        Assert.IsTrue(editor.InvokeAsync(editor.Instance.FlushAsync).Result);

        var stored = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts.Values.Single().Json).Module;
        Assert.IsTrue(stored.Tracks.Single().IsLockable);
        Assert.AreEqual(Length / 1000, stored.Tracks.Single().Length);
        Assert.AreEqual(stored.Tracks.Single().Id, stored.Drawing.TrackElements[0].StationTrackId);
    }

    [TestMethod]
    public void AModuleIsMadeAnOperationLocationAndPlainLineAgain()
    {
        using var context = new AppTestContext();
        context.JSInterop.Setup<bool>("confirm", _ => true).SetResult(true);
        var page = OpenStraightModule(context, isStation: false);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        Assert.IsNull(editor.Current!.Module.OperationLocation, "A module is plain line until it is made a location.");
        Assert.IsNotNull(page.Find("#no-location"));

        page.Find("#add-location").Click();

        var location = editor.Current!.Module.OperationLocation!;
        Assert.AreEqual(("Tellby", Tellurian.Trains.Models.Layouts.OperationLocationKind.Station, true, true), (location.Name, location.Kind, location.HasPassengerExchange, location.HasCargoExchange));
        StringAssert.Contains(page.Find(".location-problems").TextContent, "no signature");

        var fields = page.FindAll(".location-pane input.text-field-input");
        fields[1].Change(" Tby ");
        page.FindAll(".location-pane input.text-field-input")[2].Change("se");
        page.Find("#location-centre-middle").Change(false);

        location = editor.Current!.Module.OperationLocation!;
        Assert.AreEqual(("Tby", "SE", Length / 2000), (location.Signature, location.CountryCode, location.Centre));
        Assert.IsEmpty(page.FindAll(".location-problems"));

        page.Find("#undo").Click();
        Assert.IsNull(editor.Current!.Module.OperationLocation!.Centre, "Each change can be undone.");

        page.Find("#remove-location").Click();
        Assert.IsNull(editor.Current!.Module.OperationLocation);
        Assert.HasCount(1, editor.Current.Module.Tracks, "The tracks stay.");
    }

    [TestMethod]
    public void ChangingTheKindOfALocationAsksBeforeItClearsWhatTheKindCannotHave()
    {
        using var context = new AppTestContext();
        var confirm = context.JSInterop.Setup<bool>("confirm", _ => true);
        confirm.SetResult(false);
        var page = OpenStraightModule(context, isStation: false);
        var editor = page.FindComponent<ModuleEditor>().Instance;
        page.Find("#add-location").Click();
        const string Halt = nameof(Tellurian.Trains.Models.Layouts.OperationLocationKind.Other);

        page.Find("#location-kind").Change(Halt);

        Assert.AreEqual(Tellurian.Trains.Models.Layouts.OperationLocationKind.Station, editor.Current!.Module.OperationLocation!.Kind, "Declined: nothing changes.");
        StringAssert.Contains(confirm.Invocations.Single().Arguments[0]!.ToString(), "cargo");

        var accepted = context.JSInterop.Setup<bool>("confirm", _ => true);
        accepted.SetResult(true);
        page.Find("#location-kind").Change(Halt);

        var location = editor.Current!.Module.OperationLocation!;
        Assert.AreEqual((Tellurian.Trains.Models.Layouts.OperationLocationKind.Other, false, true), (location.Kind, location.HasCargoExchange, location.HasPassengerExchange));
        Assert.IsTrue(page.Find("#location-cargo").HasAttribute("disabled"), "A halt can't have cargo.");
        Assert.IsEmpty(page.FindAll(".location-problems").Where(p => !p.TextContent.Contains("signature")));
    }

    [TestMethod]
    public void EveryModuleEditorPaneHasItsOwnHelp()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);

        Layout.HelpTests.AssertPaneHelp(page, ("archive", "File"), ("moduleeditor", "Edit"), ("moduleends", "Ends"), ("modulesections", "Sections"), ("moduletracks", "Tracks"), ("modulelocation", "Operation location"), ("moduleproperties", "Properties"));
    }

    [TestMethod]
    public void ModuleOpensInTheEditorAsOneSection()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);

        Assert.IsNotNull(page.FindComponent<ModuleEditor>());
        Assert.HasCount(1, page.FindAll(".module-sections tbody tr"));
        Assert.AreEqual("2000 mm", page.Find("#section-length-1").TextContent);
        Assert.IsNotNull(page.Find(".module-properties"), "The identification is edited beside the drawing.");
    }

    [TestMethod]
    public void ClickWithTheJointToolDividesTheModule()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);

        page.Find("#tool-joint").Click();
        Click(page, OnTrack(page, 700));

        Assert.HasCount(2, page.FindAll(".module-sections tbody tr"));
        Assert.AreEqual("700 mm", page.Find("#section-length-1").TextContent);
        Assert.AreEqual("1300 mm", page.Find("#section-length-2").TextContent);
    }

    // A joint's points are handles to drag only while working with joints, so they don't clutter the drawing otherwise.
    [TestMethod]
    public void JointHandlesShowOnlyWhileWorkingWithJoints()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        page.Find("#tool-joint").Click();
        Click(page, OnTrack(page, 700));
        Assert.HasCount(2, page.FindAll(".editor-handle"), "With the joint tool, the new joint's two ends.");

        page.Find("#tool-select").Click();
        Press(page, "Escape");
        Assert.IsEmpty(page.FindAll(".editor-handle"), "Nothing selected, no handles.");

        Click(page, OnTrack(page, 700));
        Assert.HasCount(2, page.FindAll(".editor-handle"), "The selected joint's.");
    }

    [TestMethod]
    public void SelectedJointsPositionIsTypedExactly()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        page.Find("#tool-joint").Click();
        Click(page, OnTrack(page, 700));
        page.Find("#tool-select").Click();

        Click(page, OnTrack(page, 700));
        Assert.AreEqual("Divider between sections 1 and 2", page.Find("#joint-title").TextContent);
        var distance = page.Find(".joint-position .number-field-input");
        distance.Input("1234");
        distance.Change("1234");

        Assert.AreEqual("1234 mm", page.Find("#section-length-1").TextContent);
        Assert.HasCount(2, page.FindAll(".joint-points tbody tr"), "A straight joint has its two ends.");
    }

    [TestMethod]
    public async Task SectionsAreSavedToTheDraft()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        page.Find("#tool-joint").Click();
        Click(page, OnTrack(page, 500));

        var editor = page.FindComponent<ModuleEditor>();
        await page.InvokeAsync(() => editor.Instance.FlushAsync());

        var drawing = DrawingFileSerializer.DeserializeModule(context.Workbench.Drafts.Values.Single().Json).Module.Drawing;
        Assert.HasCount(2, drawing.Sections);
        Assert.AreEqual(("1", "2"), (drawing.InternalJoints[0].FirstSection, drawing.InternalJoints[0].SecondSection));
    }

    private static void Type(AngleSharp.Dom.IElement field, string text)
    {
        field.Input(text);
        field.Change(text);
    }

    [TestMethod]
    public void TheModuleIsDividedIntoSectionsOfTheSameLength()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);

        Type(page.Find(".section-count .number-field-input"), "4");

        Assert.HasCount(4, page.FindAll(".module-sections tbody tr"));
        Assert.IsTrue(Enumerable.Range(1, 4).All(i => page.Find($"#section-length-{i}").TextContent == "500 mm"));
    }

    [TestMethod]
    public void SectionsAreMadeEqualAgain()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        page.Find("#tool-joint").Click();
        Click(page, OnTrack(page, 700));

        page.Find("#equal-sections").Click();

        Assert.AreEqual(("1000 mm", "1000 mm"), (page.Find("#section-length-1").TextContent, page.Find("#section-length-2").TextContent));
    }

    [TestMethod]
    public void AJointOnACurveIsTypedAsAnAngle()
    {
        using var context = new AppTestContext();
        var page = OpenCurveModule(context);
        Type(page.Find(".section-count .number-field-input"), "2");
        page.Find("#tool-select").Click();
        Click(page, OnTrack(page, 2000 * Math.PI / 12));
        var fields = page.FindAll(".joint-position .number-field-input");
        Assert.HasCount(2, fields, "Distance and angle.");
        Assert.AreEqual("15", fields[1].GetAttribute("value"));

        Type(fields[1], "10");

        Assert.AreEqual($"{Math.Round(2000 * Math.PI / 18)} mm", page.Find("#section-length-1").TextContent);
    }

    [TestMethod]
    public void AJointOnAStraightModuleHasNoAngle()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);
        Type(page.Find(".section-count .number-field-input"), "2");
        page.Find("#tool-select").Click();

        Click(page, OnTrack(page, 1000));

        Assert.HasCount(1, page.FindAll(".joint-position .number-field-input"));
    }

    private static void Press(IRenderedComponent<DrawingPage> page, string key, bool ctrl = false, bool shift = false)
    {
        var keyboard = page.FindComponent<Tellurian.Trains.Drawing.Components.Keyboard.EditorKeyboard>().Instance;
        page.InvokeAsync(() => keyboard.KeyDown(key, ctrl, shift, alt: false, meta: false)).Wait();
    }

    /// <summary>A straight module with a joint 700 mm from the start, selected.</summary>
    private static IRenderedComponent<DrawingPage> WithSelectedJoint(AppTestContext context)
    {
        var page = OpenStraightModule(context);
        page.Find("#tool-joint").Click();
        Click(page, OnTrack(page, 700));
        page.Find("#tool-select").Click();
        Click(page, OnTrack(page, 700));
        Assert.IsNotNull(page.Find("#joint-title"), "The joint is selected.");
        return page;
    }

    [TestMethod]
    public void ToolsAreChosenByTheirNumber()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);

        Press(page, "2");
        Assert.IsTrue(page.Find("#tool-joint").ClassList.Contains("primary"));
        Assert.AreEqual("Section divider (2)", page.Find("#tool-joint").GetAttribute("title"));

        Press(page, "1");
        Assert.IsTrue(page.Find("#tool-select").ClassList.Contains("primary"));
    }

    [TestMethod]
    public void EscapeLeavesTheToolThenClearsTheSelection()
    {
        using var context = new AppTestContext();
        var page = WithSelectedJoint(context);

        Press(page, "Escape");
        Assert.IsEmpty(page.FindAll("#joint-title"), "Nothing is selected.");

        Press(page, "2");
        Press(page, "Escape");
        Assert.IsTrue(page.Find("#tool-select").ClassList.Contains("primary"));
    }

    [TestMethod]
    public void TheDeleteKeyDeletesTheSelectedJointAndCtrlZBringsItBack()
    {
        using var context = new AppTestContext();
        var page = WithSelectedJoint(context);

        Press(page, "Delete");
        Assert.HasCount(1, page.FindAll(".module-sections tbody tr"));

        Press(page, "z", ctrl: true);
        Assert.HasCount(2, page.FindAll(".module-sections tbody tr"));
    }

    [TestMethod]
    public void ArrowKeysMoveTheSelectedJoint()
    {
        using var context = new AppTestContext();
        var page = WithSelectedJoint(context);

        Press(page, "ArrowRight");
        Assert.AreEqual("701 mm", page.Find("#section-length-1").TextContent);

        Press(page, "ArrowLeft", shift: true);
        Assert.AreEqual("691 mm", page.Find("#section-length-1").TextContent);
    }

    [TestMethod]
    public void EndProfilesTheCatalogueLacksCanBeSavedThere()
    {
        using var context = new AppTestContext(withCatalogue: false);
        var page = OpenStraightModule(context);

        StringAssert.Contains(page.Find("#missing-end-profiles").TextContent, TestCatalogue.FremoSingleTrack);
        page.Find("#save-missing-end-profiles").Click();

        Assert.IsEmpty(page.FindAll("#missing-end-profiles"));
        StringAssert.Contains(page.Find(".status").TextContent, TestCatalogue.FremoSingleTrack);
        var user = context.Services.GetRequiredService<global::Tellurian.Trains.Drawing.App.Catalogues.CatalogueService>().GetUserAsync().Result;
        Assert.IsNotNull(user.FindEndProfile(TestCatalogue.FremoSingleTrack, "H0"));
    }

    [TestMethod]
    public void EndProfilesInTheCatalogueAreNotOfferedAgain()
    {
        using var context = new AppTestContext();
        var page = OpenStraightModule(context);

        Assert.IsEmpty(page.FindAll("#missing-end-profiles"));
    }
}
