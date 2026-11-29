using System.Xml.Linq;

namespace Tellurian.Trains.Drawing.Model.Tests;

[TestClass]
public sealed class ModuleDrawFilesTests
{
    private static string? AppVersion(string json) => DrawingFileSerializer.ReadHeader(json).AppVersion;

    [TestMethod]
    public void CurrentVersionIsTheVersionInDirectoryBuildPropsWithoutBuildMetadata()
    {
        var props = XDocument.Load(Path.Combine(RepositoryFiles.Root, "Directory.Build.props"));
        var version = props.Descendants("Version").Single().Value;
        Assert.DoesNotContain("+", ModuleDrawVersion.Current);
        Assert.AreEqual(version, ModuleDrawVersion.Current);
    }

    [TestMethod]
    public void EveryKindIsWrittenWithModuleDrawsVersion()
    {
        var catalogue = TestCatalogue.Instance;
        var files = new[]
        {
            ModuleDrawFiles.Serialize(TestProfiles.FremoSingle()),
            ModuleDrawFiles.Serialize(ModuleFileContent.Create(TestModules.Station(), TestCatalogue.Lookup)),
            ModuleDrawFiles.Serialize(catalogue),
            ModuleDrawFiles.Serialize(TestLocalityDrawings.Club()),
            ModuleDrawFiles.Serialize(TestLocalityDrawings.Plan(catalogue)),
        };
        foreach (var json in files) Assert.AreEqual(ModuleDrawVersion.Current, AppVersion(json), DrawingFileSerializer.ReadHeader(json).Kind.ToString());
    }

    [TestMethod]
    public void AFileUpgradedToTheCurrentSchemaVersionIsWrittenWithModuleDrawsVersion()
    {
        var older = File.ReadAllText(Path.Combine(RepositoryFiles.Root, "Tellurian.Trains.Drawing.Model.Tests", "SchemaVersion1", "fremo-h0-b96.endprofile.json"));
        Assert.AreEqual(1, DrawingFileSerializer.ReadHeader(older).SchemaVersion);
        var upgraded = ModuleDrawFiles.AtCurrentVersion(older);
        Assert.AreEqual(DrawingFileFormat.CurrentSchemaVersion(DrawingFileKind.EndProfile), DrawingFileSerializer.ReadHeader(upgraded).SchemaVersion);
        Assert.AreEqual(ModuleDrawVersion.Current, AppVersion(upgraded));
    }

    [TestMethod]
    public void AFileAtTheCurrentSchemaVersionIsLeftAsItIs()
    {
        var json = DrawingFileSerializer.Serialize(TestProfiles.FremoSingle(), "0.1.0");
        Assert.AreEqual(json, ModuleDrawFiles.AtCurrentVersion(json));
    }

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
