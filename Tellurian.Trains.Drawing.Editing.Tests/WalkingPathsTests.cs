using Tellurian.Trains.Drawing.Editing.LocalityDrawings;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Drawing.Editing.Snapping;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>The walking paths of a layout drawing (HP-18): their width, the warning for a narrow one, what they snap to, and choosing them.</summary>
[TestClass]
public sealed class WalkingPathsTests
{
    private const double Clearance = 800;

    private static readonly PathDrawing Along = PathDrawing.Polyline([new(1000, 1000), new(3000, 1000)]);

    private static LayoutDrawing WithClearance(LayoutDrawing plan, double? clearance = Clearance)
    {
        plan.Settings = plan.Settings with { MinimumClearance = clearance };
        return plan;
    }

    private static Pose At(double x, double y) => new(new(x, y), Angle.Zero);

    [TestMethod]
    public void APathIsAsWideAsTheMinimumClearance()
    {
        var plan = WithClearance(Empty()).Do(WalkingPathCommands.Add(Along));

        Assert.AreEqual(Clearance, plan.WidthOf(plan.WalkingPaths.Single()), TestTolerance.Precision);
    }

    [TestMethod]
    public void APathWithoutAWidthOfItsOwnFollowsTheClearance()
    {
        var plan = WithClearance(Empty()).Do(WalkingPathCommands.Add(Along));

        plan = WithClearance(plan, 1200);

        Assert.AreEqual(1200, plan.WidthOf(plan.WalkingPaths.Single()), TestTolerance.Precision);
    }

    [TestMethod]
    public void TheClearanceIsTheLocalitysWhenTheLayoutDrawingHasNone()
    {
        var plan = Empty();
        plan.Locality.MinimumAisleWidth = 900;

        Assert.AreEqual(900, plan.DefaultWalkingPathWidth, TestTolerance.Precision);
    }

    [TestMethod]
    public void WithoutAnyClearanceAPathHasTheModelsDefaultWidth()
    {
        Assert.AreEqual(LayoutDrawingSettings.DefaultWalkingPathWidth, Empty().DefaultWalkingPathWidth, TestTolerance.Precision);
    }

    [TestMethod]
    public void AWidthOfItsOwnStaysWhenTheClearanceIsChanged()
    {
        var plan = WithClearance(Empty()).Do(WalkingPathCommands.Add(Along));
        var id = plan.WalkingPaths.Single().Id;

        plan = WithClearance(plan.Do(WalkingPathCommands.SetWidth(id, 1500)), 1000);

        Assert.AreEqual(1500, plan.WidthOf(plan.WalkingPaths.Single()), TestTolerance.Precision);
        plan = plan.Do(WalkingPathCommands.SetWidth(id, null));
        Assert.AreEqual(1000, plan.WidthOf(plan.WalkingPaths.Single()), TestTolerance.Precision);
    }

    [TestMethod]
    public void WidthsTypedInCentimetresIntoTheMetreFieldsAreMadeWhatWasMeant()
    {
        var plan = WithClearance(Empty(), 80_000).Do(WalkingPathCommands.Add(Along)).Do(WalkingPathCommands.Add(Along));
        var (wide, right) = (plan.WalkingPaths[0].Id, plan.WalkingPaths[1].Id);
        plan = plan.Do(WalkingPathCommands.SetWidth(wide, 70_000)).Do(WalkingPathCommands.SetWidth(right, 1_500));

        var fixedPlan = plan.WithWidthsTypedAsCentimetres();

        Assert.AreEqual(800, fixedPlan.Settings.MinimumClearance!.Value, TestTolerance.Precision);
        Assert.AreEqual(800, fixedPlan.Settings.WalkingPathWidth, TestTolerance.Precision, "the file tells the width that paths without one have");
        Assert.AreEqual(700, fixedPlan.FindWalkingPath(wide)!.Width!.Value, TestTolerance.Precision);
        Assert.AreEqual(1_500, fixedPlan.FindWalkingPath(right)!.Width!.Value, TestTolerance.Precision, "less than 2 m was typed in metres");
        Assert.AreSame(fixedPlan, fixedPlan.WithWidthsTypedAsCentimetres(), "nothing more to change");
    }

