using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>Where a browser can't save in place, the File menu tells how to choose the folder in the browser used.</summary>
[TestClass]
public sealed class DownloadNoteTests
{
    [TestMethod]
    [DataRow("Safari", "Ask for each download")]
    [DataRow("Firefox", "Ask where to save files before downloading")]
    [DataRow("Other", "Choose the old file to replace it")]
    public void TheNoteIsForTheBrowser(string browser, string expected)
    {
        using var context = new AppTestContext(canSaveInPlace: false);
        context.Services.GetRequiredService<BrowserEnvironment>().Capabilities = new() { Browser = browser };

        Assert.Contains(expected, Open(context).Find("#download-note").TextContent);
    }

    [TestMethod]
    public void ThereIsNoNoteWhereFilesAreSavedInPlace()
    {
        using var context = new AppTestContext();

        Assert.IsEmpty(Open(context).FindAll("#download-note"));
    }

    private static IRenderedComponent<DrawingPage> Open(AppTestContext context)
    {
        var locality = LocalityDrawing.Rectangle("Club hall", 10000, 6000);
        context.Workbench.Drafts[locality.Id] = new() { Id = locality.Id, Kind = DrawingFileKind.Locality, Name = locality.Name, Json = DrawingFileSerializer.Serialize(locality), Modified = context.Time.GetUtcNow() };
        return context.Render<DrawingPage>(p => p.Add(d => d.Id, locality.Id));
    }
}
