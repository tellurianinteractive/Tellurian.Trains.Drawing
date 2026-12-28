using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Several modules chosen, taken out, moved and turned around together (HP-6).</summary>
[TestClass]
public sealed class ModuleSequenceTests
{
    private static readonly Pose Start = new(new(2000, 3000), Angle.Zero);

    /// <summary>A line of straights.</summary>
    private static (LayoutDrawing Plan, int[] Ids) Row(int count)
    {
        var plan = Empty();
        var ids = Enumerable.Range(0, count).Select(_ => plan.Straight()).ToArray();
        return (Joined(plan, ids), ids);
    }

    private static LayoutDrawing Joined(LayoutDrawing plan, params int[] ids)
    {
        plan = plan.Do(Place(ids[0], Start));
        for (var i = 1; i < ids.Length; i++) plan = plan.Do(Append(Right(ids[i - 1]), ids[i], ExitPlace.Left));
        return plan;
    }

    private static string Lists(LayoutDrawing plan) =>
        string.Join(" | ", plan.Layout.Lines.OrderBy(l => l.IsBranch).Select(l => string.Join(' ', l.Entries.Select(e => e.ModuleId))));

    private static string Expected(params int[][] lines) => string.Join(" | ", lines.Select(l => string.Join(' ', l)));

    private static Transform PlacementOf(LayoutDrawing plan, int id) => LayoutScene.Of(plan).Find(id)!.Placement;

    private static void AssertSound(LayoutDrawing plan)
    {
        Assert.IsEmpty(plan.Placement().Problems);
        Assert.HasCount(plan.Layout.MainLines.Count(), plan.Anchors);
        Assert.AreEqual(plan.Layout.Lines.Sum(l => l.Entries.Count), LayoutScene.Of(plan).Modules.Count);
    }

    [TestMethod]
    public void OnlyModulesThatFollowEachOtherAreASequence()
    {
        var (plan, ids) = Row(4);

        var sequence = ModuleSequence.Of(plan.Layout, [ids[2], ids[1]])!;
        Assert.AreEqual(1, sequence.Index);
        CollectionAssert.AreEqual(new[] { ids[1], ids[2] }, sequence.ModuleIds.ToArray());
        Assert.IsNull(ModuleSequence.Of(plan.Layout, [ids[0], ids[2]]));
        Assert.IsNull(ModuleSequence.Of(plan.Layout, []));
        Assert.IsNull(ModuleSequence.Of(plan.Layout, [plan.Straight()]), "not placed");
        var parted = plan.Do(Split(Right(ids[1])));
        Assert.IsNull(ModuleSequence.Of(parted.Layout, [ids[1], ids[2]]), "in different lines");
    }

    [TestMethod]
    public void EveryPlaceOfASequenceInItsLineCanBeMade()
    {
        var (plan, ids) = Row(5);
        var line = plan.Layout.Lines.Single().Id;
        for (var first = 0; first < 4; first++)
            for (var index = 0; index <= ids.Length; index++)
            {
                int[] moved = [ids[first], ids[first + 1]];
                var arranged = plan.Do(Arrange(moved, line, index));

                var expected = ids.Take(index).Except(moved).Concat(moved).Concat(ids.Skip(index).Except(moved)).ToArray();
                Assert.AreEqual(Expected(expected), Lists(arranged), $"{first} to {index}");
                Assert.IsTrue(arranged.Layout.Lines.Single().Entries.All(e => !e.IsTurned));
                AssertSound(arranged);
            }
    }

    [TestMethod]
    public void ASequenceChangesPlacesWithItsNeighbour()
    {
        var (plan, ids) = Row(4);
        int[] middle = [ids[1], ids[2]];

        Assert.AreEqual(Expected([ids[1], ids[2], ids[0], ids[3]]), Lists(plan.Do(MoveInLine(middle, isForward: false))));
        Assert.AreEqual(Expected([ids[0], ids[3], ids[1], ids[2]]), Lists(plan.Do(MoveInLine(middle, isForward: true))));
        Assert.AreSame(plan, plan.Do(MoveInLine([ids[2], ids[3]], isForward: true)), "it is last");
        Assert.AreSame(plan, plan.Do(MoveInLine([ids[0], ids[2]], isForward: true)), "not a sequence");
    }

