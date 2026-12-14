using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Choosing and dragging in a layout drawing, the order of its modules, and its printed page.</summary>
[TestClass]
public sealed class LayoutPointerTests
{
    private const double Near = 50;

    /// <summary>Two joined straights from (5000, 3000), and one by itself at (5000, 6000).</summary>
    private static (LayoutDrawing Plan, int A, int B, int C) Plan()
    {
        var plan = Empty();
        var (a, b, c) = (plan.Straight(), plan.Straight(), plan.Straight());
        return (plan.Do(Place(a, new(new(5000, 3000), Angle.Zero)), Append(Right(a), b), Place(c, new(new(5000, 6000), Angle.Zero))), a, b, c);
    }

    [TestMethod]
    public void AClickChoosesWhatIsThere()
    {
        var (plan, a, b, _) = Plan();
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(5400, 3100), Near);
        Assert.AreEqual(a, pointer.ModuleId);
        Assert.IsNull(pointer.Up());

        pointer.Down(plan, scene, new(7000 + Near, 3000), Near);
        Assert.AreEqual(Right(b), pointer.FreeEnd);
        Assert.AreEqual(a, pointer.ModuleId, "the module stays chosen");

        pointer.Down(plan, scene, new(6000, 3010), Near);
        Assert.AreEqual(Right(a), pointer.Joint);
        Assert.IsNull(pointer.FreeEnd);
        Assert.IsNull(pointer.ModuleId);

