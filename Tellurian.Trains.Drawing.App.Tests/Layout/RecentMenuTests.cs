using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Layout;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Tests.Fakes;

namespace Tellurian.Trains.Drawing.App.Tests.Layout;

/// <summary>The Recent menu of the top bar: the drafts and recent files one choice away, and all drafts thrown away at once.</summary>
[TestClass]
public sealed class RecentMenuTests
{
    private static IRenderedComponent<RecentMenu> Open(AppTestContext context)
    {
        var menu = context.Render<RecentMenu>();
        menu.Find("#recent-menu").Click();
        return menu;
    }

    [TestMethod]
    public void TheMenuIsPlainTextWithoutAnArrow()
    {
        using var context = new AppTestContext();
        var menu = context.Render<RecentMenu>();

        Assert.AreEqual("Recent", menu.Find("#recent-menu").TextContent.Trim());
        Assert.IsEmpty(menu.FindAll("#recent-menu i"));
        Assert.IsTrue(menu.Find("#recent-menu-panel").HasAttribute("hidden"));
    }

    [TestMethod]
    public void ListsTheDraftsLastChangedFirst()
    {
        using var context = new AppTestContext();
        Guid module = Guid.NewGuid(), layout = Guid.NewGuid();
        context.Workbench.Drafts[module] = new() { Id = module, Kind = DrawingFileKind.Module, Name = "Station", Json = "{}", Modified = context.Time.GetUtcNow().AddMinutes(-5) };
        context.Workbench.Drafts[layout] = new() { Id = layout, Kind = DrawingFileKind.Layout, Name = "Meeting", Json = "{}", HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };

        var menu = Open(context);

        var items = menu.FindAll("#recent-drafts a.menu-item");
        CollectionAssert.AreEqual(new[] { $"drawing/{layout}", $"drawing/{module}" }, items.Select(i => i.GetAttribute("href")).ToArray());
        Assert.Contains("Meeting", items[0].TextContent);
        Assert.IsNotNull(items[0].QuerySelector(".unsaved"));
        Assert.IsNull(items[1].QuerySelector(".unsaved"));
        Assert.IsFalse(menu.Find("#remove-drafts").HasAttribute("disabled"));
    }

    [TestMethod]
    public void AnEmptyWorkbenchSaysSo()
    {
        using var context = new AppTestContext();

        var menu = Open(context);

        Assert.AreEqual("There is no work in progress.", menu.Find("#recent-drafts .menu-empty").TextContent);
        Assert.AreEqual("No files opened yet.", menu.Find("#recent-files .menu-empty").TextContent);
        Assert.IsTrue(menu.Find("#remove-drafts").HasAttribute("disabled"));
    }

    [TestMethod]
    public void ARecentFileIsOpenedAgain()
    {
        using var context = new AppTestContext();
        var (id, json) = TestDrawings.LocalityDrawing();
        context.Files.Reopenable["h1"] = new("club.tdhall", json, "h1");
        context.Workbench.Recent.Add(new RecentFile { Id = id, Kind = DrawingFileKind.Locality, Name = "Club hall", FileName = "club.tdhall", HandleId = "h1", Used = context.Time.GetUtcNow() });

        var menu = Open(context);
        Assert.Contains("club.tdhall", menu.Find("#recent-files button.menu-item").TextContent);
        menu.Find("#recent-files button.menu-item").Click();

        menu.WaitForAssertion(() => Assert.EndsWith($"drawing/{id}", context.Services.GetRequiredService<NavigationManager>().Uri));
        Assert.IsTrue(menu.Find("#recent-menu-panel").HasAttribute("hidden"), "The menu closes.");
        Assert.IsTrue(context.Workbench.Drafts.ContainsKey(id));
    }

    [TestMethod]
    public void ARecentFileWithoutReopenAsksToPickItAgain()
    {
        using var context = new AppTestContext(canSaveInPlace: false);
        context.Workbench.Recent.Add(new RecentFile { Id = Guid.NewGuid(), Kind = DrawingFileKind.Locality, Name = "Club hall", FileName = "club.tdhall", Used = context.Time.GetUtcNow() });

        var menu = Open(context);
        menu.Find("#recent-files button.menu-item").Click();

        StringAssert.Contains(menu.Find(".error").TextContent, "club.tdhall");
        Assert.IsFalse(menu.Find("#recent-menu-panel").HasAttribute("hidden"), "The menu stays open to tell.");
    }

