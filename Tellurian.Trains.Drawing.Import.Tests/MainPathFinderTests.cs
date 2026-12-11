using Tellurian.Trains.Drawing.Import.Recognition;

namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>
/// The main path of an imported module, worked out from its two end plates: a straight or a single curve; none for
/// other shapes.
/// </summary>
[TestClass]
public sealed class MainPathFinderTests
{
    private const double Width = 500;

    [TestMethod]
    public void PlatesFacingEachOtherInLineGiveAStraight()
    {
        var main = MainPathFinder.Find(PlatesOf(new PathBuilder(Pose.Origin).Straight(1050).Build()))!;

        Assert.AreEqual(1050, main.Length, Precision);
        Assert.IsTrue(main.Segments.All(s => s is LineSegment));
    }

    [TestMethod]
    [DataRow(2000.0, 30.0, DisplayName = "A curve to the left")]
    [DataRow(3000.0, -45.0, DisplayName = "A curve to the right")]
    public void PlatesAtAnAngleGiveTheCurveBetweenThem(double radius, double turn)
    {
        var drawn = new PathBuilder(new Pose(new Point(100, 200), new Angle(20))).Curve(radius, turn).Build();

        var main = MainPathFinder.Find(PlatesOf(drawn))!;

        var arc = (ArcSegment)main.Segments.Single();
        Assert.AreEqual(radius, arc.Radius, Precision);
        Assert.AreEqual(turn, arc.SweepDegrees, Precision);
    }

    [TestMethod]
    public void TheMeasuresAreTakenAlongIt()
    {
        var drawing = new ModuleDrawing { EndPlates = [.. PlatesOf(new PathBuilder(Pose.Origin).Curve(2000, 30).Build())] };
        drawing.MainPath = PathDrawing.From(MainPathFinder.Find(drawing.EndPlates)!);

        var measures = ModuleMeasurement.Derive(drawing, _ => null);

        Assert.AreEqual(2000, measures.Radius!.Value, Precision);
        Assert.AreEqual(30, measures.Angle!.Value, Precision);
        Assert.AreEqual(0, measures.Straight!.Value, Precision);
    }

    [TestMethod]
    public void OtherShapesGiveNone()
    {
        var straight = PlatesOf(new PathBuilder(Pose.Origin).Straight(1000).Build());
        var sBend = PlatesOf(new PathBuilder(Pose.Origin).Curve(2000, 15).Curve(2000, -15).Build());
        var uTurn = PlatesOf(new PathBuilder(Pose.Origin).Curve(500, 180).Build());
        var curveAndStraight = PlatesOf(new PathBuilder(Pose.Origin).Straight(300).Curve(2500, 15).Build());
        var twoRadii = PlatesOf(new PathBuilder(Pose.Origin).Curve(2000, 15).Curve(3000, 15).Build());

        Assert.IsNull(MainPathFinder.Find([straight[0]]), "One end plate.");
        Assert.IsNull(MainPathFinder.Find([.. straight, straight[1]]), "Three end plates.");
        Assert.IsNull(MainPathFinder.Find(sBend), "Plates side by side but out of line.");
        Assert.IsNull(MainPathFinder.Find(uTurn), "A turn back.");
        Assert.IsNull(MainPathFinder.Find(curveAndStraight), "A straight and a curve.");
        Assert.IsNull(MainPathFinder.Find(twoRadii), "Curves of two radii.");
        Assert.IsNull(MainPathFinder.Find([Turned(straight[0]), Turned(straight[1])]), "Plates facing away from each other.");
    }

    /// <summary>The end plates of a module along <paramref name="main"/>, facing out, as the importer gives them.</summary>
    private static List<ModuleEndPlate> PlatesOf(SegmentPath main) =>
    [
        new ModuleEndPlate { Id = 1, Pose = main.StartPose.Reversed(), Width = Width },
        new ModuleEndPlate { Id = 2, Pose = main.EndPose, Width = Width },
    ];

    private static ModuleEndPlate Turned(ModuleEndPlate plate) => new() { Id = plate.Id, Pose = plate.Pose.Reversed(), Width = plate.Width };
}