    [TestMethod]
    public void ASequenceIsTurnedAroundAsOnePiece()
    {
        var plan = Empty();
        var (a, b, curve, d) = (plan.Straight(), plan.Straight(500), plan.Curve(), plan.Straight());
        plan = Joined(plan, a, b, curve, d).Do(ChangeJoint(Right(b), j => j.NumberOfClamps = 3));
        var inside = PlacementOf(plan, b).Inverse().Apply(PlacementOf(plan, curve).Apply(Point.Origin));

        var turned = plan.Do(Flip([b, curve]));

        Assert.AreEqual(Expected([a, curve, b, d]), Lists(turned));
        CollectionAssert.AreEqual(new[] { false, true, true, false }, turned.Layout.Lines.Single().Entries.Select(e => e.IsTurned).ToArray());
        Assert.IsTrue(PlacementOf(turned, a).IsCloseTo(PlacementOf(plan, a)), "the rest before it stands");
        Assert.IsTrue(inside.IsCloseTo(PlacementOf(turned, b).Inverse().Apply(PlacementOf(turned, curve).Apply(Point.Origin))), "one piece");
        Assert.AreEqual(3, turned.Layout.FindJoint(Right(b), Left(curve))!.NumberOfClamps, "the joint inside is kept");
        AssertSound(turned);
        var back = turned.Do(Flip([b, curve]));
        Assert.AreEqual(Lists(plan), Lists(back));
        Assert.IsTrue(PlacementOf(back, d).IsCloseTo(PlacementOf(plan, d)));
    }

    [TestMethod]
    public void ASequenceFirstOrLastInItsLineIsTurned()
    {
        var (plan, ids) = Row(4);

        var first = plan.Do(Flip([ids[0], ids[1]]));
        Assert.AreEqual(Expected([ids[1], ids[0], ids[2], ids[3]]), Lists(first));
        Assert.IsTrue(PlacementOf(first, ids[3]).IsCloseTo(PlacementOf(plan, ids[3])), "the anchor turns, the rest stands");
        AssertSound(first);

        var last = plan.Do(Flip([ids[2], ids[3]]));
        Assert.AreEqual(Expected([ids[0], ids[1], ids[3], ids[2]]), Lists(last));
        Assert.IsTrue(PlacementOf(last, ids[0]).IsCloseTo(PlacementOf(plan, ids[0])));
        AssertSound(last);
    }

    [TestMethod]
    public void AWholeLineIsTurnedWhereItStands()
    {
        var (plan, ids) = Row(3);

        var turned = plan.Do(Flip(ids));

        Assert.IsTrue(LayoutScene.Of(turned).Bounds.Center.IsCloseTo(LayoutScene.Of(plan).Bounds.Center));
        Assert.IsTrue(PlacementOf(turned, ids[0]).Apply(Point.Origin).IsCloseTo(new(5000, 3000)));
        AssertSound(turned);
    }

    [TestMethod]
    public void BranchesFollowASequence()
    {
        var plan = Empty();
        var (a, station, b, c, x) = (plan.Straight(), plan.Junction(), plan.Straight(), plan.Straight(), plan.Straight());
        plan = Joined(plan, a, station, b, c).Do(Append(Branch(station), x));

        foreach (var changed in new[] { plan.Do(Flip([station, b])), plan.Do(MoveInLine([station, b], isForward: true)), plan.Do(MoveInLine([station, b], isForward: false)) })
        {
            Assert.IsNotNull(LayoutJoints.Of(changed.Layout).At(Branch(station)));
            Assert.AreEqual(2, changed.Layout.Lines.Count);
            AssertSound(changed);
        }
        Assert.AreEqual(Expected([a, b, station, c], [x]), Lists(plan.Do(Flip([station, b]))));
        var branch = plan.Layout.Lines.Single(l => l.IsBranch).Id;
        Assert.AreSame(plan, plan.Do(Arrange([station, b], branch, 1)), "not into their own branch");
        Assert.AreEqual(Expected([a, station], [x, b, c]), Lists(plan.Do(Arrange([b, c], branch, 1))));
    }

