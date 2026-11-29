namespace Tellurian.Trains.Drawing.Model.Tests;

[TestClass]
public sealed class ModuleDrawFilesTests
{
    [TestMethod]
    [DataRow("club.hall.json", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("club.HALL.JSON", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("club.tdhall", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("meeting.hallplan.json", DrawingFileKind.Layout, "meeting.layoutdrawing.json")]
    [DataRow("meeting.tdhallplan", DrawingFileKind.Layout, "meeting.layoutdrawing.json")]
    [DataRow("club.locality.json", DrawingFileKind.Locality, "club.locality.json")]
    [DataRow("station.tdmodule", DrawingFileKind.Module, "station.module.json")]
    [DataRow("mine.json", DrawingFileKind.Locality, "mine.json")]
    public void FormerAndLegacyExtensionsBecomeTheCurrentOne(string fileName, DrawingFileKind kind, string expected) =>
        Assert.AreEqual(expected, ModuleDrawFiles.WithCurrentExtension(fileName, kind));
}