        pointer.Down(plan, scene, new(1000, 1000), Near);
        Assert.IsNull(pointer.Joint);
    }

    [TestMethod]
    public void ADragMovesTheWholeGroup()
    {
        var (plan, a, b, c) = Plan();
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(6400, 3100), Near);
        Assert.IsFalse(pointer.Move(plan, scene, new(6410, 3100), Near), "a click isn't a drag");
        Assert.IsTrue(pointer.Move(plan, scene, new(6400, 4100), Near));
        Assert.AreEqual(scene.Find(a)!.Group, pointer.MovingGroup);
        var moved = plan.Do(pointer.Up()!);

        Assert.IsNull(pointer.MovingGroup);
        var placement = moved.Placement();
        Assert.IsTrue(placement.Find(a)!.Pose.Position.IsCloseTo(new(5000, 4000)));
        Assert.IsTrue(placement.Find(b)!.Pose.Position.IsCloseTo(new(6000, 4000)));
        Assert.IsTrue(placement.Find(c)!.Pose.Position.IsCloseTo(new(5000, 6000)));
    }

    /// <summary>The middle of the anchor of the first group, a straight from (5000, 3000).</summary>
    private static readonly Point Middle = new(5500, 3000);

    [TestMethod]
    public void TheMarksMoveTheGroupToo()
    {
        var (plan, a, b, _) = Plan();
        var scene = LayoutScene.Of(plan);
        var anchorMark = LayoutPointer.AnchorMarkOf(scene.Find(a)!)!.Value;
        var freeEnd = LayoutPointer.MarkOf(scene.FindFreeEnd(Right(b))!, Near);
        foreach (var mark in new[] { anchorMark, freeEnd, new Point(6000, 3000) })
        {
            var pointer = new LayoutPointer();
            pointer.Down(plan, scene, mark, Near);
            Assert.IsTrue(pointer.Move(plan, scene, mark + new Vector(0, -1000), Near));
            var moved = plan.Do(pointer.Up()!);

            Assert.IsTrue(moved.Placement().Find(a)!.Pose.Position.IsCloseTo(new(5000, 2000)), $"dragged at {mark}");
        }
    }

    [TestMethod]
    public void TheMarkOfTheAnchorChoosesIt()
    {
        var (plan, a, _, _) = Plan();
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, LayoutPointer.AnchorMarkOf(scene.Find(a)!)!.Value + new Vector(-40, 20), Near);

        Assert.AreEqual(a, pointer.ModuleId);
        Assert.IsNull(pointer.Up());
    }

    [TestMethod]
    [DataRow(90, 90)]
    [DataRow(43, 45, DisplayName = "held at every 15°")]
    [DataRow(37.4, 37, DisplayName = "else whole degrees")]
    [DataRow(-170, -170)]
    [DataRow(179, 180)]
    public void TheHandleTurnsTheWholeGroupAroundTheAnchor(double dragged, double expected)
    {
        var (plan, a, b, c) = Plan();
        var scene = LayoutScene.Of(plan);
        var handle = TurnHandle.Of(plan, scene, Near).Single(h => h.Module.Id == a);
        Assert.IsTrue(handle.Centre.IsCloseTo(Middle));
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, handle.Grip, Near);
        Assert.IsTrue(pointer.Move(plan, scene, Middle + (handle.Grip - Middle).Rotated(new(dragged)), Near));
        Assert.IsNotNull(pointer.Turning);
        Assert.IsTrue(pointer.Movement.Apply(Middle).IsCloseTo(Middle));
        var turned = plan.Do(pointer.Up()!);

        Assert.IsNull(pointer.Turning);
        var placement = turned.Placement();
        Assert.IsTrue(placement.Find(a)!.Pose.Heading.IsCloseTo(new(expected)));
        Assert.IsTrue(placement.Find(b)!.Pose.Position.IsCloseTo(Middle + new Vector(500, 0).Rotated(new(expected))));
        Assert.IsTrue(placement.Find(c)!.Pose.Position.IsCloseTo(new(5000, 6000)), "the other group stays");
    }

    [TestMethod]
    public void ALockedGroupHasNoHandle()
    {
        var (plan, a, _, c) = Plan();
        plan = plan.Do(ChangeAnchor(a, anchor => anchor.IsLocked = true));

        Assert.AreEqual(c, TurnHandle.Of(plan, LayoutScene.Of(plan), Near).Single().Module.Id);
    }

    [TestMethod]
    public void ADragToAnotherGroupJoinsThem()
    {
        var (plan, _, b, c) = Plan();
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(5500, 6000), Near);
        pointer.Move(plan, scene, new(7560, 3040), Near);
        Assert.IsNotNull(pointer.Snap);
        var joined = plan.Do(pointer.Up()!);

        Assert.HasCount(1, joined.Anchors);
        Assert.IsTrue(joined.Placement().Find(c)!.Pose.Position.IsCloseTo(new(7000, 3000)));
        Assert.IsNotNull(LayoutScene.Of(joined).FindJoint(Right(b)));
    }

    [TestMethod]
    public void ALockedGroupIsNotDragged()
    {
        var (plan, _, _, c) = Plan();
        plan = plan.Do(ChangeAnchor(c, a => a.IsLocked = true));
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(5500, 6000), Near);

        Assert.IsFalse(pointer.Move(plan, scene, new(5500, 7000), Near));
        Assert.IsNull(pointer.Up());
    }

    [TestMethod]
    public void WhatIsGoneIsNotChosenAnyMore()
    {
        var (plan, _, b, _) = Plan();
        var pointer = new LayoutPointer();
        pointer.SelectFreeEnd(Right(b));

        var without = plan.Do(TakeOut(b));
        pointer.Refresh(without, LayoutScene.Of(without));

        Assert.IsNull(pointer.FreeEnd);
    }

    [TestMethod]
    public void TheOrderHasBranchesUnderTheirModules()
    {
        var plan = Empty();
        var (a, station, b, branch) = (plan.Straight(), plan.Junction(), plan.Straight(), plan.Straight());
        plan = plan.Do(Place(station, Pose.Origin), Append(Left(station), a), Append(Right(station), b), Append(Branch(station), branch));

        var lists = LayoutOrder.Of(plan.Layout, LayoutScene.Of(plan));

        Assert.HasCount(2, lists);
        CollectionAssert.AreEqual(new[] { a, station, b }, lists[0].Rows.Select(r => r.ModuleId).ToList());
        Assert.IsNull(lists[0].Rows[0].Joint);
        Assert.AreEqual((1, 0), (lists[0].Number, lists[0].Depth));
        CollectionAssert.AreEqual(new[] { branch }, lists[1].Rows.Select(r => r.ModuleId).ToList());
        Assert.AreEqual((1, 1), (lists[1].Number, lists[1].Depth));
        Assert.AreEqual(Branch(station), lists[1].Line.StartAt);
        Assert.IsTrue(lists.SelectMany(l => l.Rows).Skip(1).All(r => r.Joint is { Marker: JointMarker.Fits }));
        Assert.IsEmpty(lists[0].BranchEnds);
    }

    [TestMethod]
    public void AStationWithAFreeThirdEndCanGetABranch()
    {
        var plan = Empty();
        var station = plan.Junction();
        plan = plan.Do(Place(station, Pose.Origin));

        Assert.AreEqual(Branch(station), LayoutOrder.Of(plan.Layout, LayoutScene.Of(plan)).Single().BranchEnds.Single());
    }

    [TestMethod]
    public void AModuleIsPlacedWithItsMiddleWhereWanted()
    {
        var plan = Empty();
        var a = plan.Straight();

        var placed = plan.Do(PlaceCentred(a, new(10000, 5000)));

        Assert.IsTrue(LayoutScene.Of(placed).Find(a)!.Outline!.Bounds.Center.IsCloseTo(new(10000, 5000)));
    }

    [TestMethod]
    public void ANewGroupIsPutWhereThereIsRoom()
    {
        var plan = Empty();
        var ids = Enumerable.Range(0, 6).Select(_ => plan.Straight()).ToArray();
        foreach (var id in ids) plan = plan.Do(PlaceCentred(id, new(10000, 5000)));

        var scene = LayoutScene.Of(plan);

        Assert.HasCount(ids.Length, scene.Modules);
        Assert.IsEmpty(LayoutCheck.Findings(plan, scene));
    }

    [TestMethod]
    public void ThePageHasTheMeasuresAndAllModules()
    {
        var (plan, a, _, _) = Plan();
        plan.Anchors[0].Dimensions = new()
        {
            ReferencePoint = AnchorReferencePoint.ExitCentre(ExitPlace.Left),
            First = LocalityElementReference.Wall(0),
            Second = LocalityElementReference.Wall(3),
        };
        plan = plan.Do(PlaceAt(a, AnchorReferencePoint.ExitCentre(ExitPlace.Left), new(-3000, 3000)));

        var sheet = LayoutSheet.Create(plan, LayoutScene.Of(plan), "Hall");

        Assert.AreEqual(plan.Name, sheet.Title.Text);
        Assert.AreEqual("Hall", sheet.Subtitle!.Text);
        Assert.IsLessThanOrEqualTo(-3000, sheet.Bounds.Min.X);
        CollectionAssert.AreEquivalent(new[] { 3000.0, 3000.0 }, LayoutSheet.Measures(plan).Select(d => Math.Round(d.Length)).ToList());
    }
}
