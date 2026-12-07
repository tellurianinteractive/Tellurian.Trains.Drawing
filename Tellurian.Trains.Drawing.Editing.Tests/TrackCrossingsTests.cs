using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// Crossings of tracks drawn as polylines: where two tracks cross and both go on, unlike a turnout, where one ends on the
/// other; and selecting one by clicking near it.
/// </summary>
[TestClass]
public sealed class TrackCrossingsTests
{
    private const double Tolerance = 10;

    [TestMethod]
    public void TwoTracksCrossingMidLineMakeACrossing()
    {
        var drawing = Drawing(Track(1, (0, 0), (1000, 0)), Track(2, (0, -100), (1000, 112.6)));

        var crossing = TrackCrossings.Of(drawing).Single();

        Assert.AreEqual(1, crossing.FirstTrack);
        Assert.AreEqual(2, crossing.SecondTrack);
        Assert.AreEqual(0, crossing.At.Y, Precision);
        Assert.AreEqual(12, crossing.CrossingAngle, 0.01);
    }

    [TestMethod]
    public void ATrackEndingOnAnotherIsATurnoutNotACrossing()
    {
        var drawing = Drawing(Track(1, (0, 0), (1000, 0)), Track(2, (500, 0), (900, 85)));

        Assert.IsEmpty(TrackCrossings.Of(drawing));
    }

    [TestMethod]
    public void TracksCrossingAtACornerOfBothAreFoundOnce()
    {
        // As imported: both tracks have a point where they cross.
        var drawing = Drawing(Track(1, (0, 0), (500, 0), (1000, 0)), Track(2, (0, -50), (500, 0), (1000, 50)));

        Assert.HasCount(1, TrackCrossings.Of(drawing));
    }

    [TestMethod]
    public void TheSlipCurvesLieInTheObtuseAngles()
    {
        var crossing = new TrackCrossing(Point.Origin, 1, 2, Angle.Zero, new Angle(12));

        var angles = crossing.ObtuseAngles.Select(a => a.Degrees).Order().ToArray();

        Assert.AreEqual(96, angles[0], Precision);
        Assert.AreEqual(276, angles[1], Precision);
    }

    [TestMethod]
    public void AClickNearACrossingSelectsItAndFurtherAwayTheTrack()
    {
        var content = new ModuleFileContent { Module = new Module { Name = "Crossing", Drawing = Drawing(Track(1, (0, 0), (500, 0), (1000, 0)), Track(2, (0, -50), (500, 0), (1000, 50))) } };
        var scene = new ModuleScene();

        Assert.IsTrue(scene.TryHitTest(content, new Point(503, 2), Tolerance, out var near));
        Assert.IsTrue(scene.TryHitTest(content, new Point(800, 1), Tolerance, out var away));

        Assert.AreEqual(ModuleItem.OfCrossing(0), near, "Not the point the tracks have there.");
        Assert.AreEqual(ModuleItem.OfTrack(1), away);
        Assert.Contains(ModuleItem.OfCrossing(0), ModuleScene.Items(content).ToList());
    }

    private static ModuleDrawing Drawing(params TrackElement[] tracks) => new() { TrackElements = [.. tracks] };

    private static FlexTrack Track(int id, params (double X, double Y)[] points) =>
        new() { Id = id, Path = PathDrawing.Polyline(points.Select(p => new Point(p.X, p.Y))) };
}
