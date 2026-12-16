using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Tests.Fakes;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

[TestClass]
public sealed class HomeTests
{
    [TestMethod]
    public void ShowsAppNameWithoutVersion()
    {
        using var context = new AppTestContext();

        var home = context.Render<Home>();

        Assert.AreEqual("Module Draw", home.Find("h1").TextContent.Trim());
        Assert.IsEmpty(home.FindAll(".version"), "The version is shown in the top bar.");
    }

    [TestMethod]
    public void EmptyWorkbenchSaysSo()
    {
        using var context = new AppTestContext();
        var home = context.Render<Home>();
        Assert.AreEqual("There is no work in progress.", home.Find(".drafts .empty").TextContent);
        Assert.IsEmpty(home.FindAll(".recent"), "The recent files are in the Recent menu.");
        Assert.IsEmpty(home.FindAll(".toolbar a, #open-file"), "Opening and making drawings are in the File menu.");
        Assert.IsEmpty(home.FindAll("#discard-all"), "Nothing to discard.");
    }

    [TestMethod]
    public void ShowsDraftsWithUnsavedChangesAndAReminder()
    {
        using var context = new AppTestContext();
        var id = Guid.NewGuid();
        context.Workbench.Drafts[id] = new() { Id = id, Kind = DrawingFileKind.Module, Name = "Station", Json = "{}", HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };

        var home = context.Render<Home>();

        var item = home.Find(".drafts li");
        Assert.AreEqual("Station", item.QuerySelector("a")!.TextContent);
        Assert.AreEqual($"drawing/{id}", item.QuerySelector("a")!.GetAttribute("href"));
        Assert.AreEqual("Module", item.QuerySelector(".kind")!.TextContent);
        Assert.AreEqual("Unsaved changes", item.QuerySelector(".unsaved")!.TextContent);
        Assert.IsNotNull(home.Find(".reminder"));
    }

    [TestMethod]
    public void DraftRowsHaveSaveOnlyWithUnsavedChangesEditAndDiscard()
    {
        using var context = new AppTestContext();
        Guid unsaved = Guid.NewGuid(), saved = Guid.NewGuid();
        context.Workbench.Drafts[unsaved] = new() { Id = unsaved, Kind = DrawingFileKind.Module, Name = "A", Json = "{}", HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };
        context.Workbench.Drafts[saved] = new() { Id = saved, Kind = DrawingFileKind.Module, Name = "B", Json = "{}", HasUnsavedChanges = false, Modified = context.Time.GetUtcNow() };

        var home = context.Render<Home>();

        var rows = home.FindAll(".drafts li").ToDictionary(r => r.QuerySelector("a")!.TextContent);
        Assert.IsNotNull(rows["A"].QuerySelector("button.save.primary"));
        Assert.IsNull(rows["B"].QuerySelector("button.save"), "Nothing to save.");
        foreach (var row in rows.Values)
        {
            Assert.AreEqual("Edit", row.QuerySelector("a.edit.primary")!.TextContent);
            Assert.IsNotNull(row.QuerySelector("button.discard.danger"));
        }
        Assert.AreEqual($"drawing/{saved}", rows["B"].QuerySelector("a.edit")!.GetAttribute("href"));
    }

    [TestMethod]
    public void SaveInTheListSavesTheDraftToAFile()
    {
        using var context = new AppTestContext();
        var (id, json) = TestDrawings.LocalityDrawing();
        context.Workbench.Drafts[id] = new() { Id = id, Kind = DrawingFileKind.Locality, Name = "Club hall", Json = json, HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };

        var home = context.Render<Home>();
        home.Find(".drafts button.save").Click();

        Assert.HasCount(1, context.Files.Saves);
        Assert.IsFalse(context.Workbench.Drafts[id].HasUnsavedChanges);
        Assert.IsEmpty(home.FindAll(".drafts button.save"), "Saved: no Save button any more.");
    }

    [TestMethod]
    public void DiscardAsksFirstWhenThereAreUnsavedChanges()
    {
        using var context = new AppTestContext();
        var id = Guid.NewGuid();
        context.Workbench.Drafts[id] = new() { Id = id, Kind = DrawingFileKind.Module, Name = "Station", Json = "{}", HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };
        var confirm = context.JSInterop.Setup<bool>("confirm", _ => true);
        confirm.SetResult(false);

        var home = context.Render<Home>();
        home.Find(".drafts button.discard").Click();
        Assert.HasCount(1, context.Workbench.Drafts, "Declined: the draft is kept.");

        confirm.SetResult(true);
        home.Find(".drafts button.discard").Click();
        Assert.IsEmpty(context.Workbench.Drafts);
        Assert.IsNotNull(home.Find(".drafts .empty"));
    }

    [TestMethod]
    public void DiscardAllAsksFirstWhenSomeHaveUnsavedChanges()
    {
        using var context = new AppTestContext();
        Guid unsaved = Guid.NewGuid(), saved = Guid.NewGuid();
        context.Workbench.Drafts[unsaved] = new() { Id = unsaved, Kind = DrawingFileKind.Module, Name = "A", Json = "{}", HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };
        context.Workbench.Drafts[saved] = new() { Id = saved, Kind = DrawingFileKind.Layout, Name = "B", Json = "{}", HasUnsavedChanges = false, Modified = context.Time.GetUtcNow() };
        var confirm = context.JSInterop.Setup<bool>("confirm", _ => true);
        confirm.SetResult(false);

        var home = context.Render<Home>();
        home.Find("#discard-all").Click();
        Assert.HasCount(2, context.Workbench.Drafts, "Declined: the drafts are kept.");

        confirm.SetResult(true);
        home.Find("#discard-all").Click();
        Assert.IsEmpty(context.Workbench.Drafts);
        Assert.AreEqual("There is no work in progress.", home.Find(".drafts .empty").TextContent);
    }
}
