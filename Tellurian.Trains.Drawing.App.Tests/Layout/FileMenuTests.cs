using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Layout;
using Tellurian.Trains.Drawing.App.Tests.Fakes;

namespace Tellurian.Trains.Drawing.App.Tests.Layout;

/// <summary>The File menu of the top bar: opening files, and the submenus New and Import, on every page.</summary>
[TestClass]
public sealed class FileMenuTests
{
    private static IRenderedComponent<FileMenu> Open(AppTestContext context)
    {
        var menu = context.Render<FileMenu>();
        menu.Find("#file-menu").Click();
        return menu;
    }

    [TestMethod]
    public void NewAndImportAreSubmenus()
    {
        using var context = new AppTestContext();
        var menu = Open(context);

        CollectionAssert.AreEqual(new[] { "new/module", "new/endprofile", "new/locality", "new/layout" },
            menu.FindAll("#new-menu .submenu-panel a").Select(a => a.GetAttribute("href")).ToArray());
        CollectionAssert.AreEqual(new[] { "new/module/import", "new/endprofile/import" },
            menu.FindAll("#import-menu .submenu-panel a").Select(a => a.GetAttribute("href")).ToArray());
        Assert.Contains("DXF", menu.Find("#import-module").TextContent);
    }

    [TestMethod]
    public void ASubmenuOpensWhenChosenWithoutClosingTheMenu()
    {
        using var context = new AppTestContext();
        var menu = Open(context);

        menu.Find("#import-menu .submenu-label").Click();

        Assert.Contains("open", menu.Find("#import-menu").ClassList);
        Assert.IsFalse(menu.Find("#file-menu-panel").HasAttribute("hidden"));
        Assert.DoesNotContain("open", menu.Find("#new-menu").ClassList);
    }

    [TestMethod]
    public void TheModuleRegistryIsShownButCantBeChosenWithoutAKey()
    {
        using var context = new AppTestContext();
        var menu = Open(context);

        var item = menu.Find("#registry-modules-link");
        Assert.IsTrue(item.HasAttribute("disabled"));
        Assert.Contains("API key", item.GetAttribute("title"));
    }

    [TestMethod]
    public void OpeningOneFileGoesToIt()
    {
        using var context = new AppTestContext();
        var (id, json) = TestDrawings.LocalityDrawing();
        context.Files.FilesToOpen = [new OpenedFile("club.tdhall", json)];

        var menu = Open(context);
        menu.Find("#open-file").Click();

        Assert.EndsWith($"drawing/{id}", context.Services.GetRequiredService<NavigationManager>().Uri);
        Assert.AreEqual("club.tdhall", context.Workbench.Recent.Single().FileName);
        Assert.IsTrue(menu.Find("#file-menu-panel").HasAttribute("hidden"));
    }

    [TestMethod]
    public void FilesThatCantBeOpenedAreListedInTheMenu()
    {
        using var context = new AppTestContext();
        context.Files.FilesToOpen = [new OpenedFile("bad.tdmodule", "{")];

        var menu = Open(context);
        menu.Find("#open-file").Click();

        menu.WaitForAssertion(() => StringAssert.Contains(menu.Find(".error li").TextContent, "bad.tdmodule"));
        Assert.IsFalse(menu.Find("#file-menu-panel").HasAttribute("hidden"));
    }
}
