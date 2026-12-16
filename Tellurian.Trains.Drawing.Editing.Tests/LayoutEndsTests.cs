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

    // Three tracks are drawn to one of the station's side ends. With the end of one marked, the double track that is left fits.
    [TestMethod]
    public void ATrackEndThatIsNotJoinedDoesNotCount()
    {
        var plan = Read();
        var (station, line) = (Id(plan, "Charlottendal"), Id(plan, "LGV1"));
        var end = ExitReference.To(station, new(ExitSide.Left, 2));
        var drawing = plan.Layout.FindModule(station)!.Module.Drawing;
        var plate = drawing.EndPlate(end.Place.In(drawing)!.PlateId!.Value)!;
        var outermost = drawing.TrackElements.SelectMany(t => t.ConnectionPoints().Select(p => (Track: t, p.Position)))
            .Where(t => Math.Abs((t.Position - plate.Pose.Position).Dot(plate.Pose.Forward)) < 0.5 && Math.Abs((t.Position - plate.Pose.Position).Dot(plate.Pose.Left)) < plate.Width / 2)
            .MaxBy(t => (t.Position - plate.Pose.Position).Dot(plate.Pose.Left));
        plan = plan.Do(PlaceCentred(station, new(20000, 5000)), StartBranch(line, end));
        Assert.AreEqual(JointMarker.TracksNotAligned, LayoutScene.Of(plan).Joints.Single().Marker);

        var marked = plan.With(p => p.Layout.FindModule(station)!.Module.Drawing.TrackElements.Single(t => t.Id == outermost.Track.Id).IsFutureExtension = true);

        Assert.AreEqual(JointMarker.TracksAligned, LayoutScene.Of(marked).Joints.Single().Marker);
        var markedDrawing = marked.Layout.FindModule(station)!.Module.Drawing;
        var mark = ModuleGeometry.EndsNotJoined(markedDrawing, ModuleGeometry.AvailablePlates(markedDrawing, marked.Layout.FindEndProfile)).Single();
        Assert.IsTrue(mark.Position.IsCloseTo(outermost.Position, 0.5), "only the end at the end plate is marked");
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
    [TestMethod]
    public void TheModuleEditorShowsTheSameLettersAsTheLayout()
    {
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ImportedModules.layoutdrawing.json")));
        var module = plan.Layout.Modules.Single(m => m.Module.Name == "Charlottendal").Module;
        var before = module.Drawing.Exits.Count;

        var shown = module.WithAllEnds().Drawing;
        Assert.AreEqual(before, module.Drawing.Exits.Count, "the module itself isn't changed");
        plan.Layout.CompleteEnds();
        CollectionAssert.AreEqual(
            module.Drawing.Exits.Select(e => (e.PlateId, e.Label)).ToList(),
            shown.Exits.Select(e => (e.PlateId, e.Label)).ToList());
        Assert.IsTrue(shown.Exits.All(e => e.Label.Length > 0));
    }
    [TestMethod]
    public void AModuleIsInTheLayoutOrNotNeverInBetween()
    {
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Grimslöv H0.layoutdrawing.json")));
        plan.Layout.CompleteEnds();
        LayoutPlanCommands.FreeUnplaced(plan);
        // A module saved in a line of its own, without an anchor, as older versions could leave it.
        var alone = plan.Layout.Modules.First(m => !plan.Layout.Lines.Any(l => l.Entries.Any(e => e.ModuleId == m.Id))).Id;
        plan.Layout.Add(new Line { Entries = [new() { ModuleId = alone }] });
        var before = LayoutScene.Of(plan).Modules.ToDictionary(m => m.Id, m => m.Placement);
        Assert.IsTrue(LayoutJoints.Of(plan.Layout).Members.Contains(alone) && !before.ContainsKey(alone), "saved in a line of its own, without an anchor");

        Assert.IsTrue(LayoutPlanCommands.FreeUnplaced(plan));

        var scene = LayoutScene.Of(plan);
        Assert.IsFalse(plan.Layout.Lines.Any(l => l.Entries.Any(e => e.ModuleId == alone)), "among the modules not in the layout");
        Assert.IsTrue(scene.Connections.Members.All(m => scene.Find(m) is not null), "every module in a line is placed");
        foreach (var module in scene.Modules) Assert.IsTrue(before[module.Id].IsCloseTo(module.Placement), "the others stay where they are");
    }
}