    [TestMethod]
    public void ASequenceStartsABranchOrALine()
    {
        var plan = Empty();
        var (station, b, c, d) = (plan.Junction(), plan.Straight(), plan.Straight(), plan.Straight());
        plan = Joined(plan, station, b, c, d);

        var branch = plan.Do(StartBranch([c, d], Branch(station)));
        Assert.AreEqual(Expected([station, b], [c, d]), Lists(branch));
        AssertSound(branch);

        var line = plan.Do(StartLine([b, c], new(10000, 8000)));
        Assert.HasCount(2, line.Layout.MainLines);
        Assert.AreEqual(Expected([station, d], [b, c]), Lists(line));
        Assert.IsTrue(new Point(10000, 8000).IsCloseTo(Point.Lerp(PlacementOf(line, b).Apply(Point.Origin), PlacementOf(line, c).Apply(new Point(ModuleLength, 0)), 0.5)));
        AssertSound(line);

        var back = line.Do(Arrange([b, c], line.Layout.LineOf(station)!.Id, 1));
        Assert.AreEqual(Expected([station, b, c, d]), Lists(back), "a whole line is put in another");
        AssertSound(back);
    }

    [TestMethod]
    public void ModulesAnywhereAreTakenOutTogether()
    {
        var (plan, ids) = Row(5);

        var without = plan.Do(TakeOut([ids[0], ids[2], ids[3]]));

        Assert.AreEqual(Expected([ids[1], ids[4]]), Lists(without));
        Assert.HasCount(5, without.Layout.Modules);
        Assert.IsTrue(PlacementOf(without, ids[1]).IsCloseTo(PlacementOf(plan, ids[1])));
        AssertSound(without);
        Assert.IsEmpty(plan.Do(TakeOut(ids)).Layout.Lines);
    }

    [TestMethod]
    public void ModulesAreChosenOneByOneAndAsARange()
    {
        var (plan, ids) = Row(5);
        var pointer = new LayoutPointer();
        pointer.SelectModule(ids[3]);
        Assert.AreEqual(ids[3], pointer.ModuleId);

        pointer.SelectModulesTo(plan, ids[1]);
        CollectionAssert.AreEqual(new[] { ids[1], ids[2], ids[3] }, pointer.ModuleIds.ToArray());
        Assert.IsNull(pointer.ModuleId, "several");
        pointer.SelectModulesTo(plan, ids[4]);
        CollectionAssert.AreEqual(new[] { ids[3], ids[4] }, pointer.ModuleIds.ToArray(), "from the same module");

        pointer.ToggleModule(plan, ids[0]);
        pointer.ToggleModule(plan, ids[3]);
        CollectionAssert.AreEqual(new[] { ids[4], ids[0] }, pointer.ModuleIds.ToArray());
        pointer.ToggleModule(plan, plan.Straight());
        Assert.HasCount(2, pointer.ModuleIds, "only placed modules");

        var without = plan.Do(TakeOut(ids[0]));
        pointer.Refresh(without, LayoutScene.Of(without));
        Assert.AreEqual(ids[4], pointer.ModuleId);
    }

    [TestMethod]
    public void AClickWithAKeyChoosesSeveralInTheDrawing()
    {
        var (plan, ids) = Row(3);
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();
        Point In(int i) => new(2000 + i * ModuleLength + 300, 2900);
        pointer.Down(plan, scene, In(0), 50);
        pointer.Up();

        pointer.DownForSeveral(plan, scene, In(2), isRange: true);
        CollectionAssert.AreEqual(ids, pointer.ModuleIds.ToArray());
        Assert.IsFalse(pointer.Move(plan, scene, In(2) + new Vector(500, 0), 50), "nothing is dragged");
        pointer.DownForSeveral(plan, scene, In(1), isRange: false);
        CollectionAssert.AreEqual(new[] { ids[0], ids[2] }, pointer.ModuleIds.ToArray());
        pointer.DownForSeveral(plan, scene, new(15000, 9000), isRange: false);
        Assert.HasCount(2, pointer.ModuleIds, "beside the modules nothing changes");
        pointer.Down(plan, scene, In(1), 50);
        Assert.AreEqual(ids[1], pointer.ModuleId);
    }
}
