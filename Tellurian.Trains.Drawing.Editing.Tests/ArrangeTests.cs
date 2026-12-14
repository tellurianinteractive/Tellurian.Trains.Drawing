using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Arranging the modules in the lists of their lines (HP-3): the lists are exactly as the user makes them.</summary>
[TestClass]
public sealed class ArrangeTests
{
    private static readonly Pose Start = new(new(2000, 3000), Angle.Zero);

    /// <summary>The line a, station, b with the branch x, y from the station, and the straight c that isn't placed.</summary>
    private sealed record Layout(LayoutDrawing Plan, int A, int Station, int B, int X, int Y, int C)
    {
        public int Main => Plan.Layout.MainLines.First().Id;
        public int Branch => Plan.Layout.Lines.Single(l => l.IsBranch).Id;
    }

    private static Layout WithBranch()
    {
        var plan = Empty();
        var (a, station, b, x, y, c) = (plan.Straight(), plan.Junction(), plan.Straight(), plan.Straight(), plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, Start), Append(Right(a), station, ExitPlace.Left), Append(Right(station), b), Append(Branch(station), x), Append(Right(x), y));
        return new(plan, a, station, b, x, y, c);
    }

    /// <summary>The lists as "1 2 3 | 4 5", main lines first.</summary>
    private static string Lists(LayoutDrawing plan) =>
        string.Join(" | ", plan.Layout.Lines.OrderBy(l => l.IsBranch).Select(l => string.Join(' ', l.Entries.Select(e => e.ModuleId))));

    private static string Expected(params int[][] lines) => string.Join(" | ", lines.Select(l => string.Join(' ', l)));

    private static void AssertSound(LayoutDrawing plan)
    {
        Assert.IsEmpty(plan.Placement().Problems);
        Assert.HasCount(plan.Layout.MainLines.Count(), plan.Anchors);
        Assert.AreEqual(plan.Layout.Lines.Sum(l => l.Entries.Count), LayoutScene.Of(plan).Modules.Count);
    }

    [TestMethod]
    public void EveryOrderOfALineCanBeMade()
    {
        var plan = Empty();
        var ids = Enumerable.Range(0, 4).Select(_ => plan.Straight()).ToArray();
        plan = plan.Do(Place(ids[0], Start));
        for (var i = 1; i < ids.Length; i++) plan = plan.Do(Append(Right(ids[i - 1]), ids[i], ExitPlace.Left));
        var line = plan.Layout.Lines.Single().Id;

        foreach (var moved in ids)
            for (var index = 0; index <= ids.Length; index++)
            {
                var arranged = plan.Do(Arrange(moved, line, index));

                var expected = ids.Take(index).Where(m => m != moved).Append(moved).Concat(ids.Skip(index).Where(m => m != moved)).ToArray();
                Assert.AreEqual(Expected(expected), Lists(arranged), $"{moved} to {index}");
                Assert.IsTrue(arranged.Layout.Lines.Single().Entries.All(e => !e.IsTurned), "no module is turned around");
                AssertSound(arranged);
            }
    }

    [TestMethod]
    public void TwoModulesChangePlaces()
    {
        var plan = Empty();
        var (a, b) = (plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, Start), Append(Right(a), b));

        var swapped = plan.Do(MoveInLine(a, isForward: true));

        Assert.AreEqual(Expected([b, a]), Lists(swapped));
        Assert.AreEqual(Expected([a, b]), Lists(swapped.Do(MoveInLine(a, isForward: false))));
    }

    [TestMethod]
    public void AnUnplacedModuleIsPutFirstLastOrBetween()
    {
        var l = WithBranch();

        Assert.AreEqual(Expected([l.C, l.A, l.Station, l.B], [l.X, l.Y]), Lists(l.Plan.Do(Arrange(l.C, l.Main, 0))));
        Assert.AreEqual(Expected([l.A, l.C, l.Station, l.B], [l.X, l.Y]), Lists(l.Plan.Do(Arrange(l.C, l.Main, 1))));
        Assert.AreEqual(Expected([l.A, l.Station, l.B, l.C], [l.X, l.Y]), Lists(l.Plan.Do(Arrange(l.C, l.Main, 3))));
        Assert.AreEqual(Expected([l.A, l.Station, l.B], [l.C, l.X, l.Y]), Lists(l.Plan.Do(Arrange(l.C, l.Branch, 0))));
        Assert.AreEqual(Expected([l.A, l.Station, l.B], [l.X, l.Y, l.C]), Lists(l.Plan.Do(Arrange(l.C, l.Branch, 2))), "a branch longer than its line stays a branch");
    }

    [TestMethod]
    public void AModuleIsMovedBetweenLines()
    {
        var l = WithBranch();

        var moved = l.Plan.Do(Arrange(l.A, l.Branch, 1));
        Assert.AreEqual(Expected([l.Station, l.B], [l.X, l.A, l.Y]), Lists(moved));
        AssertSound(moved);

        var back = l.Plan.Do(Arrange(l.X, l.Main, 3));
        Assert.AreEqual(Expected([l.A, l.Station, l.B, l.X], [l.Y]), Lists(back));
        AssertSound(back);
    }

    [TestMethod]
    public void AStationTakesItsBranchAlong()
    {
        var l = WithBranch();

        var moved = l.Plan.Do(Arrange(l.Station, l.Main, 3));

        Assert.AreEqual(Expected([l.A, l.B, l.Station], [l.X, l.Y]), Lists(moved));
        AssertSound(moved);
        Assert.AreSame(l.Plan, l.Plan.Do(Arrange(l.Station, l.Branch, 1)), "not into its own branch");
    }

    [TestMethod]
    public void ALineKeepsItsListWhenItsLastModulesAreTakenOut()
    {
        var l = WithBranch();

        var without = l.Plan.Do(TakeOut(l.B));

        Assert.AreEqual(Expected([l.A, l.Station], [l.X, l.Y]), Lists(without), "the branch doesn't become the end of the line");
        Assert.AreEqual(Expected([l.A, l.Station, l.C], [l.X, l.Y]), Lists(without.Do(Arrange(l.C, without.Layout.MainLines.Single().Id, 2))));
    }

    [TestMethod]
    public void NewLinesAndBranchesAreStarted()
    {
        var l = WithBranch();

        var two = l.Plan.Do(StartLine(l.A, new(10000, 8000)));
        Assert.HasCount(2, two.Layout.MainLines);
        Assert.HasCount(2, two.Anchors);
        Assert.IsTrue(LayoutScene.Of(two).Find(l.A)!.Outline!.Bounds.Center.IsCloseTo(new(10000, 8000)));
        AssertSound(two);

        var third = l.Plan.Do(StartLine(l.C, new(10000, 8000)));
        Assert.HasCount(2, third.Layout.MainLines);

        var plan = Empty();
        var (station, b) = (plan.Junction(), plan.Straight());
        plan = plan.Do(Place(station, Start), StartBranch(b, Branch(station)));
        Assert.AreEqual(Expected([station], [b]), Lists(plan));
        AssertSound(plan);
    }

    [TestMethod]
    public void WhatDoesNotFitIsStillArranged()
    {
        var plan = Empty();
        var (a, b, wide) = (plan.Straight(), plan.Straight(), plan.Straight(isDouble: true));
        plan = plan.Do(Place(a, Start), Append(Right(a), b));

        plan = plan.Do(Arrange(wide, plan.Layout.Lines.Single().Id, 1));

        Assert.AreEqual(Expected([a, wide, b]), Lists(plan));
        Assert.IsTrue(LayoutScene.Of(plan).Joints.All(j => j.Marker != JointMarker.Fits));
    }

    [TestMethod]
    public void AModuleWithOneEndIsOnlyFirstOrLast()
    {
        var plan = Empty();
        var (a, b, end) = (plan.Straight(), plan.Straight(), plan.Straight());
        plan.Layout.FindModule(end)!.Module.Drawing.Exits.RemoveAt(0);
        plan = plan.Do(Place(a, Start), Append(Right(a), b));
        var line = plan.Layout.Lines.Single().Id;

        Assert.AreSame(plan, plan.Do(Arrange(end, line, 1)));
        Assert.AreEqual(Expected([end, a, b]), Lists(plan.Do(Arrange(end, line, 0))));
        Assert.AreEqual(Expected([a, b, end]), Lists(plan.Do(Arrange(end, line, 2))));
        var alone = Empty();
        var (only, other) = (alone.Straight(), alone.Straight());
        alone.Layout.FindModule(only)!.Module.Drawing.Exits.RemoveAt(0);
        alone = alone.Do(Place(only, Start));
        Assert.AreEqual(Expected([only, other]), Lists(alone.Do(Arrange(other, alone.Layout.Lines.Single().Id, 1))));
        Assert.AreEqual(Expected([other, only]), Lists(alone.Do(Arrange(other, alone.Layout.Lines.Single().Id, 0))));
    }

    [TestMethod]
    public void AModuleIsJoinedToAnyEndOfAStation()
    {
        var plan = Empty();
        var (station, b, c) = (plan.Junction(), plan.Straight(), plan.Straight());
        plan = plan.Do(Place(station, Start));
        plan = plan.Do(Arrange(b, plan.Layout.Lines.Single().Id, 1), Append(Right(b), c));
        Assert.AreEqual(new LayoutAttachment(Right(station), Left(b)), LayoutAttachments.Of(plan).Find(b));
        Assert.IsNull(LayoutAttachments.Of(plan).Find(station), "it is the anchor");
        CollectionAssert.AreEquivalent(new[] { Left(station), Branch(station) }, LayoutAttachments.Of(plan).Targets(b).ToList(), "not to what follows it");

        foreach (var end in new[] { Left(station), Branch(station), Left(station) })
        {
            plan = plan.Do(Attach(b, end));

            Assert.AreEqual(new LayoutAttachment(end, Left(b)), LayoutAttachments.Of(plan).Find(b));
            Assert.AreEqual(new LayoutAttachment(Right(b), Left(c)), LayoutAttachments.Of(plan).Find(c), "what is joined to it follows");
            Assert.IsTrue(plan.Anchors.Single().Pose.Position.IsCloseTo(Start.Position), "the station stands");
            Assert.AreEqual(end == Branch(station) ? Expected([station], [b, c]) : Expected([station, b, c]), Lists(plan));
            AssertSound(plan);
        }
        Assert.AreSame(plan, plan.Do(Attach(b, Right(c))));
    }

    [TestMethod]
    public void AModuleByItselfIsJoinedToAnEnd()
    {
        var plan = Empty();
        var (station, b) = (plan.Junction(), plan.Straight());
        plan = plan.Do(Place(station, Start), StartLine(b, new(10000, 8000)));

        plan = plan.Do(Attach(b, Branch(station)));
        Assert.HasCount(1, plan.Anchors);
        Assert.AreEqual(Branch(station), LayoutAttachments.Of(plan).Find(b)!.To);
        Assert.IsTrue(plan.Anchors.Single().Pose.Position.IsCloseTo(Start.Position));
        AssertSound(plan);

        plan = plan.Do(Attach(b, null));
        Assert.HasCount(2, plan.Anchors);
    }

    [TestMethod]
    public void AStationWithAllItsEndsOnOneSideIsGoneOnFrom()
    {
        var plan = Empty();
        var (station, b) = (plan.Junction(), plan.Straight());
        var exits = plan.Layout.FindModule(station)!.Module.Drawing.Exits;
        foreach (var exit in exits) exit.Direction = ExitSide.Left;
        plan = plan.Do(Place(station, Start));

        plan = plan.Do(Arrange(b, plan.Layout.Lines.Single().Id, 1));

        Assert.HasCount(1, plan.Anchors);
        Assert.AreEqual(station, LayoutAttachments.Of(plan).Find(b)!.To.ModuleId);
        AssertSound(plan);
    }

    [TestMethod]
    public void TheAnchorStaysWhereItIs()
    {
        var l = WithBranch();

        var moved = l.Plan.Do(Arrange(l.C, l.Main, 1), Arrange(l.B, l.Main, 1));

        Assert.AreEqual(l.A, moved.Anchors.Single().ModuleId);
        Assert.IsTrue(moved.Anchors.Single().Pose.Position.IsCloseTo(Start.Position));
    }
}
