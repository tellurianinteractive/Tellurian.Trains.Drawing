using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Where the anchor module goes, measured from the walls and obstacles of a locality of 20 by 10 metres.</summary>
[TestClass]
public sealed class AnchorMeasuresTests
{
    private const int Bottom = 0, RightWall = 1, Top = 2, LeftWall = 3;

    private static (LayoutDrawing Plan, int Anchor, int Other) Plan(LocalityElementReference? second = null)
    {
        var plan = Empty();
        plan.Locality.Add(Obstacle.RoundPillar(new(6000, 3000), 400));
        var (a, b) = (plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, new(new(2000, 3000), Angle.Zero)), Append(Right(a), b));
        plan.Anchors[0].Dimensions = new()
        {
            ReferencePoint = AnchorReferencePoint.ExitCentre(ExitPlace.Left),
            First = LocalityElementReference.Wall(Bottom),
            Second = second ?? LocalityElementReference.Wall(LeftWall),
            AngleWall = Bottom,
        };
        return (plan, a, b);
    }

    private static Pose PoseOf(LayoutDrawing plan, int id) => plan.Placement().Find(id)!.Pose;

    [TestMethod]
    public void DistancesToTheWallsAreMeasuredStraightOut()
    {
        var (plan, _, _) = Plan();

        var setup = AnchorMeasures.Of(plan, plan.Anchors[0])!;

        Assert.AreEqual(3000, setup.First.Distance, Precision);
        Assert.IsTrue(setup.First.To.IsCloseTo(new(2000, 0)));
        Assert.AreEqual(2000, setup.Second.Distance, Precision);
        Assert.IsTrue(setup.Second.To.IsCloseTo(new(0, 3000)));
        Assert.AreEqual(0, setup.Angle!.Value.Signed.Degrees, Precision);
    }

    [TestMethod]
    public void TypedDistancesMoveTheGroup()
    {
        var (plan, a, b) = Plan();

        plan = plan.Do(AnchorMeasures.SetDistances(b, 1500, 4000));

        Assert.IsTrue(PoseOf(plan, a).Position.IsCloseTo(new(4000, 1500)));
        Assert.IsTrue(PoseOf(plan, b).Position.IsCloseTo(new(5000, 1500)));
    }

    [TestMethod]
    public void ADistanceCanBeToAnObstacle()
    {
        var (plan, a, _) = Plan(LocalityElementReference.Obstacle(1));
        Assert.AreEqual(3800, AnchorMeasures.Of(plan, plan.Anchors[0])!.Second.Distance, 1);

        plan = plan.Do(AnchorMeasures.SetDistances(a, 3500, 2000));

        var setup = AnchorMeasures.Of(plan, plan.Anchors[0])!;
        Assert.AreEqual(3500, setup.First.Distance, 1e-5);
        Assert.AreEqual(2000, setup.Second.Distance, 1e-5);
        Assert.IsLessThan(6000, PoseOf(plan, a).Position.X, "it stays on its side of the pillar");
    }

    [TestMethod]
    public void NothingMovesWhenThereIsNoSuchPlace()
    {
        var (parallel, a, _) = Plan(LocalityElementReference.Wall(Top));
        Assert.AreSame(parallel, parallel.Do(AnchorMeasures.SetDistances(a, 1000, 1000)));

        var (locked, b, _) = Plan();
        locked.Anchors[0].IsLocked = true;
        Assert.AreSame(locked, locked.Do(AnchorMeasures.SetDistances(b, 1000, 1000)));
    }

    [TestMethod]
    public void ATypedAngleTurnsTheGroupAroundTheReferencePoint()
    {
        var (plan, a, b) = Plan();

        plan = plan.Do(AnchorMeasures.SetAngle(a, Angle.Quarter));

        Assert.IsTrue(PoseOf(plan, a).Position.IsCloseTo(new(2000, 3000)));
        Assert.IsTrue(PoseOf(plan, b).Position.IsCloseTo(new(2000, 4000)));
        Assert.AreEqual(Angle.Quarter.Degrees, AnchorMeasures.Of(plan, plan.Anchors[0])!.Angle!.Value.Signed.Degrees, Precision);
    }

    [TestMethod]
    public void AModuleAlongTheWallIsAtNoAngleWhicheverWayItFaces()
    {
        var (plan, a, _) = Plan();
        plan = plan.Do(TurnGroup(a, Angle.Half, new(5000, 3000)));
        Assert.AreEqual(0, AnchorMeasures.Of(plan, plan.Anchors[0])!.Angle!.Value.Signed.Degrees, 1e-6);

        plan = plan.Do(AnchorMeasures.SetAngle(a, new(10)));

        Assert.AreEqual(-170, PoseOf(plan, a).Heading.Signed.Degrees, 1e-6, "it isn't turned around");
    }

    [TestMethod]
    public void TheNearestWallsAreSuggested()
    {
        var (plan, _, _) = Plan();

        var suggested = AnchorMeasures.Suggested(plan, plan.Anchors[0])!;

        Assert.AreEqual(ExitPlace.Left, suggested.ReferencePoint.Exit);
        CollectionAssert.AreEquivalent(new[] { LeftWall, Bottom }, new[] { suggested.First.WallIndex!.Value, suggested.Second.WallIndex!.Value });
        Assert.AreNotEqual(RightWall, suggested.AngleWall);
    }

    [TestMethod]
    public void MeasuresToWhatIsGoneAreNotShown()
    {
        var (plan, _, _) = Plan(LocalityElementReference.Obstacle(1));
        plan.Locality.Obstacles.Clear();

        Assert.IsNull(AnchorMeasures.Of(plan, plan.Anchors[0]));
    }
}
