using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Editors;
using Tellurian.Trains.Drawing.App.Pages;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.Editing.EndProfiles;

namespace Tellurian.Trains.Drawing.App.Tests.Pages;

/// <summary>The rail system of an end profile's track, chosen in the end profile editor: two-rail, three-rail or both.</summary>
[TestClass]
public sealed class TrackRailsTests
{
    [TestMethod]
    public void ATrackCanBeMadeTwoAndThreeRail()
    {
        using var context = new AppTestContext();
        var profile = SampleCatalogue.Instance.EndProfiles[0].Copy("RAILS");
        var draft = context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(DrawingFileSerializer.Serialize(profile)).Result;
        // The editor reopens with its stored selection (AP-7); a click on the canvas would need JS.
        var state = new EditorState(0, 0, 1, ["Track:0"]);
        context.Workbench.SetValueAsync(EditorState.StorageKey(draft.Id.ToString()), System.Text.Json.JsonSerializer.Serialize(state, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))).Wait();
        var page = context.Render<DrawingPage>(p => p.Add(x => x.Id, draft.Id));

        page.WaitForElement("#track-rails").Change(nameof(TrackRails.TwoAndThreeRail));

        var track = page.FindComponent<EndProfileEditor>().Instance.Current!.Tracks[0];
        Assert.AreEqual((RailSystem.ThreeRail, true), (track.RailSystem, track.IsTwoRailCompatible));
        Assert.AreEqual(nameof(TrackRails.TwoAndThreeRail), page.Find("#track-rails").GetAttribute("value"));
        page.Find("#undo").Click();
        Assert.AreEqual(RailSystem.TwoRail, page.FindComponent<EndProfileEditor>().Instance.Current!.Tracks[0].RailSystem);
    }
}
