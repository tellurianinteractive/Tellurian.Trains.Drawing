using System.Reflection;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Placing the modules of a layout drawing: what is joined to what, and where everything stands afterwards.</summary>
[TestClass]
public sealed class LayoutPlanCommandsTests
{
    private static readonly Pose Start = new(new(2000, 3000), Angle.Zero);

    /// <summary>Three straights in a row from (2000, 3000), the first one the anchor.</summary>
    private static (LayoutDrawing Plan, int A, int B, int C) Row()
    {
        var plan = Empty();
        var (a, b, c) = (plan.Straight(), plan.Straight(), plan.Straight());
        return (plan.Do(Place(a, Start), Append(Right(a), b), Append(Right(b), c)), a, b, c);
    }

    private static void AssertAt(LayoutDrawing plan, int moduleId, double x, double y, double heading = 0)
    {
        var pose = plan.Placement().Find(moduleId)!.Pose;
        Assert.AreEqual(x, pose.Position.X, 1e-6, $"x of {moduleId}");
        Assert.AreEqual(y, pose.Position.Y, 1e-6, $"y of {moduleId}");
        Assert.AreEqual(0, (pose.Heading - new Angle(heading)).Signed.Degrees, 1e-6, $"heading of {moduleId}");
    }

    private static int[] Order(LayoutDrawing plan, int line = 0) => [.. plan.Layout.Lines.ElementAt(line).Entries.Select(e => e.ModuleId)];

    [TestMethod]
    public void ModulesAreJoinedInARow()
    {
        var (plan, a, b, c) = Row();

        CollectionAssert.AreEqual(new[] { a, b, c }, Order(plan));
        Assert.HasCount(1, plan.Layout.Lines);
        Assert.AreEqual(a, plan.Anchors.Single().ModuleId);
        AssertAt(plan, a, 2000, 3000);
        AssertAt(plan, b, 3000, 3000);
        AssertAt(plan, c, 4000, 3000);
    }

    [TestMethod]
    public void AStationIsExtendedFromAllItsEnds()
    {
        var plan = Empty();
        var (station, right, left, branch, more) = (plan.Junction(), plan.Straight(), plan.Straight(), plan.Straight(), plan.Straight());

        plan = plan.Do(Place(station, Start), Append(Right(station), right), Append(Left(station), left), Append(Branch(station), branch), Append(Right(branch), more));

        Assert.HasCount(2, plan.Layout.Lines);
        Assert.HasCount(1, plan.Layout.MainLines);
        Assert.AreEqual(station, plan.Anchors.Single().ModuleId, "the station stays the anchor");
        AssertAt(plan, station, 2000, 3000);
        AssertAt(plan, right, 3000, 3000);
        AssertAt(plan, left, 1000, 3000);
        AssertAt(plan, branch, 2500, 3200, 90);
        AssertAt(plan, more, 2500, 4200, 90);
        Assert.IsEmpty(plan.Placement().Problems);
    }

    [TestMethod]
    public void AModuleIsPlacedOnlyOnceAndOnlyWhenItHasADrawing()
    {
        var plan = Empty();
        var (a, b) = (plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, Start));
        var bare = plan.Layout.Place(new Module { Id = Guid.NewGuid(), Name = "Bare" }).Id;

