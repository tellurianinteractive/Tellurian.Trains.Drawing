using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Joining real modules, imported from CAD files, whose end plates have no end profiles yet.</summary>
[TestClass]
public sealed class LayoutEndsTests
{
    private static LayoutDrawing Read()
    {
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ImportedModules.layoutdrawing.json")));
        plan.Layout.CompleteEnds();
        return plan;
    }

    private static int Id(LayoutDrawing plan, string name) => plan.Layout.Modules.Single(m => m.Module.Name == name).Id;

    [TestMethod]
    public void EveryEndPlateWithTracksIsAnEnd()
    {
        var plan = Read();

        var station = LayoutJoints.Of(plan.Layout).Exits(Id(plan, "Charlottendal"));

        CollectionAssert.AreEquivalent(new[] { "Left 1", "Left 2", "Right 1", "Right 2" }, station.Select(e => e.Place.ToString()).ToList());
        var exits = plan.Layout.FindModule(Id(plan, "Charlottendal"))!.Module.Drawing.Exits;
        Assert.AreEqual(0, ExitPlace.Right.In(plan.Layout.FindModule(Id(plan, "Charlottendal"))!.Module.Drawing)!.Pose.Heading.Signed.Degrees, 1e-6, "the main line comes first");
        Assert.HasCount(4, exits.Select(e => e.Label).Distinct());
        Assert.HasCount(2, LayoutJoints.Of(plan.Layout).Exits(Id(plan, "LGV1")), "those that are there are kept");
        CollectionAssert.AreEquivalent(new[] { "Left 1", "Right 1" }, LayoutJoints.Of(plan.Layout).Exits(Id(plan, "LGV Hemmakurva1")).Select(e => e.Place.ToString()).ToList());
    }

    [TestMethod]
    public void AModuleIsJoinedAtEveryEndOfTheStation()
    {
        var plan = Read();
        var (station, line) = (Id(plan, "Charlottendal"), Id(plan, "LGV1"));
        plan = plan.Do(PlaceCentred(station, new(20000, 5000)));

        var joined = plan.Do(Arrange(line, plan.Layout.Lines.Single().Id, 1));
        Assert.HasCount(1, joined.Anchors);
        Assert.AreEqual(Right(station), LayoutAttachments.Of(joined).Find(line)!.To);
        Assert.AreEqual(JointMarker.TracksAligned, LayoutScene.Of(joined).Joints.Single().Marker);
        foreach (var end in LayoutJoints.Of(plan.Layout).Exits(station))
        {
            var at = joined.Do(Attach(line, end));
            Assert.AreEqual(end, LayoutAttachments.Of(at).Find(line)!.To, $"{end}");
            var scene = LayoutScene.Of(at);
            Assert.HasCount(2, scene.Modules);
            Assert.IsTrue(scene.Joints.Single().Pose.Position.IsCloseTo(scene.Joints.Single().Other.Position));
            Assert.IsTrue(at.Placement().Problems.All(p => p.Code == LineProblemCode.JointTracksDoNotAlign), "that the tracks don't line up at a side line is only marked");
        }
    }

    [TestMethod]
    public void TheEndsAddedAreNotPartOfTheModuleItself()
    {
        var plan = Read();

        var file = plan.Layout.FileOf(plan.Layout.FindModule(Id(plan, "Charlottendal"))!);
        Assert.IsEmpty(file.Module.Drawing.Exits);
        Assert.HasCount(2, plan.Layout.FileOf(plan.Layout.FindModule(Id(plan, "LGV1"))!).Module.Drawing.Exits);

        plan.Layout.Update(plan.Layout.FindModule(Id(plan, "Charlottendal"))!, file);
        Assert.HasCount(4, LayoutJoints.Of(plan.Layout).Exits(Id(plan, "Charlottendal")));
        Assert.IsEmpty(file.Module.Drawing.Exits, "the file isn't changed");
        plan.Layout.CompleteEnds();
        Assert.HasCount(4, LayoutJoints.Of(plan.Layout).Exits(Id(plan, "Charlottendal")), "once is enough");
    }

    [TestMethod]
    public void TheReasonIsToldWhenAModuleCannotBePutSomewhere()
    {
        var plan = Empty();
        var (a, b, junction, other, bare) = (plan.Straight(), plan.Straight(), plan.Junction(), plan.Junction(), plan.Straight());
        plan.Layout.FindModule(bare)!.Module.Drawing.Exits.Clear();
        var single = plan.Straight();
        plan.Layout.FindModule(single)!.Module.Drawing.Exits.RemoveAt(0);
        plan = plan.Do(Place(junction, Pose.Origin), Append(Left(junction), a), Append(Right(junction), b), Append(Branch(junction), other));

        Assert.AreEqual(new(PlacingObstacle.NoEnds, bare), PlacingProblem.Of(plan, bare, a));
        Assert.AreEqual(new(PlacingObstacle.NoEnds, bare), PlacingProblem.Of(plan, single, bare));
        Assert.AreEqual(new(PlacingObstacle.OneEnd, single), PlacingProblem.Of(plan, single, a, junction));
        Assert.AreEqual(new(PlacingObstacle.NoFreeEnd, junction), PlacingProblem.Of(plan, single, junction));
        Assert.AreEqual(new(PlacingObstacle.OwnBranch, junction), PlacingProblem.Of(plan, junction, other));
    }
}
