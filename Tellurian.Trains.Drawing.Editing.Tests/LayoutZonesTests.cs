using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>The zones of a layout drawing for one meeting: reserved areas and public areas.</summary>
[TestClass]
public sealed class LayoutZonesTests
{
    private static PathDrawing Area(double x, double y, double width = 3000, double depth = 2000) => PathDrawing.Rectangle(new Point(x, y), width, depth, Angle.Zero);

    private static LayoutFindingCode[] Codes(LayoutDrawing plan) => [.. LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Select(f => f.Code)];

    [TestMethod]
    public void ZonesAreAddedAndChangedByKind()
    {
        var plan = Empty().Do(ZoneCommands.Add(ZoneKind.Reserved, Area(5000, 5000), "N scale"), ZoneCommands.Add(ZoneKind.Public, Area(12000, 5000)));
        var reserved = new ZoneReference(ZoneKind.Reserved, 1);

        Assert.AreEqual("N scale", plan.ReservedAreas.Single().Label);
        Assert.HasCount(1, plan.PublicAreas);

        plan = plan.Do(ZoneCommands.SetLabel(reserved, "  Sales  "), ZoneCommands.SetArea(reserved, Area(6000, 5000)));
        Assert.AreEqual("Sales", plan.FindZone(reserved)!.Label);
        Assert.AreEqual(new Point(6000, 5000), plan.FindZone(reserved)!.Area.ToPath().Bounds.Center);

        plan = plan.Do(ZoneCommands.SetKind(reserved, ZoneKind.Public));
        Assert.IsEmpty(plan.ReservedAreas);
        Assert.AreEqual("Sales", plan.PublicAreas.Single(a => a.Id == 2).Label, "the next id among the public areas");

        plan = plan.Do(ZoneCommands.Remove(new(ZoneKind.Public, 2)));
        Assert.HasCount(1, plan.PublicAreas);
    }

    [TestMethod]
    public void TheSmallestZoneAtAPointIsFound()
    {
        var plan = Empty().Do(ZoneCommands.Add(ZoneKind.Public, Area(10000, 5000, 10000, 8000)), ZoneCommands.Add(ZoneKind.Reserved, Area(10000, 5000)));

        Assert.AreEqual(new ZoneReference(ZoneKind.Reserved, 1), plan.ZoneAt(new(10500, 5000))!.Reference);
        Assert.AreEqual(new ZoneReference(ZoneKind.Public, 1), plan.ZoneAt(new(6000, 5000))!.Reference);
        Assert.IsNull(plan.ZoneAt(new(1000, 500)));
    }

    [TestMethod]
    public void AModuleInAReservedAreaIsAnErrorAndInAPublicAreaAWarning()
    {
        var plan = Empty();
        var (a, b, c) = (plan.Straight(), plan.Straight(), plan.Straight());
        plan = plan.Do(ZoneCommands.Add(ZoneKind.Reserved, Area(5000, 5000)), ZoneCommands.Add(ZoneKind.Public, Area(12000, 5000)),
            Place(a, new Pose(new(4500, 5000), Angle.Zero)), Place(b, new Pose(new(11500, 5000), Angle.Zero)), Place(c, new Pose(new(5000, 8500), Angle.Zero)));

        var findings = LayoutCheck.Findings(plan, LayoutScene.Of(plan));

        var reserved = findings.Single(f => f.Code == LayoutFindingCode.InReservedArea);
        Assert.AreEqual((a, 1), (reserved.ModuleId!.Value, reserved.Item!.Value));
        Assert.IsTrue(reserved.IsError);
        var visitors = findings.Single(f => f.Code == LayoutFindingCode.InPublicArea);
        Assert.AreEqual(b, visitors.ModuleId);
        Assert.IsFalse(visitors.IsError);
        Assert.HasCount(2, findings);
        CollectionAssert.AreEquivalent(new[] { a }, LayoutCheck.Misplaced(findings).ToArray());
    }

    [TestMethod]
    public void AClickInAZoneWhereNoModuleStandsChoosesIt()
    {
        var plan = Empty();
        var a = plan.Straight();
        plan = plan.Do(ZoneCommands.Add(ZoneKind.Reserved, Area(5000, 5000)), Place(a, new Pose(new(4500, 5000), Angle.Zero)));
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(5000, 5700), 10);
        Assert.AreEqual(new ZoneReference(ZoneKind.Reserved, 1), pointer.Zone);
        Assert.IsNull(pointer.ModuleId);

        pointer.Down(plan, scene, new(5000, 5000), 10);
        Assert.AreEqual(a, pointer.ModuleId, "the module standing in it comes first");
        Assert.IsNull(pointer.Zone);

