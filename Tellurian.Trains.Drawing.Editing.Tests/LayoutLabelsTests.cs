using System.Diagnostics;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Floating module labels (HP-9), on the layout drawing of an actual meeting.</summary>
[TestClass]
public sealed class LayoutLabelsTests
{
    private static LayoutDrawing Grimslöv()
    {
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Grimslöv H0.layoutdrawing.json")));
        plan.Layout.CompleteEnds();
        LayoutPlanCommands.FreeUnplaced(plan);
        return plan;
    }

    private static int Id(LayoutDrawing plan, string name) => plan.Layout.Modules.Single(m => m.Module.Name == name).Id;

    [TestMethod]
    public void ANameThatCantBeReadOnItsModuleFloats()
    {
        var plan = Grimslöv();
        var scene = LayoutScene.Of(plan);
        var narrow = scene.Modules.Single(m => m.Placed.Module.Name == "Duckunder bro");
        Assert.IsNotNull(scene.LabelOf(narrow.Id), "135 mm wide: its name doesn't fit on it.");
        var curve = scene.Modules.First(m => m.Placed.Module.Name == "Kurva 11");
        Assert.IsNull(scene.LabelOf(curve.Id), "Its name is written on it.");
    }

    [TestMethod]
    public void LabelsArePlacedWhereTheyCoverNothing()
    {
        var plan = Grimslöv();
        var stopwatch = Stopwatch.StartNew();
        var scene = LayoutScene.Of(plan);
        stopwatch.Stop();
        Assert.IsNotEmpty(scene.Labels);
        var free = scene.Labels.Where(l => !l.Overlaps).ToList();
        Assert.IsGreaterThan(scene.Labels.Count / 2, free.Count, "Most labels find a free place.");
        foreach (var label in free)
        {
            Assert.IsFalse(scene.Modules.Any(m => m.Outline is { } outline && LayoutLabels.Overlaps(label.Box, outline)), $"The label of {label.Text.Title} covers a module.");
            Assert.IsFalse(free.Any(other => other != label && other.Box.Intersects(label.Box)), $"The label of {label.Text.Title} covers another.");
        }
        Assert.IsLessThan(5000, stopwatch.ElapsedMilliseconds, "The scene is worked out after every change.");
    }

    [TestMethod]
    public void TheChoiceOfHowTheNameIsWrittenIsFollowed()
    {
        var plan = Grimslöv();
        var narrow = Id(plan, "Duckunder bro");
        var curve = Id(plan, "Kurva 11");
        plan = LayoutPlanCommands.SetLabelPlacement(narrow, ModuleLabelPlacement.OnModule).Apply(plan);
        // Kurva 11 has room for its name; the planner can still choose a floating label for it.
        plan = LayoutPlanCommands.SetLabelPlacement(curve, ModuleLabelPlacement.Floating).Apply(plan);
        var scene = LayoutScene.Of(plan);
        Assert.IsNull(scene.LabelOf(narrow));
        Assert.IsNotNull(scene.LabelOf(curve));
    }

    [TestMethod]
    public void ADraggedLabelStaysWhereItIsPutAndFollowsItsModule()
    {
        var plan = Grimslöv();
        var scene = LayoutScene.Of(plan);
        var label = scene.Labels.First(l => !l.IsPlacedByHand);
        var pointer = new LayoutPointer();
        var from = label.Box.Center;
        var to = from + new Vector(1000, 500);

        pointer.Down(plan, scene, from, 10);
        Assert.AreEqual(label.ModuleId, pointer.ModuleId, "Pressing a label chooses its module.");
        Assert.IsTrue(pointer.Move(plan, scene, to, 10));
        Assert.AreEqual(label.ModuleId, pointer.MovingLabel);
        var before = plan;
        plan = pointer.Up()!.Apply(plan);
        Assert.IsNull(before.Layout.FindModule(label.ModuleId)!.LabelPosition, "The plan before, kept for undo, is as it was.");

        var moved = LayoutScene.Of(plan).LabelOf(label.ModuleId)!;
        Assert.IsTrue(moved.IsPlacedByHand);
        Assert.IsTrue(moved.Box.Center.IsCloseTo(to, 0.01));
        var module = LayoutScene.Of(plan).Find(label.ModuleId)!;
        Assert.IsTrue(module.Placement.Apply(plan.Layout.FindModule(label.ModuleId)!.LabelPosition!.Value).IsCloseTo(to, 0.01), "Kept in the module's coordinates.");

        plan = LayoutPlanCommands.SetLabelPlacement(label.ModuleId, ModuleLabelPlacement.Automatic).Apply(plan);
        Assert.IsFalse(LayoutScene.Of(plan).LabelOf(label.ModuleId)!.IsPlacedByHand, "Choosing again places it anew.");
    }

    [TestMethod]
    public void TheFrameHoldsBothLines()
    {
        var (width, height) = LayoutLabels.Extent(new("Tellby", "SFjä 7900"), 100);
        Assert.AreEqual(6 * 0.6 * 100 + 2 * 30, width, 0.01);
        Assert.AreEqual(100 + 25 + 60 + 2 * 30, height, 0.01);
    }
}