        Assert.AreSame(plan, plan.Do(Place(a, Start)));
        Assert.AreSame(plan, plan.Do(Append(Right(a), a)));
        Assert.AreSame(plan, plan.Do(Place(bare, Start)));
        var joined = plan.Do(Append(Right(a), b));
        Assert.AreSame(joined, joined.Do(Append(Right(a), bare)));
    }

    [TestMethod]
    public void TakingOutAModuleClosesUp()
    {
        var (plan, a, b, c) = Row();

        plan = plan.Do(TakeOut(b));

        CollectionAssert.AreEqual(new[] { a, c }, Order(plan));
        AssertAt(plan, c, 3000, 3000);
        Assert.IsNotNull(plan.Layout.FindModule(b), "it stays in the collection");
    }

    [TestMethod]
    public void TakingOutTheAnchorLeavesTheRestStanding()
    {
        var (plan, a, b, c) = Row();

        plan = plan.Do(TakeOut(a));

        Assert.AreEqual(b, plan.Anchors.Single().ModuleId);
        AssertAt(plan, b, 3000, 3000);
        AssertAt(plan, c, 4000, 3000);
    }

    [TestMethod]
    public void TakingOutAJunctionLeavesItsArmsStandingAsGroups()
    {
        var plan = Empty();
        var (station, right, left, branch) = (plan.Junction(), plan.Straight(), plan.Straight(), plan.Straight());
        plan = plan.Do(Place(station, Start), Append(Right(station), right), Append(Left(station), left), Append(Branch(station), branch));

        plan = plan.Do(TakeOut(station));

        Assert.HasCount(3, plan.Layout.MainLines);
        Assert.HasCount(3, plan.Anchors);
        AssertAt(plan, right, 3000, 3000);
        AssertAt(plan, left, 1000, 3000);
        AssertAt(plan, branch, 2500, 3200, 90);
    }

    [TestMethod]
    public void TakingOutTheOnlyModuleLeavesNothing()
    {
        var plan = Empty();
        var a = plan.Straight();

        plan = plan.Do(Place(a, Start), TakeOut(a));

        Assert.IsEmpty(plan.Layout.Lines);
        Assert.IsEmpty(plan.Anchors);
    }

    [TestMethod]
    public void SplitGroupsStandWhereTheyWereAndCanBeJoinedAgain()
    {
        var (plan, a, b, c) = Row();

        plan = plan.Do(Split(Right(a)));
        Assert.HasCount(2, plan.Anchors);
        AssertAt(plan, b, 3000, 3000);

        plan = plan.Do(MoveGroup(b, new Vector(500, 700)));
        AssertAt(plan, a, 2000, 3000);
        AssertAt(plan, c, 4500, 3700);

        plan = plan.Do(LayoutPlanCommands.Join(Left(b), Right(a)));
        CollectionAssert.AreEqual(new[] { a, b, c }, Order(plan));
        Assert.HasCount(1, plan.Anchors);
        AssertAt(plan, a, 2000, 3000);
        AssertAt(plan, b, 3000, 3000);
    }

    [TestMethod]
    public void ALockedGroupIsNotMovedByJoining()
    {
        var (plan, a, b, _) = Row();
        plan = plan.Do(Split(Right(a)), MoveGroup(b, new Vector(0, 1000)), ChangeAnchor(b, x => x.IsLocked = true));

        var joined = plan.Do(LayoutPlanCommands.Join(Left(b), Right(a)));
        AssertAt(joined, b, 3000, 4000);
        AssertAt(joined, a, 2000, 4000);
        Assert.IsTrue(joined.Anchors.Single().IsLocked);

        var bothLocked = plan.Do(ChangeAnchor(a, x => x.IsLocked = true));
        Assert.AreSame(bothLocked, bothLocked.Do(LayoutPlanCommands.Join(Left(b), Right(a))));
        Assert.AreSame(bothLocked, bothLocked.Do(MoveGroup(a, new Vector(1, 1))));
    }

    [TestMethod]
    public void AModuleIsInsertedBetweenTwo()
    {
        var (plan, a, b, c) = Row();
        var plain = plan.EditedPlan();
        var d = plain.Straight(500);

        plan = plain.Do(Insert(Right(a), d));

        CollectionAssert.AreEqual(new[] { a, d, b, c }, Order(plan));
        AssertAt(plan, b, 3500, 3000);
    }

    [TestMethod]
    public void AFlippedModuleIsTurnedAroundAndTheOthersFollow()
    {
        var plan = Empty();
        var (a, curve, c) = (plan.Straight(), plan.Curve(), plan.Straight());
        plan = plan.Do(Place(a, Start), Append(Right(a), curve, ExitPlace.Left), Append(Right(curve), c));
        AssertAt(plan, c, 5000, 5000, 90);

        plan = plan.Do(Flip(curve));

        Assert.IsTrue(plan.Layout.FindEntry(curve)!.IsTurned);
        AssertAt(plan, a, 2000, 3000);
        AssertAt(plan, c, 5000, 1000, -90);
    }

    [TestMethod]
    public void AFlippedAnchorTurnsAgainstItsNeighbour()
    {
        var (plan, a, b, _) = Row();

        plan = plan.Do(Flip(a));

        AssertAt(plan, b, 3000, 3000);
        AssertAt(plan, a, 3000, 3000, 180);
        Assert.AreEqual(a, plan.Anchors.Single().ModuleId);
    }

    [TestMethod]
    public void ALoneModuleIsTurnedWhereItStands()
    {
        var plan = Empty();
        var a = plan.Straight();

        plan = plan.Do(Place(a, Start), Flip(a));

        AssertAt(plan, a, 3000, 3000, 180);
    }

    [TestMethod]
    public void AModuleChangesPlacesWithTheNext()
    {
        var (plan, a, b, c) = Row();

        CollectionAssert.AreEqual(new[] { a, c, b }, Order(plan.Do(MoveInLine(b, isForward: true))));
        var earlier = plan.Do(MoveInLine(b, isForward: false));
        CollectionAssert.AreEqual(new[] { b, a, c }, Order(earlier));
        AssertAt(earlier, a, 2000, 3000);
        Assert.AreSame(plan, plan.Do(MoveInLine(c, isForward: true)), "it is last");
    }

    [TestMethod]
    public void ALoopIsClosedAndOpenedAgain()
    {
        var plan = Empty();
        var curves = Enumerable.Range(0, 4).Select(_ => plan.Curve()).ToArray();
        plan = plan.Do(Place(curves[0], new(new(8000, 2000), Angle.Zero)));
        for (var i = 1; i < 4; i++) plan = plan.Do(Append(Right(curves[i - 1]), curves[i], ExitPlace.Left));

        plan = plan.Do(LayoutPlanCommands.Join(Right(curves[3]), Left(curves[0])));

        var placement = plan.Placement();
        Assert.IsTrue(placement.Closures.Single().IsWithin);
        Assert.IsEmpty(placement.Problems);

        // Opened elsewhere, the former closing joint is what joins the ends.
        var opened = plan.Do(Split(Right(curves[1])));
        Assert.HasCount(1, opened.Layout.Lines);
        Assert.IsEmpty(opened.Placement().Closures);
        AssertAt(opened, curves[0], 8000, 2000);
        AssertAt(opened, curves[2], 10000 - 2000, 6000, 180);

        var without = plan.Do(TakeOut(curves[2]));
        CollectionAssert.AreEquivalent(new[] { curves[0], curves[1], curves[3] }, without.Placement().Modules.Select(m => m.ModuleId).ToList());
    }

    [TestMethod]
    public void ThirdEndsCanOnlyBeBranchedFrom()
    {
        var plan = Empty();
        var (a, b) = (plan.Junction(), plan.Junction());
        plan = plan.Do(Place(a, Start));

        Assert.AreSame(plan, plan.Do(Append(Branch(a), b, new ExitPlace(ExitSide.Right, 2))));
    }

    [TestMethod]
    public void AGroupIsPlacedByAPointOfAnyModule()
    {
        var (plan, a, _, c) = Row();

        var moved = plan.Do(PlaceAt(c, AnchorReferencePoint.ExitCentre(ExitPlace.Right), new(10000, 5000)));
        AssertAt(moved, c, 9000, 5000);
        AssertAt(moved, a, 7000, 5000);

        var turned = moved.Do(TurnTo(c, AnchorReferencePoint.ExitCentre(ExitPlace.Right), Angle.Quarter));
        AssertAt(turned, c, 10000, 4000, 90);
        AssertAt(turned, a, 10000, 2000, 90);

        var anchored = turned.Do(SetAnchor(c));
        Assert.AreEqual(c, anchored.Anchors.Single().ModuleId);
        AssertAt(anchored, a, 10000, 2000, 90);
    }

    [TestMethod]
    public void DecisionsAreKeptWhileTheirModulesStayJoined()
    {
        var (plan, a, b, c) = Row();
        plan = plan.Do(ChangeEntry(b, e => e.LegAdjustment = 2), ChangeJoint(Right(a), j => j.NumberOfClamps = 3), ChangeJoint(Right(b), j => j.NumberOfClamps = 4));
        var name = "Main";
        plan.Layout.Lines.First().Name = name;

        plan = plan.Do(TakeOut(c));

        Assert.AreEqual(2, plan.Layout.FindEntry(b)!.LegAdjustment);
        Assert.AreEqual(3, plan.Layout.Joints.Single().NumberOfClamps);
        Assert.AreEqual(name, plan.Layout.Lines.Single().Name);
    }

    [TestMethod]
    public void CommandsDoNotChangeThePlanTheyStartFrom()
    {
        var (plan, _, b, c) = Row();
        var before = DrawingFileSerializer.Serialize(plan);

        plan.Do(Flip(b), TakeOut(c), MoveGroup(b, new Vector(1, 1)), ChangeAnchor(b, a => a.IsLocked = true));

        Assert.AreEqual(before, DrawingFileSerializer.Serialize(plan));
    }

    [TestMethod]
    public void AnEditedPlanHasEverythingOfThePlan()
    {
        var (plan, a, _, _) = Row();
        plan = plan.Do(ChangeJoint(Right(a), j => j.NumberOfClamps = 3));

        Assert.AreEqual(DrawingFileSerializer.Serialize(plan), DrawingFileSerializer.Serialize(plan.EditedPlan()));
        AssertCarried(plan, plan.EditedPlan());
        AssertCarried(plan.Layout, plan.EditedPlan().Layout);
    }

    /// <summary>Sets every property that can be set to something of its own first, so that one added to the shared model later isn't forgotten.</summary>
    private static void AssertCarried<T>(T original, T _) where T : class
    {
        var plan = original as LayoutDrawing ?? Empty();
        var target = original is LayoutDrawingContent ? plan.Layout : (object)plan;
        var properties = target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite && p.CanRead && p.GetIndexParameters().Length == 0).ToList();
        var values = new Dictionary<string, object>();
        foreach (var property in properties)
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            object? value = type == typeof(string) ? property.Name : type == typeof(bool) ? true : type == typeof(int) ? 42 : type == typeof(Guid) ? Guid.NewGuid()
                : property.GetValue(target) ?? (type.GetConstructor(Type.EmptyTypes) is not null ? Activator.CreateInstance(type) : null);
            if (value is null) continue;
            if (value is System.Collections.IList { IsFixedSize: false } list && type.GetGenericArguments() is [var item] && item.GetConstructor(Type.EmptyTypes) is not null) list.Add(Activator.CreateInstance(item));
            property.SetValue(target, value);
            values[property.Name] = value;
        }
        var edited = plan.EditedPlan();
        var copy = target is LayoutDrawing ? edited : (object)edited.Layout;
        foreach (var property in properties.Where(p => values.ContainsKey(p.Name)))
        {
            var (expected, actual) = (values[property.Name], property.GetValue(copy));
            Assert.IsNotNull(actual, property.Name);
            if (expected is System.Collections.ICollection items) Assert.HasCount(items.Count, ((System.Collections.IEnumerable)actual).Cast<object>(), property.Name);
            if (expected is string or bool or int or Guid) Assert.AreEqual(expected, actual, property.Name);
        }
    }
}