    [TestMethod]
    public void ALocalityAisleWidthTypedInCentimetresIsMadeWhatWasMeant()
    {
        var plan = WithClearance(Empty(), null);
        plan.Locality = plan.Locality.With(l => l.MinimumAisleWidth = 90_000);

        var fixedPlan = plan.WithWidthsTypedAsCentimetres();

        Assert.AreEqual(900, fixedPlan.Locality.MinimumAisleWidth!.Value, TestTolerance.Precision);
        Assert.AreEqual(900, fixedPlan.Clearance!.Value, TestTolerance.Precision);
        Assert.AreEqual(90_000, plan.Locality.MinimumAisleWidth!.Value, TestTolerance.Precision, "the plan itself isn't changed");
        var right = plan.Locality.With(l => l.MinimumAisleWidth = 1_200);
        Assert.AreSame(right, right.WithAisleWidthTypedAsCentimetres(), "less than 2 m was typed in metres");
    }

    [TestMethod]
    public void TheFileTellsTheWidthOfPathsWithoutOne()
    {
        var plan = WithClearance(Empty());

        var told = plan.WithDefaultWalkingPathWidth();

        Assert.AreEqual(Clearance, told.Settings.WalkingPathWidth, TestTolerance.Precision);
        Assert.AreSame(told, told.WithDefaultWalkingPathWidth(), "nothing to change");
        Assert.AreEqual(LayoutDrawingSettings.DefaultWalkingPathWidth, plan.Settings.WalkingPathWidth, TestTolerance.Precision, "the plan itself isn't changed");
    }

    [TestMethod]
    [DataRow(600, true, DisplayName = "narrower than the clearance")]
    [DataRow(800, false, DisplayName = "as wide as the clearance")]
    [DataRow(1000, false, DisplayName = "wider than the clearance")]
    public void APathNarrowerThanTheClearanceIsAWarning(double width, bool isWarned)
    {
        var plan = WithClearance(Empty()).Do(WalkingPathCommands.Add(Along));
        var id = plan.WalkingPaths.Single().Id;

        plan = plan.Do(WalkingPathCommands.SetWidth(id, width));

        var findings = LayoutCheck.Findings(plan, LayoutScene.Of(plan));
        Assert.HasCount(isWarned ? 1 : 0, findings);
        if (!isWarned) return;
        var finding = findings.Single();
        Assert.AreEqual(LayoutFindingCode.NarrowWalkingPath, finding.Code);
        Assert.AreEqual(id, finding.WalkingPathId);
        Assert.IsNull(finding.ModuleId);
        Assert.AreEqual(width, finding.Value!.Value, TestTolerance.Precision);
        Assert.IsFalse(finding.IsError);
    }

    [TestMethod]
    public void APathIsNotWarnedWithoutAnyClearance()
    {
        var plan = Empty().Do(WalkingPathCommands.Add(Along));

        plan = plan.Do(WalkingPathCommands.SetWidth(plan.WalkingPaths.Single().Id, 300));

        Assert.IsEmpty(plan.WalkingPathFindings());
    }

    [TestMethod]
    public void APathIsAddedLabelledAndRemoved()
    {
        var plan = Empty().Do(WalkingPathCommands.Add(Along), WalkingPathCommands.Add(PathDrawing.Polyline([new(2000, 1000), new(2000, 4000)])));
        var (first, second) = (plan.WalkingPaths[0].Id, plan.WalkingPaths[1].Id);

        plan = plan.Do(WalkingPathCommands.SetLabel(second, "  Drivers  "), WalkingPathCommands.Remove(first));

        Assert.AreEqual("Drivers", plan.WalkingPaths.Single().Label);
        Assert.AreEqual(second, plan.WalkingPaths.Single().Id);
    }

    [TestMethod]
    public void APathWithoutLengthIsNotAdded()
    {
        var plan = Empty();

        Assert.AreSame(plan, WalkingPathCommands.Add(PathDrawing.Polyline([new(1000, 1000), new(1000, 1000)])).Apply(plan));
    }

