namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>Lines read from DXF files: entities, units, blocks, and what is left out.</summary>
[TestClass]
public sealed class DxfReaderTests
{
    private const int Centimetres = 5;

    [TestMethod]
    public void ALineIsReadInMillimetresWhenNoUnitsAreGiven()
    {
        var drawing = DxfReader.Parse(TestDxf.Entities(TestDxf.Line(0, 0, 100, 50)));

        var line = drawing.Lines.Single();
        Assert.AreEqual(new Point(100, 50), line.End);
        Assert.IsFalse(drawing.HasUnits);
    }

    [TestMethod]
    public void UnitsAreConvertedToMillimetres()
    {
        var drawing = DxfReader.Parse(TestDxf.File(Centimetres, "", TestDxf.Line(0, 0, 10, 0)));

        Assert.IsTrue(drawing.HasUnits);
        Assert.AreEqual(100, drawing.Lines.Single().End.X, Precision);
    }

    [TestMethod]
    public void AClosedPolylineGivesALinePerSide()
    {
        var drawing = DxfReader.Parse(TestDxf.Entities(TestDxf.Polyline(isClosed: true, (0, 0, 0), (100, 0, 0), (100, 50, 0), (0, 50, 0))));

        Assert.HasCount(4, drawing.Lines);
        Assert.AreEqual(Point.Origin, drawing.Lines[^1].End);
    }

    [TestMethod]
    public void ABulgeIsAnArcDrawnWithShortLines()
    {
        // A bulge of 1 is a half circle, counter-clockwise from (0, 0) to (100, 0): below the chord, centre (50, 0).
        var drawing = DxfReader.Parse(TestDxf.Entities(TestDxf.Polyline(isClosed: false, (0, 0, 1), (100, 0, 0))));

        Assert.IsGreaterThan(10, drawing.Lines.Count);
        Assert.IsTrue(drawing.Lines[0].Start.IsCloseTo(Point.Origin, Precision));
        Assert.IsTrue(drawing.Lines[^1].End.IsCloseTo(new Point(100, 0), Precision));
        Assert.IsTrue(drawing.Lines.All(l => Math.Abs(l.End.DistanceTo(new Point(50, 0)) - 50) <= Precision));
        Assert.IsTrue(drawing.Lines.All(l => l.End.Y <= Precision));
    }

    [TestMethod]
    public void ABlockIsPlacedWhereItIsInsertedScaledAndTurned()
    {
        var blocks = TestDxf.Block("Track", 0, 0, TestDxf.Line(0, 0, 10, 0));

        var drawing = DxfReader.Parse(TestDxf.File(units: null, blocks, TestDxf.Insert("Track", 100, 100, 2, 90)));

        var line = drawing.Lines.Single();
        Assert.IsTrue(line.Start.IsCloseTo(new Point(100, 100), Precision));
        Assert.IsTrue(line.End.IsCloseTo(new Point(100, 120), Precision));
    }

    [TestMethod]
    public void TextAndPaperSpaceAreLeftOut()
    {
        var drawing = DxfReader.Parse(TestDxf.Entities(TestDxf.Line(0, 0, 1, 0), TestDxf.Text("Station"), TestDxf.PaperSpaceLine(0, 0, 5, 5)));

        Assert.HasCount(1, drawing.Lines);
        Assert.AreEqual(1, drawing.IgnoredEntities["TEXT"]);
    }

    [TestMethod]
    public void TextThatIsntDxfIsRefused()
    {
        Assert.ThrowsExactly<InvalidDataException>(() => DxfReader.Parse("This is not a drawing.\nNor is this."));
    }
}
