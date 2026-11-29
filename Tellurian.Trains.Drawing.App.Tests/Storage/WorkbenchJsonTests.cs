using System.Text.Json;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Tests.Storage;

[TestClass]
public sealed class WorkbenchJsonTests
{
    private static RecentFile Recent(string kind) => JsonSerializer.Deserialize(
        $$"""{ "id": "{{Guid.Empty}}", "kind": "{{kind}}", "name": "Club hall", "fileName": "club.hall.json", "used": "2026-11-28T10:00:00+00:00" }""",
        WorkbenchJsonContext.Default.RecentFile)!;

    [TestMethod]
    [DataRow("endProfile", DrawingFileKind.EndProfile)]
    [DataRow("module", DrawingFileKind.Module)]
    [DataRow("catalogue", DrawingFileKind.Catalogue)]
    [DataRow("hall", DrawingFileKind.Locality)]
    [DataRow("hallPlan", DrawingFileKind.Layout)]
    [DataRow("HallPlan", DrawingFileKind.Layout)]
    [DataRow("locality", DrawingFileKind.Locality)]
    public void KindsStoredByEarlierVersionsAreRead(string stored, DrawingFileKind kind) =>
        Assert.AreEqual(kind, Recent(stored).Kind);

    [TestMethod]
    [DataRow(DrawingFileKind.EndProfile, "endProfile")]
    [DataRow(DrawingFileKind.Locality, "hall")]
    [DataRow(DrawingFileKind.Layout, "hallPlan")]
    public void KindsAreStoredAsBefore(DrawingFileKind kind, string stored)
    {
        var json = JsonSerializer.Serialize(Recent("module") with { Kind = kind }, WorkbenchJsonContext.Default.RecentFile);
        Assert.Contains($"\"kind\":\"{stored}\"", json);
    }

    [TestMethod]
    public void AnUnknownKindIsRefused() =>
        Assert.ThrowsExactly<JsonException>(() => Recent("venue"));
}
