using Bunit;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Tests.Storage;

/// <summary>
/// The kind of a draft or recent file as the browser stores it: the camelCase of the kind's value before the kinds were
/// renamed (<c>"hall"</c>, <c>"hallPlan"</c>), so what earlier versions stored is read, in any case, and earlier versions
/// read what this one stores.
/// </summary>
[TestClass]
public sealed class IndexedDbWorkbenchTests
{
    private const string ModulePath = "./js/workbench.js";

    private static string StoredRecentFile(string kind) =>
        $$"""{ "id": "{{Guid.Empty}}", "kind": "{{kind}}", "name": "Club hall", "fileName": "club.hall.json", "used": "2026-11-28T10:00:00+00:00" }""";

    private static async Task<RecentFile> ReadRecentFile(string kind)
    {
        using var context = new BunitContext();
        context.JSInterop.SetupModule(ModulePath).Setup<string>("getAll", _ => true).SetResult($"[{StoredRecentFile(kind)}]");
        await using var workbench = new IndexedDbWorkbench(context.JSInterop.JSRuntime);
        return (await workbench.GetRecentFilesAsync()).Single();
    }

    [TestMethod]
    [DataRow("endProfile", DrawingFileKind.EndProfile)]
    [DataRow("module", DrawingFileKind.Module)]
    [DataRow("catalogue", DrawingFileKind.Catalogue)]
    [DataRow("hall", DrawingFileKind.Locality)]
    [DataRow("HALL", DrawingFileKind.Locality)]
    [DataRow("hallPlan", DrawingFileKind.Layout)]
    [DataRow("HallPlan", DrawingFileKind.Layout)]
    [DataRow("locality", DrawingFileKind.Locality)]
    public async Task KindsStoredByEarlierVersionsAreRead(string stored, DrawingFileKind kind) =>
        Assert.AreEqual(kind, (await ReadRecentFile(stored)).Kind);

    [TestMethod]
    [DataRow(DrawingFileKind.EndProfile, "endProfile")]
    [DataRow(DrawingFileKind.Locality, "hall")]
    [DataRow(DrawingFileKind.Layout, "hallPlan")]
    public async Task KindsAreStoredAsBefore(DrawingFileKind kind, string stored)
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule(ModulePath);
        module.Setup<object?>("put", _ => true).SetResult(null);
        await using var workbench = new IndexedDbWorkbench(context.JSInterop.JSRuntime);

        await workbench.SaveDraftAsync(new Draft { Id = Guid.Empty, Kind = kind, Name = "Club", Json = "{}", Modified = default });

        var json = (string)module.Invocations["put"].Single().Arguments[1]!;
        Assert.Contains($"\"kind\":\"{stored}\"", json);
    }

    [TestMethod]
    public async Task AnUnknownKindIsRefused() =>
        await Assert.ThrowsExactlyAsync<System.Text.Json.JsonException>(() => ReadRecentFile("venue"));
}
