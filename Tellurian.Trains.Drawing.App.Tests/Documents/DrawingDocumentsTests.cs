using Microsoft.Extensions.Time.Testing;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.App.Tests.Fakes;
using Tellurian.Trains.Drawing.Model.AutoDraw;

namespace Tellurian.Trains.Drawing.App.Tests.Documents;

[TestClass]
public sealed class DrawingDocumentsTests
{
    private readonly InMemoryWorkbench _workbench = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 14, 12, 0, 0, TimeSpan.Zero));

    private DrawingDocuments Documents(FakeFileService files) => new(files, _workbench, _time, new global::Tellurian.Trains.Drawing.App.Settings.SettingsService(_workbench));

    [TestMethod]
    public async Task OpenedFileBecomesASavedDraftAndARecentFile()
    {
        var (id, json) = TestDrawings.LocalityDrawing(revision: 3);
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json, "h1")] };

        var result = await Documents(files).OpenAsync();

        var draft = result.Drafts.Single();
        Assert.AreEqual(id, draft.Id);
        Assert.AreEqual(DrawingFileKind.Locality, draft.Kind);
        Assert.AreEqual("Club hall", draft.Name);
        Assert.AreEqual("club.tdhall", draft.FileName);
        Assert.AreEqual("h1", draft.HandleId);
        Assert.AreEqual(3, draft.Revision);
        Assert.IsFalse(draft.HasUnsavedChanges);
        Assert.AreEqual(json, _workbench.Drafts[id].Json);
        Assert.AreEqual("club.tdhall", _workbench.Recent.Single().FileName);
    }

    [TestMethod]
    public async Task CancelledOpenDoesNothing()
    {
        var result = await Documents(new FakeFileService { FilesToOpen = null }).OpenAsync();
        Assert.AreSame(OpenResult.Cancelled, result);
        Assert.IsEmpty(_workbench.Drafts);
    }

    [TestMethod]
    public async Task FilesThatCantBeReadAreReported()
    {
        var files = new FakeFileService { FilesToOpen = [new("bad.tdhall", "{ nope"), new("good.tdhall", TestDrawings.LocalityDrawing().Json)] };
        var result = await Documents(files).OpenAsync();
        Assert.HasCount(1, result.Drafts);
        Assert.AreEqual("bad.tdhall", result.Problems.Single().Name);
    }

    [TestMethod]
    public async Task AFileWhoseContentCantBeReadIsReportedNotOpened()
    {
        var file = System.Text.Json.Nodes.JsonNode.Parse(TestDrawings.LocalityDrawing().Json)!;
        file["content"]!["obstacles"] = "not a list";
        var files = new FakeFileService { FilesToOpen = [new("odd.tdhall", file.ToJsonString())] };

        var result = await Documents(files).OpenAsync();

        Assert.IsEmpty(result.Drafts);
        Assert.AreEqual("odd.tdhall", result.Problems.Single().Name);
        Assert.IsEmpty(_workbench.Drafts);
    }

    [TestMethod]
    public async Task OpeningAFileKeepsADraftWithUnsavedChanges()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var documents = Documents(new FakeFileService { FilesToOpen = [new("club.tdhall", json)] });
        var draft = (await documents.OpenAsync()).Drafts.Single();
        var changed = await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(TestDrawings.ReadLocalityDrawing(json).With(h => h.Name = "Renamed")));

        var reopened = (await documents.OpenAsync()).Drafts.Single();

        Assert.IsTrue(reopened.HasUnsavedChanges);
        Assert.AreEqual(changed.Json, reopened.Json);
    }

    [TestMethod]
    public async Task UpdateMarksUnsavedChangesAndTakesTheNewName()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var documents = Documents(new FakeFileService { FilesToOpen = [new("club.tdhall", json)] });
        var draft = (await documents.OpenAsync()).Drafts.Single();
        var locality = TestDrawings.ReadLocalityDrawing(json).With(h => h.Name = "Big hall");
        _time.Advance(TimeSpan.FromMinutes(5));

        var updated = await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(locality));

        Assert.IsTrue(updated.HasUnsavedChanges);
        Assert.AreEqual("Big hall", updated.Name);
        Assert.AreEqual(_time.GetUtcNow(), updated.Modified);
    }

    [TestMethod]
    public async Task AVersion1FileSavedWithoutChangesIsWrittenAsVersion2()
    {
        var path = Path.Combine(RepositoryPaths.Root, "Tellurian.Trains.Drawing.Model.Tests", "SchemaVersion1", "fremo-h0-b96.endprofile.json");
        var files = new FakeFileService { FilesToOpen = [new("b96.endprofile.json", File.ReadAllText(path), "p1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        var saved = await documents.SaveAsync(draft.Id, saveAs: false);

        var written = files.Saves.Single().Text;
        Assert.AreEqual(DrawingFileFormat.CurrentSchemaVersion(DrawingFileKind.EndProfile), DrawingFileSerializer.ReadHeader(written).SchemaVersion);
        Assert.AreEqual(written, saved!.Json, "The draft has what the file has.");
        Assert.AreEqual(draft.Id, DrawingFileSerializer.DeserializeEndProfile(written).Id);
    }

    [TestMethod]
    public async Task AFileOfAnotherKindOfDrawingIsNeverWrittenAgain()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.layoutdrawing.json", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        await documents.SaveAsync(draft.Id, saveAs: false);

        var (_, suggested, handle, saveAs) = files.Saves.Single();
        Assert.AreEqual((".locality.json", null, true), (suggested[suggested.IndexOf('.')..], handle, saveAs), "asked where to save, with a name of its own kind");
    }

    [TestMethod]
    public async Task SaveInPlaceClearsUnsavedChanges()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        draft = await documents.UpdateAsync(draft, json);

        var saved = await documents.SaveAsync(draft.Id, saveAs: false);

        Assert.IsNotNull(saved);
        Assert.IsFalse(saved.HasUnsavedChanges);
        Assert.AreEqual(("club.locality.json", "h1", false), (files.Saves[0].SuggestedName, files.Saves[0].HandleId, files.Saves[0].SaveAs));
        Assert.AreEqual(1, _workbench.PersistenceRequests);
    }

    [TestMethod]
    public async Task ASavedFileIsWrittenByThisVersionOfModuleDraw()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.locality.json", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        draft = await documents.UpdateAsync(draft, ModuleDrawFiles.Serialize(TestDrawings.ReadLocalityDrawing(json).With(edited => edited.Name = "Edited")));

        await documents.SaveAsync(draft.Id, saveAs: false);

        Assert.AreEqual(ModuleDrawVersion.Current, DrawingFileSerializer.ReadHeader(files.Saves[0].Text).AppVersion);
    }

    [TestMethod]
    public async Task SavingRecordsTheUserNameAndDateInTheRevisionLog()
    {
        await new global::Tellurian.Trains.Drawing.App.Settings.SettingsService(_workbench).SaveAsync(new() { UserName = " Anna Andersson " });
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        var saved = await documents.SaveAsync(draft.Id, saveAs: false);

        var log = DrawingFileSerializer.DeserializeLocalityDrawing(files.Saves[0].Text).RevisionLog;
        var entry = Assert.ContainsSingle(log);
        Assert.AreEqual(("Anna Andersson", new DateOnly(2026, 11, 14)), (entry.Name, entry.Date));
        Assert.AreEqual(files.Saves[0].Text, saved!.Json, "The draft keeps the recorded log.");
    }

    [TestMethod]
    public async Task EditsAfterASaveKeepTheRecordedLog()
    {
        await new global::Tellurian.Trains.Drawing.App.Settings.SettingsService(_workbench).SaveAsync(new() { UserName = "Anna" });
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        await documents.SaveAsync(draft.Id, saveAs: false);

        // An editor's autosave serializes its own model, which doesn't have the new entry.
        var edited = await documents.UpdateAsync(draft.Id, json);

        Assert.AreEqual("Anna", Assert.ContainsSingle(DrawingRevisionLog.Read(edited.Json)).Name);
    }

    [TestMethod]
    public async Task WithoutAUserNameNothingIsRecorded()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        await documents.SaveAsync(draft.Id, saveAs: false);

        Assert.IsEmpty(DrawingFileSerializer.DeserializeLocalityDrawing(files.Saves[0].Text).RevisionLog);
    }

    [TestMethod]
    public async Task SaveAsGetsANewFile()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json, "h1")], SaveAsName = "copy.tdhall" };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        var saved = await documents.SaveAsync(draft.Id, saveAs: true);

        Assert.AreEqual("copy.tdhall", saved?.FileName);
        Assert.AreEqual("new-handle", saved?.HandleId);
        Assert.AreEqual("copy.tdhall", _workbench.Recent.Single().FileName);
    }

    [TestMethod]
    public async Task AnEndProfileSavedAsWithANewDesignationBecomesANewEndProfile()
    {
        var json = TestDrawings.EndProfile();
        var files = new FakeFileService { FilesToOpen = [new("original.endprofile.json", json, "h1")], SaveAsName = "renamed.endprofile.json" };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(DrawingFileSerializer.DeserializeEndProfile(json).With(p => p.Designation = "Renamed")));

        var saved = await documents.SaveAsync(draft.Id, saveAs: true);

        Assert.IsNotNull(saved);
        Assert.AreNotEqual(draft.Id, saved.Id);
        var written = DrawingFileSerializer.DeserializeEndProfile(files.Saves.Single().Text);
        Assert.AreEqual((saved.Id, "Renamed"), (written.Id, written.Designation));
        Assert.IsNull(written.ExternalReferences);
        Assert.AreEqual(("Renamed.endprofile.json", null), (files.Saves[0].SuggestedName, files.Saves[0].HandleId), "The new end profile is not offered to replace the original's file.");
        Assert.IsFalse(_workbench.Drafts.ContainsKey(draft.Id), "The original's draft is removed; its file is unchanged.");
        Assert.IsFalse(_workbench.Drafts[saved.Id].HasUnsavedChanges);
        CollectionAssert.AreEquivalent(new[] { draft.Id, saved.Id }, _workbench.Recent.Select(f => f.Id).ToArray());
    }

    [TestMethod]
    public async Task ALocalityDrawingSavedAsWithANewNameBecomesANewLocalityDrawing()
    {
        var (id, json) = TestDrawings.LocalityDrawing();
        var registered = DrawingFileSerializer.Serialize(TestDrawings.ReadLocalityDrawing(json).With(l =>
        {
            l.Revision = 4;
            l.ExternalReferences = new(StringComparer.Ordinal) { ["moduleRegistry"] = System.Text.Json.JsonDocument.Parse("7").RootElement.Clone() };
        }));
        var files = new FakeFileService { FilesToOpen = [new("club.locality.json", registered, "h1")], SaveAsName = "other.locality.json" };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(TestDrawings.ReadLocalityDrawing(registered).With(l => l.Name = "Other hall")));

        var saved = await documents.SaveAsync(draft.Id, saveAs: true);

        Assert.IsNotNull(saved);
        Assert.AreNotEqual(id, saved.Id);
        var written = TestDrawings.ReadLocalityDrawing(files.Saves.Single().Text);
        Assert.AreEqual((saved.Id, "Other hall", 0), (written.Id, written.Name, written.Revision));
        Assert.IsNull(written.ExternalReferences);
        Assert.AreEqual("Other hall.locality.json", files.Saves[0].SuggestedName);
        Assert.IsFalse(_workbench.Drafts.ContainsKey(id));
        CollectionAssert.AreEquivalent(new[] { id, saved.Id }, _workbench.Recent.Select(f => f.Id).ToArray());
    }

    [TestMethod]
    public async Task AModuleSavedAsWithANewNameKeepsItsId()
    {
        var catalogue = TestCatalogue.Instance;
        AutoDrawExit west = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Tellby", Standard = "FREMO/H0-RE", Straight = 1000, Exits = [west, west with { Label = "E", Direction = ExitSide.Right }] }, catalogue).Module!;
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, catalogue.FindEndProfile));
        var files = new FakeFileService { FilesToOpen = [new("tellby.module.json", json, "h1")], SaveAsName = "other.module.json" };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(ModuleFileContent.Create(module.With(m => m.Name = "Other"), catalogue.FindEndProfile)));

        var saved = await documents.SaveAsync(draft.Id, saveAs: true);

        Assert.AreEqual(draft.Id, saved?.Id);
    }

    [TestMethod]
    public async Task AnEndProfileSavedAsWithTheSameDesignationKeepsItsId()
    {
        var files = new FakeFileService { FilesToOpen = [new("original.endprofile.json", TestDrawings.EndProfile(), "h1")], SaveAsName = "copy.endprofile.json" };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        var saved = await documents.SaveAsync(draft.Id, saveAs: true);

        Assert.AreEqual(draft.Id, saved?.Id);
        Assert.AreEqual("copy.endprofile.json", _workbench.Recent.Single().FileName);
    }

    [TestMethod]
    public async Task ARenamedEndProfileSavedInPlaceKeepsItsId()
    {
        var json = TestDrawings.EndProfile();
        var files = new FakeFileService { FilesToOpen = [new("original.endprofile.json", json, "h1")] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(DrawingFileSerializer.DeserializeEndProfile(json).With(p => p.Designation = "Renamed")));

        var saved = await documents.SaveAsync(draft.Id, saveAs: false);

        Assert.AreEqual((draft.Id, "Renamed"), (saved?.Id, saved?.SavedName));
        Assert.AreEqual("Renamed", _workbench.Recent.Single().Name);
    }

    [TestMethod]
    public async Task ADraftStoredWithoutItsSavedNameIsComparedWithTheRecentFile()
    {
        var json = TestDrawings.EndProfile();
        var files = new FakeFileService { FilesToOpen = [new("original.endprofile.json", json, "h1")], SaveAsName = "renamed.endprofile.json" };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();
        var changed = await documents.UpdateAsync(draft, DrawingFileSerializer.Serialize(DrawingFileSerializer.DeserializeEndProfile(json).With(p => p.Designation = "Renamed")));
        await _workbench.SaveDraftAsync(changed with { SavedName = null });

        var saved = await documents.SaveAsync(draft.Id, saveAs: true);

        Assert.AreNotEqual(draft.Id, saved?.Id);
    }

    [TestMethod]
    public async Task CancelledSaveKeepsUnsavedChanges()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService { FilesToOpen = [new("club.tdhall", json)], SaveAsName = null };
        var documents = Documents(files);
        var draft = await documents.UpdateAsync((await documents.OpenAsync()).Drafts.Single(), json);

        Assert.IsNull(await documents.SaveAsync(draft.Id, saveAs: false));
        Assert.IsTrue(_workbench.Drafts[draft.Id].HasUnsavedChanges);
    }

    [TestMethod]
    public async Task DownloadSuggestsThePreviousFileName()
    {
        var (_, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService(canSaveInPlace: false) { FilesToOpen = [new("club.tdhall", json)] };
        var documents = Documents(files);
        var draft = (await documents.OpenAsync()).Drafts.Single();

        var saved = await documents.SaveAsync(draft.Id, saveAs: false);

        Assert.AreEqual("club.locality.json", files.Saves[0].SuggestedName, "A legacy name gets the current extension.");
        Assert.IsNull(saved?.HandleId);
    }

    [TestMethod]
    public async Task NewDrawingIsAnUnsavedDraftWithoutAFile()
    {
        var (id, json) = TestDrawings.LocalityDrawing("New hall");
        var draft = await Documents(new FakeFileService()).CreateAsync(json);
        Assert.AreEqual((id, "New hall", true, (string?)null), (draft.Id, draft.Name, draft.HasUnsavedChanges, draft.FileName));
        Assert.AreSame(draft, _workbench.Drafts[id]);
        Assert.IsEmpty(_workbench.Recent);
    }

    [TestMethod]
    public async Task RecentFileWithHandleIsReopened()
    {
        var (id, json) = TestDrawings.LocalityDrawing();
        var files = new FakeFileService();
        files.Reopenable["h1"] = new("club.tdhall", json, "h1");
        var recent = new RecentFile { Id = id, Kind = DrawingFileKind.Locality, Name = "Club hall", FileName = "club.tdhall", HandleId = "h1", Used = _time.GetUtcNow() };

        var result = await Documents(files).ReopenAsync(recent);

        Assert.AreEqual(id, result?.Drafts.Single().Id);
        Assert.IsNull(await Documents(files).ReopenAsync(recent with { HandleId = "gone" }));
        Assert.IsNull(await Documents(files).ReopenAsync(recent with { HandleId = null }));
    }

    [TestMethod]
    [DataRow("Club hall", null, "Club hall.locality.json")]
    [DataRow("A/B: C", null, "A-B- C.locality.json")]
    [DataRow("a<b>c\"d\\e|f?g*h", null, "a-b-c-d-e-f-g-h.locality.json")]
    [DataRow("  ", null, "Locality.locality.json")]
    [DataRow("Club hall", "old.tdhall", "old.locality.json")]
    [DataRow("Club hall", "old.hall.json", "old.locality.json")]
    [DataRow("Club hall", "old.HALL.JSON", "old.locality.json")]
    [DataRow("Club hall", "mine.json", "mine.json")]
    [DataRow("Club hall", "Club layout.layoutdrawing.json", "Club hall.locality.json", DisplayName = "a file of another kind of drawing")]
    public void SuggestedFileNames(string name, string? fileName, string expected)
    {
        var draft = new Draft { Id = Guid.NewGuid(), Kind = DrawingFileKind.Locality, Name = name, Json = "{}", FileName = fileName, Modified = default };
        Assert.AreEqual(expected, DrawingDocuments.SuggestedFileName(draft));
    }
}
