using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>What is shown of the placed modules and what is found wrong with how they stand.</summary>
[TestClass]
public sealed class LayoutCheckTests
{
    private const double Aisle = 800;

    private static Pose At(double x, double y, double heading = 0) => new(new(x, y), new Angle(heading));

    private static LayoutFindingCode[] Codes(LayoutDrawing plan) => [.. LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Select(f => f.Code)];

    private static LayoutDrawing WithAisle(LayoutDrawing plan)
    {
        plan.Settings = plan.Settings with { MinimumClearance = Aisle };
        return plan;
    }

    [TestMethod]
    public void ModulesJoinedInTheOpenHaveNoFindings()
    {
        var plan = WithAisle(Empty());
        var (a, curve, b, c) = (plan.Straight(), plan.Curve(), plan.Straight(300), plan.Straight());

        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), curve), Append(Right(curve), b), Append(Right(b), c));

        Assert.IsEmpty(Codes(plan));
    }

    [TestMethod]
    public void AModuleOnAnotherIsFound()
    {
        var plan = Empty();
        var (a, b) = (plan.Straight(), plan.Straight());

        plan = plan.Do(Place(a, At(5000, 3000)), Place(b, At(5500, 3300)));

        var finding = LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Single();
        Assert.AreEqual(LayoutFindingCode.ModulesOverlap, finding.Code);
        Assert.AreEqual((a, b), (finding.ModuleId, finding.OtherModuleId!.Value));
        Assert.IsTrue(finding.IsError);
    }

    [TestMethod]
    [DataRow(1199, true, DisplayName = "799 mm between them")]
    [DataRow(1201, false, DisplayName = "801 mm between them")]
    public void ANarrowAisleIsMeasured(double distance, bool isNarrow)
    {
        var plan = WithAisle(Empty());
        var (a, b) = (plan.Straight(), plan.Straight());

        plan = plan.Do(Place(a, At(5000, 3000)), Place(b, At(5000, 3000 + distance)));

        var findings = LayoutCheck.Findings(plan, LayoutScene.Of(plan));
        Assert.HasCount(isNarrow ? 1 : 0, findings);
        if (!isNarrow) return;
        Assert.AreEqual(LayoutFindingCode.NarrowAisle, findings[0].Code);
        Assert.AreEqual(distance - ModuleWidth, findings[0].Value!.Value, Precision);
        Assert.IsFalse(findings[0].IsError);
    }

    [TestMethod]
    public void AnAisleIsNotMeasuredAcrossTheModuleInIt()
    {
        var plan = WithAisle(Empty());
        var (a, b, c) = (plan.Straight(), plan.Straight(), plan.Straight());

        plan = plan.Do(Place(a, At(5000, 3000)), Place(b, At(5000, 3400)), Place(c, At(5000, 3800)));

        var pairs = LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Select(f => (f.ModuleId!.Value, f.OtherModuleId!.Value)).ToList();
        CollectionAssert.AreEquivalent(new[] { (a, b), (b, c) }, pairs);
    }

    [TestMethod]
    public void NoAisleIsCheckedWhenSwitchedOff()
    {
        var plan = WithAisle(Empty());
        plan.Settings = plan.Settings with { IsClearanceChecked = false };
        var (a, b) = (plan.Straight(), plan.Straight());

        Assert.IsEmpty(Codes(plan.Do(Place(a, At(5000, 3000)), Place(b, At(5000, 3500)))));
    }

    [TestMethod]
    public void WhatIsInTheLocalityIsFound()
    {
        var plan = Empty();
        plan.Locality.Add(Obstacle.RoundPillar(new(5500, 3000), 300));
        plan.Locality.Add(new NoGoZone { Area = PathDrawing.Rectangle(new Point(10000, 5000), 1000, 1000, Angle.Zero), Reason = "Stairs" });
        plan.Locality.Add(new Door { Position = plan.Locality.PoseOnWall(new Point(15000, 0)), Width = 1000 });
        var (pillar, zone, door, wall, outside, free) = (plan.Straight(), plan.Straight(), plan.Straight(), plan.Straight(), plan.Straight(), plan.Straight());

        plan = plan.Do(Place(pillar, At(5000, 3000)), Place(zone, At(9500, 5000)), Place(door, At(14500, 500)), Place(wall, At(19500, 3000)), Place(outside, At(30000, 3000)), Place(free, At(2000, 8000)));

        var findings = LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Select(f => (f.Code, f.ModuleId!.Value)).ToList();
        CollectionAssert.AreEquivalent(
            new[]
            {
                (LayoutFindingCode.OnObstacle, pillar), (LayoutFindingCode.InNoGoZone, zone), (LayoutFindingCode.InDoorZone, door),
                (LayoutFindingCode.OutsideWalls, wall), (LayoutFindingCode.OutsideWalls, outside),
            },
            findings);
    }

    [TestMethod]
    public void AModuleAgainstAWallIsFine()
    {
        var plan = WithAisle(Empty());
        var a = plan.Straight();

        Assert.IsEmpty(Codes(plan.Do(Place(a, At(5000, ModuleWidth / 2)))));
    }

    [TestMethod]
    public void SpacesForOperatorsAreCheckedButAislesAreMeasuredBetweenTheModules()
    {
        var plan = WithAisle(Empty());
        var (a, b) = (plan.Straight(), plan.Straight());
        var space = new OperatorSpace { Area = PathDrawing.Rectangle(new Point(ModuleLength / 2, ModuleWidth / 2 + 300), ModuleLength, 600, Angle.Zero) };
        plan.Layout.FindModule(a)!.Module.Drawing.OperatorSpaces.Add(space);

        LayoutFinding? Find(double y) => LayoutCheck.Findings(plan, LayoutScene.Of(plan.Do(Place(a, At(5000, 3000)), Place(b, At(5000, y))))).SingleOrDefault();

        Assert.AreEqual(LayoutFindingCode.OperatorSpaceOnModule, Find(3700)!.Code);
        Assert.IsNull(Find(4500), "the modules are 1100 mm apart, though the operator space is only 500 mm from the other module");
        var narrow = Find(4100)!;
        Assert.AreEqual(LayoutFindingCode.NarrowAisle, narrow.Code);
        Assert.AreEqual(700, narrow.Value!.Value, Precision);

        plan.Layout.FindModule(b)!.Module.Drawing.OperatorSpaces.Add(space);
        var facing = plan.Do(Place(a, At(5000, 3000)), Place(b, At(6000, 4400, 180)));
        Assert.AreEqual(LayoutFindingCode.OperatorSpacesOverlap, LayoutCheck.Findings(facing, LayoutScene.Of(facing)).Single().Code);

        var toWall = plan.Do(Place(a, At(5000, 9600)));
        Assert.AreEqual(LayoutFindingCode.OperatorSpaceOutsideWalls, LayoutCheck.Findings(toWall, LayoutScene.Of(toWall)).Single().Code);
    }

    [TestMethod]
    public void EndsThatDoNotFitAndHeightStepsAreFound()
    {
        var plan = Empty();
        var (a, b, c) = (plan.Straight(), plan.Straight(isDouble: true), plan.Straight());

        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), b), Append(Left(a), c), ChangeEntry(c, e => e.LegAdjustment = 5));

        CollectionAssert.AreEquivalent(new[] { LayoutFindingCode.JointDoesNotFit, LayoutFindingCode.HeightStep }, Codes(plan));
        var misfit = LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Single(f => f.Code == LayoutFindingCode.JointDoesNotFit);
        Assert.IsTrue(misfit.IsAboutFit);
        CollectionAssert.AreEquivalent(new[] { Right(a), Left(b) }, new[] { misfit.Exit, misfit.OtherExit }, "both ends, so that their end profiles can be told");
    }

    [TestMethod]
    public void ShortModulesJoinedToEachOtherHaveTooFewLegs()
    {
        var plan = Empty();
        var (a, b, c, d) = (plan.Straight(), plan.Straight(300), plan.Straight(300), plan.Straight());

        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), b), Append(Right(b), c), Append(Right(c), d));

        var finding = LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Single();
        Assert.AreEqual(LayoutFindingCode.TooFewLegs, finding.Code);
        Assert.AreEqual((b, c), (finding.ModuleId, finding.OtherModuleId!.Value));
        Assert.IsFalse(finding.IsError);
    }

    [TestMethod]
    public void ModulesWithLegsGivenHoldUpTheirNeighbours()
    {
        var plan = Empty();
        var (a, b, c) = (plan.Straight(), plan.Straight(300), plan.Straight(300));
        plan.Layout.FindModule(c)!.Module.Drawing.NumberOfLegs = 2;

        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), b), Append(Right(b), c));

        Assert.IsEmpty(Codes(plan));
    }

    [TestMethod]
    public void AGapWhereALoopClosesIsFound()
    {
        var plan = Empty();
        var curves = new[] { plan.Curve(), plan.Curve(), plan.Curve(), plan.Curve(85) };
        plan = plan.Do(Place(curves[0], At(8000, 2000)));
        for (var i = 1; i < curves.Length; i++) plan = plan.Do(Append(Right(curves[i - 1]), curves[i], ExitPlace.Left));

        plan = plan.Do(LayoutPlanCommands.Join(Right(curves[3]), Left(curves[0])));

        var gap = LayoutCheck.Findings(plan, LayoutScene.Of(plan)).Single(f => f.Code == LayoutFindingCode.ClosureGap);
        Assert.AreEqual(5, gap.Angle!.Value, Precision * ModuleLength);
        Assert.IsGreaterThan(100, gap.Value!.Value);
        Assert.AreEqual(JointMarker.Incompatible, LayoutScene.Of(plan).FindJoint(Left(curves[0]))!.Marker, "the end profiles fit, but the ends don't meet");
    }

    [TestMethod]
    public void TheSceneHasTheFreeEndsAndWhereToGoOn()
    {
        var plan = Empty();
        var (a, b, c) = (plan.Junction(), plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), b));

        var scene = LayoutScene.Of(plan);

        CollectionAssert.AreEquivalent(new[] { Left(a), Branch(a), Right(b) }, scene.FreeEnds.Select(e => e.Exit).ToList());
        Assert.AreEqual(Right(b), scene.NextEnd(b)!.Exit);
        Assert.AreEqual(a, scene.ModuleAt(new(5500, 3000))!.Id);
        Assert.IsNull(scene.ModuleAt(new(5500, 3500)));
        Assert.IsNull(scene.Find(c));
        Assert.AreEqual(JointMarker.Fits, scene.FindJoint(Left(b))!.Check.Marker);
    }

    [TestMethod]
    public void AMovedGroupMeetsAnEndOfAnother()
    {
        var plan = Empty();
        var (a, b) = (plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, At(5000, 3000)), Place(b, At(8000, 6000, 10)));
        var scene = LayoutScene.Of(plan);
        var group = scene.Find(b)!.Group;

        var snap = scene.Snap(group, new(-1950, -2950), 100);

        Assert.AreEqual((Left(b), Right(a)), (snap!.Moving, snap.Stationary));
        var pose = snap.Movement.Apply(scene.Find(b)!.Placement.Apply(Pose.Origin));
        Assert.IsTrue(pose.Position.IsCloseTo(new(6000, 3000)));
        Assert.AreEqual(0, pose.Heading.Signed.Degrees, Precision);
        Assert.IsNull(scene.Snap(group, new(-1800, -2950), 100), "too far");

        var across = LayoutScene.Of(plan.Do(TurnGroup(b, Angle.Quarter, new(8000, 6000))));
        Assert.IsNull(across.Snap(group, new(-1950, -2950), 100), "it faces the other way");
    }

    [TestMethod]
    public void TheSceneAgreesWithTheSharedModel()
    {
        var plan = Empty();
        var (a, b, c, d, e) = (plan.Junction(), plan.Straight(isDouble: true), plan.Curve(), plan.Straight(), plan.Curve(30));
        plan.Layout.FindModule(d)!.Module.Drawing.Exits.First().EndProfile = null;
        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), b), Append(Right(b), c), Append(Left(a), d), Append(Branch(a), e), ChangeEntry(b, x => x.LegAdjustment = 3),
            ChangeJoint(Right(a), j => j.NumberOfClamps = 3), LayoutPlanCommands.Join(Right(c), Right(e)));

        var scene = LayoutScene.Of(plan);

        var expected = plan.Placement();
        Assert.HasCount(5, scene.Joints);
        static string Text(JointCheck j) => $"{j.First}-{j.Second} {j.Marker} {j.HeightStep:F3} {j.IsClosing} {j.JoinMethod} {j.NumberOfClamps}";
        CollectionAssert.AreEquivalent(expected.Joints.Select(Text).ToList(), scene.Joints.Select(j => Text(j.Check)).ToList());
        Assert.AreEqual(expected.Closures.Single().Gap.Distance, scene.Joints.Single(j => j.Closure is not null).Closure!.Gap.Distance, Precision * ModuleLength);
        foreach (var module in scene.Modules) Assert.IsTrue(expected.Find(module.Id)!.Placement.IsCloseTo(module.Placement));
        Assert.HasCount(expected.Modules.Count, scene.Modules);
    }

    [TestMethod]
    public void AModuleWhoseEndIsGoneIsTakenOutOfTheLayout()
    {
        var plan = Empty();
        var (a, b) = (plan.Straight(), plan.Straight());
        plan = plan.Do(Place(a, At(5000, 3000)), Append(Right(a), b)).With(p => p.Layout.FindModule(b)!.Module.Drawing.Exits.Clear());
        var placed = LayoutScene.Of(plan).Find(a)!.Placement;

        Assert.IsTrue(FreeUnplaced(plan));

        Assert.IsFalse(LayoutJoints.Of(plan.Layout).Members.Contains(b), "not in a line");
        Assert.IsNotNull(plan.Layout.FindModule(b), "but still a module of the layout drawing, not in the layout");
        Assert.IsTrue(LayoutScene.Of(plan).Find(a)!.Placement.IsCloseTo(placed), "the others stay where they are");
        Assert.IsEmpty(Codes(plan));
        Assert.IsFalse(FreeUnplaced(plan));
    }

    [TestMethod]
    public void AllModulesOfALargeLayoutAreChecked()
    {
        const int Rows = 8, Length = 15;
        var plan = WithAisle(Empty());
        plan.Locality.Outline = PathDrawing.Rectangle(50000, 50000, Transform.Identity);
        for (var row = 0; row < Rows; row++)
        {
            var ids = Enumerable.Range(0, Length).Select(_ => plan.Straight()).ToArray();
            plan = plan.Do(Place(ids[0], At(5000, 5000 + 1000 * row)));
            for (var i = 1; i < Length; i++) plan = plan.Do(Append(Right(ids[i - 1]), ids[i], ExitPlace.Left));
        }

        var scene = LayoutScene.Of(plan);

        Assert.HasCount(Rows * Length, scene.Modules);
        var narrow = LayoutCheck.Findings(plan, scene);
        Assert.IsTrue(narrow.All(f => f.Code == LayoutFindingCode.NarrowAisle));
        Assert.IsTrue(Enumerable.Range(1, (Rows - 1) * Length).All(id => narrow.Any(f => f.ModuleId == id)), "every module but those in the last row has a row too near above it");
    }
}
