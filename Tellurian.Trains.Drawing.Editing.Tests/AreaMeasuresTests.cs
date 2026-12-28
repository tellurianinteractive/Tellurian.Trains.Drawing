using Tellurian.Trains.Drawing.Editing.LocalityDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Tests;

[TestClass]
public sealed class AreaMeasuresTests
{
    private static readonly PathDrawing Stage = Area(new(1000, 500), new(3000, 500), new(3000, 1500), new(1000, 1500));

    private static PathDrawing Area(params Point[] corners) => new PathCorners(corners, new double[corners.Length], isClosed: true).ToDrawing();

    private static void AssertCorners(PathDrawing? area, params Point[] expected)
    {
        Assert.IsNotNull(area);
        var corners = PathCorners.From(area).Corners;
        Assert.HasCount(expected.Length, corners);
        for (var i = 0; i < expected.Length; i++) Assert.IsTrue(expected[i].IsCloseTo(corners[i]), $"corner {i + 1} is at {corners[i]}, not {expected[i]}");
    }

    [TestMethod]
    public void AnAreaIsPlacedByItsCentreOrACorner()
    {
        Assert.AreEqual(new Point(2000, 1000), AreaMeasures.PositionOf(Stage, AreaMeasures.Centre));
        Assert.AreEqual(new Point(3000, 1500), AreaMeasures.PositionOf(Stage, 2));

        AssertCorners(AreaMeasures.MovedTo(Stage, 2, new(12000, 8000)), new(10000, 7000), new(12000, 7000), new(12000, 8000), new(10000, 8000));
        AssertCorners(AreaMeasures.MovedTo(Stage, AreaMeasures.Centre, new(0, 0)), new(-1000, -500), new(1000, -500), new(1000, 500), new(-1000, 500));
    }

    [TestMethod]
    [DataRow(AreaMeasures.Centre), DataRow(0), DataRow(1), DataRow(2), DataRow(3)]
    public void TheReferencePointStaysWhenARectangleIsResizedOrTurned(int reference)
    {
        var position = AreaMeasures.PositionOf(Stage, reference);

        var changed = AreaMeasures.Turned(AreaMeasures.Resized(Stage, reference, 2500, 800)!, reference, new(30))!;

        Assert.IsTrue(position.IsCloseTo(AreaMeasures.PositionOf(changed, reference)));
        Assert.IsTrue(changed.TryGetRectangle(out _, out var width, out var depth, out var rotation));
        Assert.AreEqual(2500, width, TestTolerance.Precision);
        Assert.AreEqual(800, depth, TestTolerance.Precision);
        Assert.AreEqual(30, rotation.Degrees, TestTolerance.Precision);
    }

    [TestMethod]
    public void ARectangleDrawnClockwiseKeepsTheNumbersOfItsCorners()
    {
        var clockwise = Area(new(1000, 1500), new(3000, 1500), new(3000, 500), new(1000, 500));

        AssertCorners(AreaMeasures.Resized(clockwise, 0, 1000, 400), new(1000, 1500), new(2000, 1500), new(2000, 1100), new(1000, 1100));
        AssertCorners(AreaMeasures.Turned(clockwise, 0, new(0)), new(1000, 1500), new(3000, 1500), new(3000, 500), new(1000, 500));
    }

