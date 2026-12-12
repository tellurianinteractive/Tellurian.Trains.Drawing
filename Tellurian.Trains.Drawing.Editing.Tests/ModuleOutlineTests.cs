using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// A module's outline drawn as a polygon (spec MD-22): corners on its sides moved, added and deleted, and end plates put on
/// a straight line of a side, on a 1000 mm straight module with 500 mm end plates.
/// </summary>
[TestClass]
public sealed class ModuleOutlineTests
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

    private static double Area(ModuleFileContent content) => Math.Abs(ModuleJoints.Outline(content)!.Tessellate().SignedArea);

    /// <summary>The side whose middle is above the main path, the upper long side.</summary>
    private static int UpperSide(ModuleFileContent content) =>
        Enumerable.Range(0, content.Module.Drawing.Sides.Count).MaxBy(i => ModuleOutline.Corners(content.Module.Drawing, i).Average(p => p.Y));

    [TestMethod]
    public void CornerIsAddedInTheMiddleOfAStraightLine()
    {
        var content = Straight();
        var side = UpperSide(content);
        var corners = ModuleOutline.Corners(content.Module.Drawing, side);

        content = ModuleOutline.InsertCorner(side, 0).Apply(content);

        var after = ModuleOutline.Corners(content.Module.Drawing, side);
        Assert.HasCount(3, after);
        Assert.AreEqual(Point.Lerp(corners[0], corners[1], 0.5), after[1]);
        Assert.AreEqual(SideMode.Custom, content.Module.Drawing.Sides[side].Mode);
        Assert.IsFalse(ModuleRedraw.CanRedraw(content), "A module with its outline drawn by hand isn't redrawn from its template.");
    }

    [TestMethod]
    public void CornerCanBePlacedOnAnother()
    {
        var content = Straight();
        var side = UpperSide(content);
        content = ModuleOutline.InsertCorner(side, 0).Apply(content);
        var area = Area(content);

        content = ModuleOutline.MoveCorner(side, 1, ModuleOutline.Corners(content.Module.Drawing, side)[2]).Apply(content);

        var corners = ModuleOutline.Corners(content.Module.Drawing, side);
        Assert.AreEqual(corners[2], corners[1]);
        Assert.AreEqual(area, Area(content), 1e-6);
        Assert.AreEqual(corners[1], ModuleGeometry.OutlineLinesWithoutLength(content.Module.Drawing).Single());
        content = ModuleOutline.MoveCorner(side, 1, Point.Lerp(corners[0], corners[2], 0.5)).Apply(content);
        Assert.IsEmpty(ModuleGeometry.OutlineLinesWithoutLength(content.Module.Drawing));
    }

    [TestMethod]
    public void MovingACornerOutwardsWidensTheModuleAndItsSection()
    {
        var content = ModuleOutline.InsertCorner(UpperSide(Straight()), 0).Apply(Straight());
        var side = UpperSide(content);
        var before = Area(content);
        var corner = ModuleOutline.Corners(content.Module.Drawing, side)[1];

        content = ModuleOutline.MoveCorner(side, 1, corner + new Vector(0, 100)).Apply(content);

        Assert.AreEqual(before + 1000 * 100 / 2, Area(content), 1e-6, "A triangle of 1000 mm by 100 mm is added.");
        Assert.AreEqual(Area(content), Math.Abs(content.Module.Drawing.Sections.Single().Outline.ToPath().Tessellate().SignedArea), 1e-6, "The section is cut again.");
    }

    [TestMethod]
    public void DeletedCornerJoinsItsLines()
    {
        var content = ModuleOutline.InsertCorner(UpperSide(Straight()), 0).Apply(Straight());
        var side = UpperSide(content);

        content = ModuleOutline.Delete([ModuleItem.OfSideCorner(side, 1)]).Apply(content);

        Assert.HasCount(2, ModuleOutline.Corners(content.Module.Drawing, side));
    }

    [TestMethod]
    public void EndsOfASideAndOfAnArcStay()
    {
        var curve = ModuleAutoDraw.Create(new() { Name = "Curve", Standard = "FREMO/H0-RE", Radius = 2000, Angle = 30, Exits = [West, East] }, Catalogue).Module!;
        var drawing = curve.Drawing;

        Assert.IsFalse(ModuleOutline.IsMovable(drawing, 0, 0), "A side's ends are at the end plates.");
        Assert.IsTrue(Enumerable.Range(0, drawing.Sides.Count).All(s => !ModuleOutline.IsStraight(drawing, s, 0) || drawing.Sides[s].Path.Steps.All(st => st is LineStep)),
            "The curved sides' lines are arcs, which take no corner.");
    }

    // A section divider across the module at 500 mm ends on the upper side; moving that side's corner there would leave it
    // off the outline, so the change is refused.
    [TestMethod]
    public void ChangeThatASectionDividerDoesntFitIsRefused()
    {
        var content = Straight();
        content = ModuleJoints.Add(content.Module.Drawing.MainPath!.ToPath().PoseAt(500).Position).Apply(content);
        content = ModuleOutline.InsertCorner(UpperSide(content), 0).Apply(content);
        var side = UpperSide(content);
        var corner = ModuleOutline.Corners(content.Module.Drawing, side)[1];

        Assert.AreSame(content, ModuleOutline.MoveCorner(side, 1, corner + new Vector(0, 100)).Apply(content));
    }

    // A 300 mm end plate in the middle of the upper side: the side becomes two with the plate between, facing out.
    [TestMethod]
    public void EndPlateIsPutOnAStraightLineOfASide()
    {
        var content = Straight();
        var side = UpperSide(content);
        var corners = ModuleOutline.Corners(content.Module.Drawing, side);
        var length = corners[0].DistanceTo(corners[1]);

        content = ModuleOutline.AddEndPlate(side, 0, length / 2, 300).Apply(content);

        var drawing = content.Module.Drawing;
        Assert.HasCount(3, drawing.EndPlates);
        Assert.HasCount(3, drawing.Sides);
        var plate = drawing.EndPlates[^1];
        Assert.AreEqual(300, plate.Width, Precision);
        Assert.IsFalse(new Polyline(ModuleJoints.Outline(content)!.Tessellate().Points, isClosed: true).Contains(plate.Pose.Advanced(10).Position), "It faces out of the module.");
        Assert.AreEqual(Area(Straight()), Area(content), 1e-6, "The outline is the same shape.");
    }

    [TestMethod]
    public void EndPlateThatDoesntFitIsNotPut()
    {
        var content = Straight();
        Assert.AreSame(content, ModuleOutline.AddEndPlate(UpperSide(content), 0, 50, 300).Apply(content));
    }

    // The new plate gets an end profile in the Ends pane, though the module, drawn by hand now, isn't redrawn: the exit is
    // added as it is, at the module's upper edge.
    [TestMethod]
    public void EndPlateOnASideGetsAnEndProfileWithoutRedrawing()
    {
        var content = Straight();
        var side = UpperSide(content);
        var length = ModuleOutline.Corners(content.Module.Drawing, side) is var c ? c[0].DistanceTo(c[1]) : 0;
        content = ModuleOutline.AddEndPlate(side, 0, length / 2, 600).Apply(content);
        var plateId = content.Module.Drawing.EndPlates[^1].Id;
        var profile = Catalogue.FindEndProfile(Profile, "H0")!;

        content = ModuleEnds.SetPlateEndProfile(plateId, profile, Catalogue).Apply(content);

        var exit = content.Module.Drawing.ExitsOn(plateId).Single();
        Assert.AreEqual(profile.Id, exit.EndProfile!.Id);
        Assert.AreEqual(0, ModuleEnds.FromUpperEdge(content.Module.Drawing, exit, profile)!.Value, Precision);
        Assert.HasCount(3, content.Module.Drawing.Exits);
        Assert.IsNotNull(content.FindEndProfile(profile.Id), "The module carries the end profile.");

        content = ModuleEnds.RemoveEndProfile(exit.Label, Catalogue).Apply(content);
        Assert.IsEmpty(content.Module.Drawing.ExitsOn(plateId));
    }
}
