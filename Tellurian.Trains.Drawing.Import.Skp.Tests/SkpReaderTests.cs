namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

/// <summary>SketchUp files read through the SketchUp API; inconclusive where there is none.</summary>
[TestClass]
[DoNotParallelize]
public sealed class SkpReaderTests
{
    [TestMethod]
    public void EdgesAreReadInMillimetresAndGroupsWhereTheyArePlaced()
    {
        var path = new TestSkpFile()
            .Edge(0, 0, 1000, 0)
            .Group(new TestSkpFile().Edge(0, 0, 0, 500), 1000, 0, 20)
            .Save("Group");

        var drawing = Read(path);

        Assert.HasCount(2, drawing.Drawing.Lines);
        Assert.IsTrue(drawing.Drawing.HasUnits);
        var placed = drawing.Drawing.Lines.Single(l => Math.Abs(l.Start.X - l.End.X) < FileRounding);
        Assert.AreEqual(1000, placed.Start.X, FileRounding);
        Assert.AreEqual(500, Math.Abs(placed.End.Y - placed.Start.Y), FileRounding);
        Assert.AreEqual(20, drawing.Depth, FileRounding, "The group is 20 mm higher.");
        Assert.StartsWith("SketchUp ", drawing.Drawing.Version);
    }

    [TestMethod]
    public void HiddenEdgesAreLeftOut()
    {
        var path = new TestSkpFile().Edge(0, 0, 1000, 0).HiddenEdge(0, 100, 1000, 100).Save("Hidden");

        var drawing = Read(path);

        Assert.HasCount(1, drawing.Drawing.Lines);
        Assert.AreEqual(0, drawing.Depth, FileRounding);
    }

    [TestMethod]
    public void APlainLineModuleIsImportedWithItsTrackFromEndToEnd()
    {
        var path = new TestSkpFile().Rectangle(0, 0, 1000, 500).Edge(0, 250, 1000, 250).Save("Line");

        var result = TestSketchUp.Session.Import(path, "Line");

        Assert.IsTrue(result.Import.IsImported, string.Join("; ", result.Import.Findings));
        var drawing = result.Import.Module!.Drawing;
        Assert.HasCount(2, drawing.EndPlates);
        Assert.AreEqual(500, drawing.EndPlates[0].Width, FileRounding);
        Assert.AreEqual(1000, drawing.TrackElements.OfType<FlexTrack>().Single().Path.Tessellate().Length, FileRounding);
        Assert.DoesNotContain(ImportFindingCode.UnitsAssumed, result.Import.Findings.Select(f => f.Code), "SketchUp files are in inches.");
    }

    [TestMethod]
    public void AFileThatIsntASketchUpModelIsUnreadable()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("skp-tests-").FullName, "Text.skp");
        File.WriteAllText(path, "This is no SketchUp model.");

        var result = TestSketchUp.Session.Import(path, "Text");

        Assert.IsFalse(result.Import.IsImported);
        Assert.AreEqual(ImportFindingCode.UnreadableFile, result.Import.Findings.Single().Code);
    }

    private static SkpDrawing Read(string path)
    {
        _ = TestSketchUp.Session;
        return SkpReader.Read(path);
    }
}
