using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Editors;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

[TestClass]
public sealed class LocalityDrawingEditorTests
{
    [TestMethod]
    public void NewLocalityDrawingOpensInTheEditor()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewLocalityDrawingPage>();

        page.Find("#locality-name").Change("Club hall");
        page.Find("#locality-width").Change("15");
        page.Find("#locality-depth").Change("9");
        page.Find("form").Submit();

        var draft = context.Workbench.Drafts.Values.Single();
        var locality = DrawingFileSerializer.DeserializeLocalityDrawing(draft.Json);
        Assert.AreEqual(DrawingFileKind.Locality, draft.Kind);
        Assert.AreEqual("Club hall", locality.Name);
        Assert.AreEqual(15000.0 * 9000, locality.FloorArea, Tolerance.Length);
        Assert.EndsWith($"drawing/{draft.Id}", context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    [TestMethod]
    public void NewLocalityDrawingNeedsAName()
    {
        using var context = new AppTestContext();
        var page = context.Render<NewLocalityDrawingPage>();

        page.Find("form").Submit();

        Assert.IsEmpty(context.Workbench.Drafts);
        Assert.IsNotNull(page.Find("ul.error"));
    }

    [TestMethod]
    public void DrawingPageShowsTheLocalityDrawingEditorWithDerivedMeasures()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12000, 8000).With(h => h.Add(Obstacle.RoundPillar(new(4000, 4000), 400))));

        Assert.IsNotNull(page.FindComponent<LocalityDrawingEditor>());
        Assert.AreEqual("4", page.Find("#wall-count").TextContent);
        Assert.AreEqual("1", page.Find("#obstacle-count").TextContent);
        Assert.AreEqual("96 m²", page.Find("#floor-area").TextContent);
        Assert.AreEqual("95.9 m²", page.Find("#effective-floor-area").TextContent, "Without the pillar.");
        Assert.IsNotEmpty(page.FindAll("#save-to-catalogue"), "A locality drawing goes in the catalogue too.");
    }

    [TestMethod]
    public void TypedWidthResizesTheLocalityDrawingAndIsUndoable()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12000, 8000));
        var before = page.Find("#floor-area").TextContent;

        var width = page.FindAll(".walls-pane .property-grid input")[0];
        width.Input("20");
        width.Change("20");
        Assert.AreNotEqual(before, page.Find("#floor-area").TextContent);
        Assert.AreEqual(20000.0 * 8000, page.FindComponent<LocalityDrawingEditor>().Instance.Current!.FloorArea, Tolerance.Length);

        page.Find("#undo").Click();
        Assert.AreEqual(before, page.Find("#floor-area").TextContent);
    }

    [TestMethod]
    public void LocalityDrawingLengthsAreShownInMetres()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12500, 8000));

        var width = page.FindAll(".walls-pane .property-grid input")[0];
        Assert.AreEqual("12.5", width.GetAttribute("value"));
        width.Change("450 mm");
        Assert.AreEqual(450, page.FindComponent<LocalityDrawingEditor>().Instance.Current!.Outline.ToPath().Bounds.Width, Tolerance.Length, "A unit can still be typed.");
    }

    [TestMethod]
    public void DoorPositionIsShownAndTypedFromTheCorners()
    {
        using var context = new AppTestContext();
        var locality = LocalityDrawing.Rectangle("Hall", 12000, 8000).With(h => h.Add(new Door { Position = new(new(3000, 0), new(90)), Width = 1000 }));
        var page = RenderLocalityDrawing(context, locality, selection: "Door:0");
        Assert.AreEqual(2, page.FindAll(".dimension").Count, "Dimension lines from the corners to the opening.");

        var fields = page.FindAll(".number-field-input");
        var fromCorner = fields.Single(f => f.GetAttribute("value") == "2.5");
        fromCorner.Change("4");

        Assert.AreEqual(4500, page.FindComponent<LocalityDrawingEditor>().Instance.Current!.Doors[0].Position.Position.X, Tolerance.Length);
    }

    [TestMethod]
    public async Task SnapGridIsRememberedAndDefaultsToATenthOfAMetre()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12000, 8000));
        Assert.AreEqual("100", page.Find("#snap-grid").GetAttribute("value"));

        page.Find("#snap-grid").Change("500");

        Assert.AreEqual("500", await context.Workbench.GetValueAsync(LocalityDrawingEditor.GridSpacingKey));
        var reopened = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Other hall", 12000, 8000));
        Assert.AreEqual("500", reopened.Find("#snap-grid").GetAttribute("value"));
    }

    [TestMethod]
    public void LocalityDrawingHasAPrintSheetWithItsName()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Club hall", 12000, 8000).With(h => h.Address = "Station Road 1"));

        var sheet = page.Find(".print-sheet svg.print-drawing");
        StringAssert.Contains(sheet.InnerHtml, ">Club hall</text>");
        StringAssert.Contains(sheet.InnerHtml, ">Station Road 1</text>");
        StringAssert.Contains(sheet.InnerHtml, ">2 m</text>", "The scale bar.");
        StringAssert.Contains(sheet.InnerHtml, ">12 × 8 m</text>", "The size in the middle of the locality.");
        StringAssert.Contains(sheet.InnerHtml, ">Floor area: 96 m²</text>");
        StringAssert.Contains(sheet.InnerHtml, ">Effective floor area: 96 m²</text>");
        page.Find("#print").Click();
        Assert.AreEqual(1, context.JSInterop.Invocations.Count(i => i.Identifier == "print"));
    }

    [TestMethod]
    public void AddCornerAddsAWall()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12000, 8000));

        page.Find("#add-corner").Click();

        Assert.AreEqual("5", page.Find("#wall-count").TextContent);
        Assert.HasCount(5, page.FindAll(".wall-corners tbody tr"));
    }

    [TestMethod]
    public async Task EditsAreSavedToTheDraft()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12000, 8000));
        var editor = page.FindComponent<LocalityDrawingEditor>();

        page.Find("#add-corner").Click();
        await page.InvokeAsync(() => editor.Instance.FlushAsync());

        var draft = context.Workbench.Drafts.Values.Single();
        Assert.IsTrue(draft.HasUnsavedChanges);
        Assert.AreEqual(5, DrawingFileSerializer.DeserializeLocalityDrawing(draft.Json).WallCount);
    }

    [TestMethod]
    public void DoorCanBeMarkedAsModuleEntrance()
    {
        using var context = new AppTestContext();
        var locality = LocalityDrawing.Rectangle("Hall", 12000, 8000).With(h => h.Add(new Door { Position = new(new(3000, 0), new(90)), Width = 1000, Label = "Gate" }));
        // The editor reopens with its stored selection (AP-7); a click on the canvas would need JS.
        var page = RenderLocalityDrawing(context, locality, selection: "Door:0");
        Assert.AreEqual("None marked", page.Find("#module-entrances").TextContent);

        page.Find("#module-entrance").Change(true);

        Assert.AreEqual("Gate", page.Find("#module-entrances").TextContent);
        Assert.IsTrue(page.FindComponent<LocalityDrawingEditor>().Instance.Current!.Doors[0].IsModuleEntrance);
    }

    [TestMethod]
    public void EveryLocalityDrawingEditorPaneHasItsOwnHelp()
    {
        using var context = new AppTestContext();
        var page = RenderLocalityDrawing(context, LocalityDrawing.Rectangle("Hall", 12000, 8000));
        page.WaitForElement("#floor-area");

        Layout.HelpTests.AssertPaneHelp(page, ("archive", "Archive"), ("localitydrawingeditor", "Edit"), ("localitydrawingwalls", "Walls"), ("localitydrawingproperties", "Locality"), ("localitydrawingderived", "Derived properties"));
    }

    /// <summary>
    /// The corners of a locality reported in an error report of 0.17.1: a corner was added in the wall x = 42.5 m and typed
    /// onto the next one, so the wall between them has no length.
    /// </summary>
    [TestMethod]
    public void CornerTypedOntoTheNextOneIsAcceptedAndListedAsAProblem()
    {
        using var context = new AppTestContext();
        var locality = LocalityDrawing.Rectangle("Hall", 42500, 21900);
        locality.Outline = PathDrawing.Polyline([new(0, 0), new(10500, 0), new(42500, 0), new(42500, 10000), new(42500, 21900), new(0, 21900)], isClosed: true);
        locality.Add(new Door { Position = new(new(0, 7100), Angle.Zero), Width = 1000 });
        var page = RenderLocalityDrawing(context, locality);
        var problems = context.Services.GetRequiredService<DrawingProblems>();
        Assert.IsEmpty(problems.Warnings);

        page.FindAll(".wall-corners tbody tr")[3].QuerySelectorAll("input")[1].Change("21.9");

        var current = page.FindComponent<LocalityDrawingEditor>().Instance.Current!;
        Assert.AreEqual(42500.0 * 21900, current.FloorArea, Tolerance.Length);
        Assert.AreEqual("Wall 4 (corners 4–5) has no length: its corners are in the same place.", problems.Warnings.Single());
        Assert.HasCount(1, page.FindAll("circle.editor-problem"));
        Assert.IsNotNull(page.Find("#pane-problems-localitydrawingwalls"));
        Assert.AreEqual(3, DrawingFileSerializer.DeserializeLocalityDrawing(DrawingFileSerializer.Serialize(current)).Outline.StepsWithoutLength().Single(), "It is saved and opened again.");

        page.FindAll(".wall-corners tbody tr")[3].QuerySelectorAll("input")[0].Change("40");

        Assert.IsEmpty(problems.Warnings);
    }

    private static IRenderedComponent<DrawingPage> RenderLocalityDrawing(AppTestContext context, LocalityDrawing locality, string? selection = null)
    {
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(locality)).Result;
        if (selection is not null)
        {
            var state = new EditorState(locality.Outline.ToPath().Bounds.Center.X, locality.Outline.ToPath().Bounds.Center.Y, 0.05, [selection]);
            // Stored the way the workbench stores editor states: camel-case JSON.
            context.Workbench.SetValueAsync(EditorState.StorageKey(draft.Id.ToString()), System.Text.Json.JsonSerializer.Serialize(state, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))).Wait();
        }
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));
        page.WaitForElement("#wall-count");
        return page;
    }
}