    [TestMethod]
    public void OnlyARectangleHasAWidthAndOnlyARectangleOrCircleACentre()
    {
        var counter = Area(new(0, 0), new(3000, 0), new(3000, 600), new(600, 600), new(600, 2000), new(0, 2000));

        Assert.IsNull(AreaMeasures.Resized(counter, 0, 1000, 1000));
        Assert.IsNull(AreaMeasures.Turned(counter, 0, new(10)));
        Assert.IsNull(AreaMeasures.Resized(Stage, 0, 0, 1000));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => AreaMeasures.PositionOf(counter, AreaMeasures.Centre));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => AreaMeasures.PositionOf(counter, 6));
        Assert.AreEqual(new Point(5, 7), AreaMeasures.PositionOf(PathDrawing.Circle(new(5, 7), 400), AreaMeasures.Centre));
    }

    [TestMethod]
    public void AnAreaWithAnArcIsMovedWhole()
    {
        var bar = new PathCorners([new(0, 0), new(2000, 0), new(2000, 1000), new(0, 1000)], [0, 180, 0, 0], isClosed: true).ToDrawing();

        var moved = AreaMeasures.MovedTo(bar, 1, new(5000, 3000));

        AssertCorners(moved, new(3000, 3000), new(5000, 3000), new(5000, 4000), new(3000, 4000));
        Assert.AreEqual(180, PathCorners.From(moved).Sweeps[1], TestTolerance.Precision);
    }

    [TestMethod]
    public void TheCommandChangesTheAreaOfItsItemOnly()
    {
        var locality = LocalityDrawing.Rectangle("Hall", 10000, 8000).With(l =>
        {
            l.Add(new Obstacle { Kind = ObstacleKind.Furniture, Area = Stage, Label = "Stage" });
            l.Add(new NoGoZone { Area = Stage, Reason = "Fire hose" });
        });
        var moved = AreaMeasures.MovedTo(Stage, 0, new(0, 0));

        var obstacle = LocalityDrawingCommands.SetArea(LocalityDrawingItem.Obstacle(0), moved).Apply(locality);
        var zone = LocalityDrawingCommands.SetArea(LocalityDrawingItem.NoGoZone(0), moved).Apply(locality);

        Assert.AreEqual((new Point(0, 0), new Point(1000, 500), "Stage", 1), (obstacle.Obstacles[0].Area.Start, obstacle.NoGoZones[0].Area.Start, obstacle.Obstacles[0].Label, obstacle.Obstacles[0].Id));
        Assert.AreEqual((new Point(1000, 500), new Point(0, 0), "Fire hose"), (zone.Obstacles[0].Area.Start, zone.NoGoZones[0].Area.Start, zone.NoGoZones[0].Reason));
        Assert.AreSame(locality, LocalityDrawingCommands.SetArea(LocalityDrawingItem.Obstacle(5), moved).Apply(locality));
    }

    [TestMethod]
    [DataRow(false), DataRow(true)]
    public void ARectanglesDraggedCornerKeepsItsNumber(bool isClockwise)
    {
        Point[] corners = isClockwise ? [new(0, 0), new(0, 1000), new(2000, 1000), new(2000, 0)] : [new(0, 0), new(2000, 0), new(2000, 1000), new(0, 1000)];
        var area = new PathCorners([.. corners], [0, 0, 0, 0], isClosed: true).ToDrawing();
        for (var i = 0; i < 4; i++)
        {
            // Outwards, and past the opposite corner.
            foreach (var to in new[] { corners[i] + new Vector(corners[i].X > 0 ? 300 : -300, corners[i].Y > 0 ? 200 : -200), corners[(i + 2) % 4] + new Vector(corners[i].X > 0 ? -300 : 300, corners[i].Y > 0 ? -200 : 200) })
            {
                var changed = AreaMeasures.WithCornerAt(area, i, to)!;
                Assert.IsTrue(to.IsCloseTo(AreaMeasures.PositionOf(changed, i)), $"corner {i + 1}");
                Assert.IsTrue(corners[(i + 2) % 4].IsCloseTo(AreaMeasures.PositionOf(changed, (i + 2) % 4)), "the opposite one stays");
                Assert.IsTrue(changed.TryGetRectangle(out _, out _, out _, out _));
            }
        }
        Assert.IsNull(AreaMeasures.WithCornerAt(area, 0, corners[2]), "too small");
        Assert.IsNull(AreaMeasures.WithCornerAt(area, 4, new(0, 0)), "no such corner");
    }
}
