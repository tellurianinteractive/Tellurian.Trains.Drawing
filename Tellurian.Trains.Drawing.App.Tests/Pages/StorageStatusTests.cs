using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>
/// <em>Storage in this browser</em> on the welcome page: whether the browser keeps the app's data, which is not only the
/// settings but also the drafts, recent files and the catalogue (AP-8).
/// </summary>
[TestClass]
public sealed class StorageStatusTests
{
    [TestMethod]
    public void StorageKeptByTheBrowserIsShown()
    {
        using var context = new AppTestContext();
        context.Workbench.IsPersisted = true;
        var page = context.Render<InformationPage>();

        Assert.IsNotNull(page.Find("#storage-persisted"));
        Assert.IsEmpty(page.FindAll("#request-persistence"));
    }

    [TestMethod]
    public void StorageThatMayBeClearedCanBeKept()
    {
        using var context = new AppTestContext();
        var page = context.Render<InformationPage>();
        Assert.IsNotNull(page.Find("#storage-not-persisted"));

        page.Find("#request-persistence").Click();

        page.WaitForElement("#storage-persisted");
    }

    [TestMethod]
    public void BrowserThatRefusesToKeepTheStorageIsExplained()
    {
        using var context = new AppTestContext();
        context.Workbench.GrantsPersistence = false;
        var page = context.Render<InformationPage>();

        page.Find("#request-persistence").Click();

        page.WaitForElement("#storage-refused");
        Assert.IsNotNull(page.Find("#storage-not-persisted"));
    }

    [TestMethod]
    public void AdviceIsForTheBrowserInUseWithTheSitesAddress()
    {
        using var context = new AppTestContext();
        context.Services.GetRequiredService<BrowserEnvironment>().Capabilities = new() { Browser = "Firefox" };
        var page = context.Render<InformationPage>();

        page.WaitForAssertion(() => StringAssert.Contains(page.Find("#keep-data-help").InnerHtml, "Manage Exceptions"));
        var help = page.Find("#keep-data-help");
        Assert.IsTrue(help.HasAttribute("open"), "Open while the browser doesn't keep the data.");
        StringAssert.Contains(help.QuerySelector("summary")!.TextContent, "Firefox");
        StringAssert.Contains(help.InnerHtml, "Manage Exceptions");
        Assert.AreEqual("http://localhost", page.Find("#site-address").TextContent);
    }

    [TestMethod]
    public void AdviceIsAtHandAlsoWhenTheBrowserKeepsTheData()
    {
        using var context = new AppTestContext();
        context.Workbench.IsPersisted = true;
        var page = context.Render<InformationPage>();

        var help = page.Find("#keep-data-help");
        Assert.IsFalse(help.HasAttribute("open"));
        StringAssert.Contains(help.QuerySelector("summary")!.TextContent, "your browser", "An unknown browser gets the general advice.");
    }


    [TestMethod]
    public void TheStorageSectionIsOnlyOnTheWelcomePage()
    {
        using var context = new AppTestContext();

        Assert.IsEmpty(context.Render<SettingsPage>().FindAll(".storage-status"));
        Assert.IsEmpty(context.Render<Home>().FindAll(".storage-status"));
        Assert.IsNotEmpty(context.Render<InformationPage>().FindAll(".storage-status"));
    }
}
