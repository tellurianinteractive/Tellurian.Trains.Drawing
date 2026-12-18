using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Walking paths along the sides of the modules, which follow them and go on to modules joined to them (HP-18).</summary>
[TestClass]
public sealed class ModuleWalkingPathsTests
{
    private const double X = 5000, Y = 3000;

    /// <summary>The commands done one after the other, each with what an editor does after every change.</summary>
    private static LayoutDrawing Then(LayoutDrawing plan, params IEditCommand<LayoutDrawing>[] commands) =>
        commands.Aggregate(plan, (before, command) => command.Apply(before).WithPathsOfNewModules(before).WithModulePathsFollowing());

    private static (Point Start, Point End) Ends(WalkingPath path)
    {
        var points = path.CentreLine.Tessellate().Points;
        return (points[0], points[^1]);
    }

    [TestMethod]
    public void APathAlongASideIsHalfItsWidthOutsideIt()
    {
        var plan = Empty();
        var a = plan.Straight();
        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)), ModuleWalkingPaths.ToggleModulePath(WalkingPathAttachment.AlongSide(a, 0)));

        var path = plan.WalkingPaths.Single();
        var below = Y - ModuleWidth / 2 - plan.DefaultWalkingPathWidth / 2;
        Assert.AreEqual((new Point(X, below), new Point(X + ModuleLength, below)), Ends(path));
        Assert.AreEqual(WalkingPathAttachment.AlongSide(a, 0), path.Attachment);

        Assert.IsEmpty(Then(plan, ModuleWalkingPaths.ToggleModulePath(WalkingPathAttachment.AlongSide(a, 0))).WalkingPaths, "another click on the side takes its path away");
    }

    [TestMethod]
    public void APathFollowsItsModuleAndGoesWithIt()
    {
        var plan = Empty();
        var a = plan.Straight();
        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)), ModuleWalkingPaths.ToggleModulePath(WalkingPathAttachment.AlongSide(a, 1)));

        plan = Then(plan, TurnGroup(a, Angle.Quarter, new Point(X, Y)));
        var above = ModuleWidth / 2 + plan.DefaultWalkingPathWidth / 2;
        var (start, end) = Ends(plan.WalkingPaths.Single());
        Assert.AreEqual(X - above, start.X, Precision, "the left side of a module turned a quarter is to the west");
        Assert.AreEqual(Y + ModuleLength, start.Y, Precision);
        Assert.AreEqual(Y, end.Y, Precision);

        plan = Then(plan, TakeOut(a));
        Assert.IsEmpty(plan.WalkingPaths, "the path of a module taken out of the layout goes with it");
    }

    [TestMethod]
    public void AModuleJoinedToOneWithAPathGetsAPathAlongTheSameSide()
    {
        var plan = Empty();
        var (a, curve, b) = (plan.Straight(), plan.Curve(30), plan.Straight());
        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)), ModuleWalkingPaths.ToggleModulePath(WalkingPathAttachment.AlongSide(a, 0)));

        plan = Then(plan, Append(Right(a), curve), Append(Right(curve), b));

        CollectionAssert.AreEquivalent(
            new[] { WalkingPathAttachment.AlongSide(a, 0), WalkingPathAttachment.AlongSide(curve, 0), WalkingPathAttachment.AlongSide(b, 0) },
            plan.WalkingPaths.Select(p => p.Attachment).ToArray());
        var paths = plan.WalkingPaths.OrderBy(p => p.Id).Select(Ends).ToList();
        Assert.IsLessThan(Precision, paths[0].End.DistanceTo(paths[1].Start), "the paths of joined modules meet");
        Assert.IsLessThan(Precision, paths[1].End.DistanceTo(paths[2].Start));
    }

    [TestMethod]
    public void AModuleInsertedBetweenTwoWithPathsGetsOne()
    {
        var plan = Empty();
        var (a, b, inserted) = (plan.Straight(), plan.Straight(), plan.Straight(300));
        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)), Append(Right(a), b),
            ModuleWalkingPaths.ToggleModulePath(WalkingPathAttachment.AlongSide(a, 1)), ModuleWalkingPaths.ToggleModulePath(WalkingPathAttachment.AlongSide(b, 1)));

        plan = Then(plan, Insert(Right(a), inserted));

        Assert.IsTrue(plan.WalkingPaths.Any(p => p.Attachment == WalkingPathAttachment.AlongSide(inserted, 1)));
        Assert.HasCount(3, plan.WalkingPaths);
    }

    [TestMethod]
    public void AModuleJoinedWhereNoPathIsGetsNone()
    {
        var plan = Empty();
        var (a, b) = (plan.Straight(), plan.Straight());
        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)), Append(Right(a), b));

        Assert.IsEmpty(plan.WalkingPaths);
    }

    [TestMethod]
    public void ADuckUnderGetsAPathAcrossItWhenItIsPlaced()
    {
        var plan = Empty();
        var (a, duckUnder) = (plan.Straight(), plan.Straight());
        plan.Layout.FindModule(duckUnder)!.Module.Drawing.DuckUnderAreas.Add(new() { Area = PathDrawing.Rectangle(new Point(ModuleLength / 2, 0), 400, ModuleWidth, Angle.Zero) });

        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)), Append(Right(a), duckUnder));

        var path = plan.WalkingPaths.Single();
        Assert.AreEqual(WalkingPathAttachment.ThroughDuckUnder(duckUnder, 0), path.Attachment);
        var (start, end) = Ends(path);
        var middle = X + ModuleLength + ModuleLength / 2;
        Assert.AreEqual(middle, start.X, Precision, "at right angles to the track");
        Assert.AreEqual(middle, end.X, Precision);
        var reach = ModuleWidth / 2 + plan.DefaultWalkingPathWidth / 2;
        CollectionAssert.AreEquivalent(new[] { Y - reach, Y + reach }, new[] { Math.Round(start.Y, 6), Math.Round(end.Y, 6) }, "out to where paths along the sides run");

        plan = Then(plan, WalkingPathCommands.Remove(path.Id), MoveGroup(a, new Vector(0, 500)));
        Assert.IsEmpty(plan.WalkingPaths, "a path through a duck-under that was deleted stays deleted");
    }

    [TestMethod]
    public void DuckUndersPlacedWithoutPathsGetThemOnRequest()
    {
        var plan = Empty();
        var (a, duckUnder, unplaced) = (plan.Straight(), plan.Straight(), plan.Straight());
        foreach (var id in new[] { duckUnder, unplaced })
            plan.Layout.FindModule(id)!.Module.Drawing.DuckUnderAreas.Add(new() { Area = PathDrawing.Rectangle(new Point(ModuleLength / 2, 0), 400, ModuleWidth, Angle.Zero) });
        // Placed without what an editor does after a change, as in a layout drawing saved before modules got their paths.
        plan = plan.Do(Place(a, new Pose(new(X, Y), Angle.Zero)), Append(Right(a), duckUnder));
        Assert.IsEmpty(plan.WalkingPaths);
        Assert.IsTrue(ModuleWalkingPaths.LacksDuckUnderPaths(plan));

        plan = plan.Do(ModuleWalkingPaths.AddDuckUnderPaths());

        Assert.AreEqual(WalkingPathAttachment.ThroughDuckUnder(duckUnder, 0), plan.WalkingPaths.Single().Attachment, "only the placed module");
        Assert.AreEqual(X + ModuleLength * 1.5, Ends(plan.WalkingPaths.Single()).Start.X, Precision);
        Assert.IsFalse(ModuleWalkingPaths.LacksDuckUnderPaths(plan));
        Assert.AreSame(plan, plan.Do(ModuleWalkingPaths.AddDuckUnderPaths()), "none twice");
    }

    [TestMethod]
    public void TheSideNearestAClickIsFound()
    {
        var plan = Empty();
        var a = plan.Straight();
        plan = Then(plan, Place(a, new Pose(new(X, Y), Angle.Zero)));
        var scene = LayoutScene.Of(plan);

        Assert.AreEqual(WalkingPathAttachment.AlongSide(a, 0), plan.ModuleSideAt(scene, new(X + 500, Y - ModuleWidth / 2 - 300), 600));
        Assert.AreEqual(WalkingPathAttachment.AlongSide(a, 1), plan.ModuleSideAt(scene, new(X + 500, Y + 50), 600), "on the module, nearer its left side");
        Assert.IsNull(plan.ModuleSideAt(scene, new(X + 500, Y - 2000), 600));
    }
}