    [TestMethod]
    public void AChangeToAPathThatIsGoneChangesNothing()
    {
        var plan = Empty();

        Assert.AreSame(plan, WalkingPathCommands.SetWidth(7, 500).Apply(plan));
    }

    [TestMethod]
    public void APathSnapsWithItsSideAlongTheEdgeOfAModule()
    {
        var plan = WithClearance(Empty());
        var a = plan.Straight();
        plan = plan.Do(Place(a, At(5000, 3000)));
        var snap = Snapping(plan);

        // The module is 400 mm wide, so its upper edge is at 3200; half a path of 800 mm further out is 3600.
        var along = snap.Snap(new(5500, 3620), 50);
        var corner = snap.Snap(new(4610, 3590), 50);

        Assert.AreEqual(SnapKind.Edge, along.Kind);
        Assert.AreEqual(3600, along.Point.Y, TestTolerance.Precision);
        Assert.AreEqual(SnapKind.Point, corner.Kind);
        Assert.IsTrue(corner.Point.IsCloseTo(new(4600, 3600), TestTolerance.Precision), $"{corner.Point}");
    }

    [TestMethod]
    public void APathSnapsToAnotherPathSoThatTheyAreJoined()
    {
        var plan = Empty().Do(WalkingPathCommands.Add(Along));
        var snap = Snapping(plan);

        var onIt = snap.Snap(new(2000, 1030), 50);
        var atItsEnd = snap.Snap(new(3020, 1010), 50);

        Assert.AreEqual(SnapKind.Edge, onIt.Kind);
        Assert.IsTrue(onIt.Point.IsCloseTo(new(2000, 1000), TestTolerance.Precision), $"{onIt.Point}");
        Assert.AreEqual(SnapKind.Point, atItsEnd.Kind);
        Assert.IsTrue(atItsEnd.Point.IsCloseTo(new(3000, 1000), TestTolerance.Precision), $"{atItsEnd.Point}");
    }

    [TestMethod]
    public void APathIsChosenByAClickOnIt()
    {
        var plan = WithClearance(Empty()).Do(WalkingPathCommands.Add(Along));
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(2000, 1300), 20);
        Assert.AreEqual(plan.WalkingPaths.Single().Id, pointer.WalkingPathId, "within its width");
        Assert.IsNull(pointer.Up());

        pointer.Down(plan, scene, new(2000, 1500), 20);
        Assert.IsNull(pointer.WalkingPathId, "outside its width");
    }

    [TestMethod]
    public void AModuleThatAPathPassesUnderIsChosenByAClickOnIt()
    {
        var plan = WithClearance(Empty());
        var a = plan.Straight();
        plan = plan.Do(Place(a, At(1500, 900)), WalkingPathCommands.Add(Along));
        var scene = LayoutScene.Of(plan);
        var pointer = new LayoutPointer();

        pointer.Down(plan, scene, new(2000, 1080), 20);
        Assert.AreEqual(a, pointer.ModuleId);
        Assert.IsNull(pointer.WalkingPathId);

        pointer.Down(plan, scene, new(2000, 1005), 20);
        Assert.AreEqual(plan.WalkingPaths.Single().Id, pointer.WalkingPathId, "on its centre line");
        Assert.IsNull(pointer.ModuleId);
    }

    [TestMethod]
    public void AChosenPathThatIsRemovedIsNoLongerChosen()
    {
        var plan = Empty().Do(WalkingPathCommands.Add(Along));
        var pointer = new LayoutPointer();
        pointer.SelectWalkingPath(plan.WalkingPaths.Single().Id);

        plan = plan.Do(WalkingPathCommands.Remove(plan.WalkingPaths.Single().Id));
        pointer.Refresh(plan, LayoutScene.Of(plan));

        Assert.IsNull(pointer.WalkingPathId);
    }

    private static SnapEngine Snapping(LayoutDrawing plan)
    {
        var snap = new SnapEngine();
        snap.AddRange(plan.WalkingPathSnapTargets(LayoutScene.Of(plan), plan.DefaultWalkingPathWidth));
        return snap;
    }
}
