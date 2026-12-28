using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.ModuleGrouping;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Modules in a group are moved and turned around as one piece (HP-25).</summary>
[TestClass]
public sealed class ModuleGroupTests
{
    private static readonly Pose Start = new(new(2000, 3000), Angle.Zero);

    /// <summary>A line of six straights, of which number 1 to 3 are a group.</summary>
    private static (LayoutDrawing Plan, int[] Ids, int Line) Grouped()
    {
        var plan = Empty();
        var ids = Enumerable.Range(0, 6).Select(_ => plan.Straight()).ToArray();
        plan = plan.Do(Place(ids[0], Start));
        for (var i = 1; i < ids.Length; i++) plan = plan.Do(Append(Right(ids[i - 1]), ids[i], ExitPlace.Left));
        return (plan.Do(Group([ids[3], ids[1], ids[2]], " Station ")), ids, plan.Layout.Lines.Single().Id);
    }

    private static void AssertOrder(LayoutDrawing plan, int[] ids, string expected) =>
        Assert.AreEqual(expected, string.Concat(plan.Layout.Lines.First(l => !l.IsBranch).Entries.Select(e => Array.IndexOf(ids, e.ModuleId))));

    private static void AssertGroup(LayoutDrawing plan, int[] ids, string expected) =>
        Assert.AreEqual(expected, string.Concat(plan.Layout.ModuleGroups.Single().ModuleIds.Select(m => Array.IndexOf(ids, m))));

    [TestMethod]
    public void ModulesThatFollowEachOtherAreGrouped()
    {
        var (plan, ids, _) = Grouped();

        Assert.AreEqual("Station", plan.Layout.ModuleGroups.Single().Name);
        AssertGroup(plan, ids, "123");
        Assert.AreSame(plan, plan.Do(Group([ids[3], ids[4]], "Other")), "a module is in one group");
        Assert.AreSame(plan, plan.Do(Group([ids[0], ids[4]], "Other")), "not a sequence");
        Assert.AreSame(plan, plan.Do(Group([ids[4]], "Other")), "only one");
        Assert.AreSame(plan, plan.Do(Group([ids[4], ids[5]], " ")), "no name");
        var id = plan.Layout.ModuleGroups.Single().Id;
        Assert.AreEqual("New", plan.Do(Rename(id, "New")).Layout.ModuleGroups.Single().Name);
        Assert.AreEqual("Station", plan.Layout.ModuleGroups.Single().Name, "the plan before isn't changed");
        Assert.IsEmpty(plan.Do(Ungroup(id)).Layout.ModuleGroups);
    }

    [TestMethod]
    public void AMovedMemberBringsItsGroup()
    {
        var (plan, ids, line) = Grouped();

        AssertOrder(plan.Do(MoveInLine(ids[2], isForward: true)), ids, "041235");
        AssertOrder(plan.Do(MoveInLine(ids[2], isForward: false)), ids, "123045");
        var last = plan.Do(Arrange(ids[3], line, 6));
        AssertOrder(last, ids, "045123");
        AssertGroup(last, ids, "123");
        Assert.AreSame(plan, plan.Do(Arrange(ids[1], line, 3)), "not into itself");
        var own = plan.Do(StartLine(ids[1], new(10000, 8000)));
        Assert.HasCount(2, own.Layout.MainLines);
        AssertGroup(own, ids, "123");
    }

    [TestMethod]
    public void AFlippedMemberTurnsItsGroupAsOnePiece()
    {
        var (plan, ids, _) = Grouped();

        var turned = plan.Do(Flip(ids[1]));

        AssertOrder(turned, ids, "032145");
        AssertGroup(turned, ids, "321");
        CollectionAssert.AreEqual(new[] { false, true, true, true, false, false }, turned.Layout.Lines.Single().Entries.Select(e => e.IsTurned).ToArray());
    }

    [TestMethod]
    public void OthersPassAGroup()
    {
        var (plan, ids, line) = Grouped();

        AssertOrder(plan.Do(MoveInLine(ids[0], isForward: true)), ids, "123045");
        AssertOrder(plan.Do(MoveInLine(ids[4], isForward: false)), ids, "041235");
        var two = plan.Do(Group([ids[4], ids[5]], "Other"));
        AssertOrder(two.Do(MoveInLine(ids[5], isForward: false)), ids, "045123");
        AssertOrder(two.Do(Arrange(ids[4], line, 0)), ids, "450123");
        AssertOrder(two.Do(Arrange(ids[4], line, 0), Arrange(ids[4], line, 4)), ids, "012345");
        var put = two.Do(Arrange(ids[2], line, 5));
        AssertOrder(put, ids, "045123");
        Assert.HasCount(2, put.Layout.ModuleGroups);
    }

    [TestMethod]
    public void AModulePutBetweenTwoMembersJoinsTheGroup()
    {
        var (plan, ids, line) = Grouped();

        var put = plan.Do(Arrange(ids[5], line, 2));
        AssertOrder(put, ids, "015234");
        AssertGroup(put, ids, "1523");
        AssertGroup(plan.Do(Arrange(ids[5], line, 1)), ids, "123");
        AssertGroup(plan.Do(Arrange(ids[5], line, 4)), ids, "123");
        plan = plan.Do(TakeOut(ids[5]));
        AssertGroup(plan.Do(Insert(Right(ids[1]), ids[5])), ids, "1523");
    }

    [TestMethod]
    public void AGroupShrinksAndIsDissolved()
    {
        var (plan, ids, _) = Grouped();

        var without = plan.Do(TakeOut(ids[2]));
        AssertGroup(without, ids, "13");
        AssertOrder(without, ids, "01345");
        Assert.IsEmpty(without.Do(TakeOut(ids[1])).Layout.ModuleGroups, "one module is no group");
        AssertGroup(plan.Do(Split(Right(ids[1]))), ids, "23");
        Assert.IsEmpty(plan.Do(TakeOut(ids)).Layout.ModuleGroups);
    }

    [TestMethod]
    public void GroupsInAFileChangedElsewhereAreRestored()
    {
        var (plan, ids, _) = Grouped();
        Assert.IsFalse(Restore(plan.Layout));
        var entries = plan.Layout.Lines.Single().Entries;
        (entries[3], entries[5]) = (entries[5], entries[3]);

        Assert.IsTrue(Restore(plan.Layout));

        AssertGroup(plan, ids, "12");
    }

    [TestMethod]
    public void AGroupIsWrittenInTheFile()
    {
        var (plan, ids, _) = Grouped();

        var read = DrawingFileSerializer.DeserializeLayoutDrawing(DrawingFileSerializer.Serialize(plan));

        AssertGroup(read, ids, "123");
    }

    [TestMethod]
    public void TheNameOfAGroupIsBesideItAndChoosesIt()
    {
        var (plan, ids, _) = Grouped();
        var scene = LayoutScene.Of(plan);
        var group = scene.ModuleGroups.Single();
        Assert.HasCount(3, group.Modules);
        Assert.AreEqual("Station", group.Label.Text.Title);
        Assert.IsFalse(group.Label.Overlaps);
        Assert.IsFalse(scene.Modules.Any(m => LayoutLabels.Overlaps(group.Label.Box, m.Outline!)));

        var pointer = new LayoutPointer();
        pointer.Down(plan, scene, group.Label.Box.Center, 10);
        CollectionAssert.AreEqual(new[] { ids[1], ids[2], ids[3] }, pointer.ModuleIds.ToArray());
        pointer.ShowsModuleGroups = false;
        pointer.Down(plan, scene, group.Label.Box.Center, 10);
        Assert.IsEmpty(pointer.ModuleIds);
    }
}