        pointer.SelectZone(new(ZoneKind.Reserved, 1));
        pointer.Refresh(plan.Do(ZoneCommands.Remove(new(ZoneKind.Reserved, 1))), scene);
        Assert.IsNull(pointer.Zone, "a zone that isn't there any more is let go");
    }

    [TestMethod]
    public void AZoneIsDraggedToAnotherPlace()
    {
        var plan = Empty().Do(ZoneCommands.Add(ZoneKind.Public, Area(5000, 5000)));
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();
        var zone = new ZoneReference(ZoneKind.Public, 1);

        pointer.Down(plan, scene, new(5000, 5000), 10);
        Assert.IsFalse(pointer.Move(plan, scene, new(5005, 5000), 10), "not moved within the tolerance");
        Assert.IsTrue(pointer.Move(plan, scene, new(6000, 4500), 10));
        Assert.AreEqual(zone, pointer.MovingZone);
        Assert.AreEqual(new Vector(1000, -500), pointer.ZoneOffset);

        plan = plan.Do(pointer.Up()!);

        Assert.AreEqual(new Point(6000, 4500), plan.FindZone(zone)!.Area.ToPath().Bounds.Center);
        Assert.IsTrue(plan.FindZone(zone)!.Area.TryGetRectangle(out _, out var width, out var depth, out _), "still a rectangle, so that its measures can be typed");
        Assert.AreEqual((3000, 2000), (Math.Round(width, 6), Math.Round(depth, 6)));
        Assert.AreEqual(zone, pointer.Zone, "still chosen");
        Assert.IsNull(pointer.MovingZone);

        pointer.Down(plan, scene, new(6000, 4500), 10);
        Assert.IsNull(pointer.Up(), "a click moves nothing");
    }

    [TestMethod]
    public void ACornerOfTheChosenZoneIsChosenAndDragged()
    {
        var plan = Empty().Do(ZoneCommands.Add(ZoneKind.Public, PathDrawing.Polyline([new(4000, 4000), new(7000, 4000), new(5000, 6000)], isClosed: true)));
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();
        var zone = new ZoneReference(ZoneKind.Public, 1);

        pointer.Down(plan, scene, new(5100, 5000), 100);
        pointer.Up();
        Assert.AreEqual(zone, pointer.Zone);
        Assert.IsNull(pointer.ZoneCorner);

        // Just outside the zone, but near its corner; the corner doesn't jump to the pointer.
        pointer.Down(plan, scene, new(7050, 4000), 100);
        Assert.AreEqual(zone, pointer.Zone);
        Assert.AreEqual(1, pointer.ZoneCorner);
        Assert.IsTrue(pointer.Move(plan, scene, new(8050, 4500), 100));
        Assert.IsTrue(new Point(8000, 4500).IsCloseTo(PathCorners.From(pointer.MovingZoneArea!).Corners[1]));

        plan = plan.Do(pointer.Up()!);
        pointer.Refresh(plan, scene);
        var corners = PathCorners.From(plan.FindZone(zone)!.Area).Corners;
        Assert.IsTrue(new Point(4000, 4000).IsCloseTo(corners[0]) && new Point(8000, 4500).IsCloseTo(corners[1]) && new Point(5000, 6000).IsCloseTo(corners[2]), "only that corner is moved");
        Assert.AreEqual(1, pointer.ZoneCorner, "still chosen");
        Assert.IsNull(pointer.MovingZoneArea);

        pointer.Down(plan, scene, new(8000, 4500), 100);
        Assert.IsNull(pointer.Up(), "a click moves nothing");

        pointer.SelectZoneCorner(2);
        pointer.Refresh(plan.Do(ZoneCommands.SetArea(zone, PathDrawing.Circle(new(5000, 5000), 1000))), scene);
        Assert.IsNull(pointer.ZoneCorner, "a corner that isn't there any more is let go");
        pointer.SelectZoneCorner(0);
        pointer.SelectZone(null);
        Assert.IsNull(pointer.ZoneCorner);
    }

    [TestMethod]
    public void ACornerOfAZoneNotChosenIsNotGrabbed()
    {
        var plan = Empty().Do(ZoneCommands.Add(ZoneKind.Public, Area(5000, 5000)));
        var pointer = new LayoutPointer();

        pointer.Down(plan, LayoutScene.Of(plan), new(3510, 4010), 100);

        Assert.IsNotNull(pointer.Zone);
        Assert.IsNull(pointer.ZoneCorner);
    }

    [TestMethod]
    public void AnEditedPlanHasCopiesOfTheReservedAreas()
    {
        var plan = Empty().Do(ZoneCommands.Add(ZoneKind.Reserved, Area(5000, 5000), "N scale"));

        var edited = plan.EditedPlan();
        edited.ReservedAreas[0].Label = "Changed";

        Assert.AreEqual("N scale", plan.ReservedAreas[0].Label);
    }
}
