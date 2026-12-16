using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Drawing.Editing.Snapping;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// End plates moved along their lines and made wider or narrower in the module editor (spec MD-22), on a 1000 mm straight
/// module: the sides follow the plate's corners, and the ends on the plate keep their place on the tracks.
/// </summary>
[TestClass]
public sealed class EndPlateChangeTests
{
    private const string Profile = TestCatalogue.FremoSingleTrack;

    private static readonly AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = Profile };
    private static readonly AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = Profile };

    private static Catalogue Catalogue => TestCatalogue.Instance;

    private static ModuleFileContent Straight()
    {
        var module = ModuleAutoDraw.Create(new() { Name = "Straight", Standard = "FREMO/H0-RE", Straight = 1000, Exits = [West, East] }, Catalogue).Module!;
        return ModuleFileContent.Create(module, Catalogue.FindEndProfile);
    }

    private static ModuleEndPlate Plate(ModuleFileContent content) => content.Module.Drawing.EndPlates[0];

    private static double Area(ModuleFileContent content) => Math.Abs(ModuleJoints.Outline(content)!.Tessellate().SignedArea);

    /// <summary>Every side starts and ends at a corner of the plates it goes between.</summary>
    private static void AssertSidesMeetCorners(ModuleDrawing drawing)
    {
        for (var i = 0; i < drawing.Sides.Count; i++)
        {
            var side = drawing.Sides[i];
            var corners = ModuleOutline.Corners(drawing, i);
            if (side.FromPlate is { } from) Assert.IsTrue(IsCorner(drawing.EndPlate(from)!, corners[0]), "The side starts at a corner of its plate.");
            if (side.ToPlate is { } to) Assert.IsTrue(IsCorner(drawing.EndPlate(to)!, corners[^1]), "The side ends at a corner of its plate.");
        }
    }

    private static bool IsCorner(ModuleEndPlate plate, Point point) =>
        point.DistanceTo(plate.LeftCorner) < Precision || point.DistanceTo(plate.RightCorner) < Precision;

    [TestMethod]
    public void MovedPlateKeepsItsWidthAndItsEndsOnTheTracks()
    {
        var content = Straight();
        var plate = Plate(content);
        var exit = content.Module.Drawing.ExitsOn(plate.Id).Single();

        content = ModuleOutline.MoveEndPlates([ModuleItem.OfPlate(plate.Id)], plate.Pose.Left * 100).Apply(content);

        var moved = Plate(content);
        Assert.AreEqual(plate.Width, moved.Width, Precision);
        Assert.AreEqual(0, (plate.Pose.Position + plate.Pose.Left * 100).DistanceTo(moved.Pose.Position), Precision);
        var movedExit = content.Module.Drawing.ExitsOn(plate.Id).Single();
        Assert.AreEqual(0, exit.Pose.Position.DistanceTo(movedExit.Pose.Position), Precision, "The end stays where the tracks reach the plate.");
        Assert.AreEqual(exit.PlateOffset - 100, movedExit.PlateOffset, Precision);
        AssertSidesMeetCorners(content.Module.Drawing);
        Assert.AreEqual(Area(content), Math.Abs(content.Module.Drawing.Sections.Single().Outline.ToPath().Tessellate().SignedArea), 1e-6, "The section is cut again.");
    }

    [TestMethod]
    public void PlateMovesOnlyAlongItself()
    {
        var content = Straight();
        var plate = Plate(content);

        content = ModuleOutline.MoveEndPlates([ModuleItem.OfPlate(plate.Id)], plate.Pose.Forward * 50 + plate.Pose.Left * 20).Apply(content);

        Assert.AreEqual(0, (plate.Pose.Position + plate.Pose.Left * 20).DistanceTo(Plate(content).Pose.Position), Precision);
    }

    [TestMethod]
    public void DraggedCornerMakesThePlateWiderOnThatSideOnly()
    {
        var content = Straight();
        var plate = Plate(content);

        content = new ModuleScene().Move([ModuleItem.OfPlateCorner(plate.Id, 1)], plate.Pose.Left * 100).Apply(content);

        var changed = Plate(content);
        Assert.AreEqual(plate.Width + 100, changed.Width, Precision);
        Assert.AreEqual(0, plate.LeftCorner.DistanceTo(changed.LeftCorner), Precision);
        Assert.AreEqual(0, (plate.RightCorner + plate.Pose.Left * 100).DistanceTo(changed.RightCorner), Precision);
        AssertSidesMeetCorners(content.Module.Drawing);
    }

    [TestMethod]
    public void WidthIsChangedAroundTheMiddle()
    {
        var content = Straight();
        var plate = Plate(content);

        content = ModuleOutline.SetEndPlateWidth(plate.Id, 600).Apply(content);

        Assert.AreEqual(600, Plate(content).Width, Precision);
        Assert.AreEqual(0, plate.Pose.Position.DistanceTo(Plate(content).Pose.Position), Precision);
        AssertSidesMeetCorners(content.Module.Drawing);
    }

    [TestMethod]
    public void PlateWithoutWidthIsRefused()
    {
        var content = Straight();
        Assert.AreSame(content, ModuleOutline.SetEndPlateWidth(Plate(content).Id, 0).Apply(content));
    }

    // A corner of the upper side is put where the plate's corner then goes: the line between them gets no length and is left out.
    [TestMethod]
    public void SideLineWithoutLengthIsLeftOut()
    {
        var content = Straight();
        var plate = Plate(content);
        var side = Enumerable.Range(0, content.Module.Drawing.Sides.Count).First(i => content.Module.Drawing.Sides[i].FromPlate == plate.Id);
        content = ModuleOutline.InsertCorner(side, 0).Apply(content);
        var start = ModuleOutline.Corners(content.Module.Drawing, side)[0];
        var inward = start.DistanceTo(plate.LeftCorner) < Precision ? plate.Pose.Left * 50 : plate.Pose.Left * -50;
        content = ModuleOutline.MoveCorner(side, 1, start + inward).Apply(content);
        var corner = start.DistanceTo(plate.LeftCorner) < Precision ? 0 : 1;

        content = ModuleOutline.MoveEndPlates([ModuleItem.OfPlateCorner(plate.Id, corner)], inward).Apply(content);

        Assert.HasCount(2, ModuleOutline.Corners(content.Module.Drawing, side), "The side goes straight from the plate's new corner.");
        Assert.AreEqual(plate.Width - 50, Plate(content).Width, Precision);
        Assert.IsEmpty(ModuleGeometry.OutlineLinesWithoutLength(content.Module.Drawing));
    }

    [TestMethod]
    public void PlateMetByArcsIsNotChanged()
    {
        var curve = ModuleAutoDraw.Create(new() { Name = "Curve", Standard = "FREMO/H0-RE", Radius = 2000, Angle = 30, Exits = [West, East] }, Catalogue).Module!;
        var content = ModuleFileContent.Create(curve, Catalogue.FindEndProfile);
        var plate = Plate(content);

        Assert.IsFalse(ModuleOutline.CanChangeEndPlate(content.Module.Drawing, plate.Id));
        Assert.AreSame(content, ModuleOutline.SetEndPlateWidth(plate.Id, plate.Width + 100).Apply(content));
    }

    [TestMethod]
    public void PlateCornerIsHitAndDraggedWithItsPlate()
    {
        var content = Straight();
        var plate = Plate(content);
        var scene = new ModuleScene();

        Assert.IsTrue(scene.TryHitTest(content, plate.RightCorner, 1, out var hit));
        Assert.AreEqual(ModuleItem.OfPlateCorner(plate.Id, 1), hit);
        var dragged = new HashSet<ModuleItem> { ModuleItem.OfPlate(plate.Id) };
        Assert.IsTrue(scene.AllSnapTargets(content).Where(t => t is PointTarget p && IsCorner(plate, p.Point)).All(t => scene.MovesWith(t, dragged)),
            "The sides' ends at the plate's corners move with it, so it doesn't snap to them.");
    }

    // A 300 mm plate put in the middle of the upper side, with an end profile, and deleted again: the side is one again.
    [TestMethod]
    public void DeletedEndPlateJoinsItsSidesAndTakesItsEnds()
    {
        var original = Straight();
        var side = Enumerable.Range(0, original.Module.Drawing.Sides.Count).MaxBy(i => ModuleOutline.Corners(original.Module.Drawing, i).Average(p => p.Y));
        var length = ModuleOutline.Corners(original.Module.Drawing, side) is var c ? c[0].DistanceTo(c[1]) : 0;
        var content = ModuleOutline.AddEndPlate(side, 0, length / 2, 600).Apply(original);
        var plateId = content.Module.Drawing.EndPlates[^1].Id;
        content = ModuleEnds.SetPlateEndProfile(plateId, Catalogue.FindEndProfile(Profile, "H0")!, Catalogue).Apply(content);
        Assert.IsTrue(ModuleOutline.CanDeleteEndPlate(content.Module.Drawing, plateId));

        content = ModuleOutline.DeleteEndPlates([ModuleItem.OfPlate(plateId)]).Apply(content);

        var drawing = content.Module.Drawing;
        Assert.HasCount(2, drawing.EndPlates);
        Assert.HasCount(2, drawing.Sides);
        Assert.IsEmpty(drawing.ExitsOn(plateId));
        Assert.HasCount(2, drawing.Exits);
        Assert.AreEqual(Area(original), Area(content), 1e-6, "The outline is the same shape.");
        AssertSidesMeetCorners(drawing);
    }

    [TestMethod]
    public void LastEndPlateIsNotDeleted()
    {
        var content = Straight();
        content = ModuleOutline.DeleteEndPlates([ModuleItem.OfPlate(Plate(content).Id)]).Apply(content);
        Assert.HasCount(1, content.Module.Drawing.EndPlates);
        Assert.HasCount(1, content.Module.Drawing.Sides, "The two long sides are one, round the deleted end.");

        var last = Plate(content).Id;
        Assert.IsFalse(ModuleOutline.CanDeleteEndPlate(content.Module.Drawing, last));
        Assert.AreSame(content, ModuleOutline.DeleteEndPlates([ModuleItem.OfPlate(last)]).Apply(content));
    }
}