    [TestMethod]
    public void ClearingAndRemovingComeFirst()
    {
        using var context = new AppTestContext();

        var items = Open(context).FindAll("#recent-menu-panel button.menu-item, #recent-menu-panel a.menu-item");

        Assert.AreEqual(("clear-recent-files", "remove-drafts"), (items[0].Id, items[1].Id));
        Assert.AreEqual(("Clear recent…", "Remove drafts…"), (items[0].TextContent, items[1].TextContent));
    }

    [TestMethod]
    public void RemoveDraftsKeepsThoseWithUnsavedChangesUnlessAskedTo()
    {
        using var context = new AppTestContext();
        Guid unsaved = Guid.NewGuid(), saved = Guid.NewGuid();
        context.Workbench.Drafts[unsaved] = new() { Id = unsaved, Kind = DrawingFileKind.Module, Name = "A", Json = "{}", HasUnsavedChanges = true, Modified = context.Time.GetUtcNow() };
        context.Workbench.Drafts[saved] = new() { Id = saved, Kind = DrawingFileKind.Layout, Name = "B", Json = "{}", Modified = context.Time.GetUtcNow() };
        var home = context.Render<Home>();
        var menu = Open(context);

        menu.Find("#remove-drafts").Click();
        Assert.IsFalse(menu.Find("#remove-unsaved").HasAttribute("checked"), "unchecked at first");
        menu.Find("#confirm-remove-drafts").Click();

        menu.WaitForAssertion(() => CollectionAssert.AreEqual(new[] { unsaved }, context.Workbench.Drafts.Keys.ToArray()));
        Assert.IsEmpty(menu.FindAll("#remove-drafts-form"));
        menu.Find("#remove-drafts").Click();
        menu.Find("#remove-unsaved").Change(true);
        menu.Find("#confirm-remove-drafts").Click();

        menu.WaitForAssertion(() => Assert.IsEmpty(context.Workbench.Drafts));
        Assert.IsEmpty(context.JSInterop.Invocations.Where(i => i.Identifier == "confirm"), "the check box is the question");
        home.WaitForAssertion(() => Assert.IsNotNull(home.Find(".drafts .empty")));
    }

    [TestMethod]
    public void ClearRecentKeepsTheChosenNumberOfLatestFilesAndTheDrafts()
    {
        using var context = new AppTestContext();
        var id = Guid.NewGuid();
        context.Workbench.Drafts[id] = new() { Id = id, Kind = DrawingFileKind.Module, Name = "A", Json = "{}", Modified = context.Time.GetUtcNow() };
        for (var n = 1; n <= 12; n++)
            context.Workbench.Recent.Add(new RecentFile { Id = Guid.NewGuid(), Kind = DrawingFileKind.Locality, Name = $"Hall {n}", FileName = $"hall{n}.locality.json", Used = context.Time.GetUtcNow().AddMinutes(-n) });
        var latest = context.Workbench.Recent.Take(DraftCleanup.DefaultRecentFilesKept).Select(f => f.Id).ToArray();

        var menu = Open(context);
        menu.Find("#clear-recent-files").Click();
        Assert.AreEqual("10", menu.Find("#keep-recent").GetAttribute("value"));
        menu.Find("#confirm-clear-recent").Click();

        menu.WaitForAssertion(() => CollectionAssert.AreEqual(latest, context.Workbench.Recent.Select(f => f.Id).ToArray()));
        Assert.HasCount(1, context.Workbench.Drafts);

        menu.Find("#clear-recent-files").Click();
        menu.Find("#keep-recent").Change(0);
        menu.Find("#confirm-clear-recent").Click();

        menu.WaitForAssertion(() => Assert.IsEmpty(context.Workbench.Recent));
        Assert.AreEqual("No files opened yet.", menu.Find("#recent-files .menu-empty").TextContent);
        Assert.IsTrue(menu.Find("#clear-recent-files").HasAttribute("disabled"));
    }
}
