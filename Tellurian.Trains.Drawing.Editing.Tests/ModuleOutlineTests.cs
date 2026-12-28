using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// A module's outline drawn as a polygon (spec MD-22): corners on its sides moved, added and deleted, and a
/// straight line of a side made an end plate, on a 1000 mm straight module with 500 mm end plates.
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

    /// <summary>
    /// The content with corners on the upper side that make its line 1 the middle <paramref name="width"/> mm of it.
    /// </summary>
    private static ModuleFileContent WithMiddleLine(ModuleFileContent content, double width)
    {
        var side = UpperSide(content);
        var ends = ModuleOutline.Corners(content.Module.Drawing, side);
        var (middle, half) = (Point.Lerp(ends[0], ends[1], 0.5), (ends[1] - ends[0]).Normalized * (width / 2));
        content = ModuleOutline.InsertCorner(side, 0).Apply(content);
        content = ModuleOutline.MoveCorner(side, 1, middle - half).Apply(content);
        content = ModuleOutline.InsertCorner(side, 1).Apply(content);
        return ModuleOutline.MoveCorner(side, 2, middle + half).Apply(content);
    }

    /// <summary>The end plate's corners are on the outline, and the module is on its inner side.</summary>
    private static void AssertPlateIsOnOutline(ModuleFileContent content, ModuleEndPlate plate, ModuleFileContent original)
    {
        var outline = new Polyline(ModuleJoints.Outline(original)!.Tessellate().Points, isClosed: true);
        foreach (var corner in new[] { plate.LeftCorner, plate.RightCorner })
            Assert.AreEqual(0, Measure.PointToPolyline(corner, outline), Precision, "The plate is a part of the outline.");
        Assert.IsFalse(outline.Contains(plate.Pose.Advanced(10).Position), "It faces out of the module.");
        Assert.AreEqual(Area(original), Area(content), 1e-6, "The outline is the same shape.");
        Assert.IsEmpty(ModuleGeometry.OutlineLinesWithoutLength(content.Module.Drawing));
    }

    // The 300 mm line in the middle of the upper side: the side becomes two with the plate between, facing out.
    [TestMethod]
    public void SelectedLineBecomesTheEndPlate()
    {
        var content = WithMiddleLine(Straight(), 300);
        var side = UpperSide(content);
        var corners = ModuleOutline.Corners(content.Module.Drawing, side);

        content = ModuleOutline.AddEndPlate(side, 1).Apply(content);

        var drawing = content.Module.Drawing;
        Assert.HasCount(3, drawing.EndPlates);
        Assert.HasCount(3, drawing.Sides);
        var plate = drawing.EndPlates[^1];
        Assert.AreEqual(300, plate.Width, Precision);
        Assert.AreEqual(0, corners[1].DistanceTo(plate.LeftCorner), Precision);
        Assert.AreEqual(0, corners[2].DistanceTo(plate.RightCorner), Precision);
        AssertPlateIsOnOutline(content, plate, Straight());
    }

    // The whole upper side: the plate meets the module's other plates at their corners. Deleted, the side is as it was.
    [TestMethod]
    public void WholeSideBecomesAnEndPlateAndASideAgain()
    {
        var original = Straight();
        var side = UpperSide(original);
        var corners = ModuleOutline.Corners(original.Module.Drawing, side);

        var content = ModuleOutline.AddEndPlate(side, 0).Apply(original);

        var plate = content.Module.Drawing.EndPlates[^1];
        Assert.AreEqual(corners[0].DistanceTo(corners[1]), plate.Width, Precision);
        AssertPlateIsOnOutline(content, plate, original);
        Assert.AreSame(content, ModuleOutline.MoveEndPlates([ModuleItem.OfPlate(plate.Id)], plate.Pose.Left * 50).Apply(content), "It has nowhere to go.");

        content = ModuleOutline.DeleteEndPlates([ModuleItem.OfPlate(plate.Id)]).Apply(content);
        Assert.HasCount(2, ModuleOutline.Corners(content.Module.Drawing, UpperSide(content)));
        Assert.AreEqual(Area(original), Area(content), 1e-6);
    }

    // The back edge left by a deleted end plate is made an end plate again.
    [TestMethod]
    public void BackEdgeBecomesAnEndPlate()
    {
        var original = Straight();
        var deleted = original.Module.Drawing.EndPlates[1];
        var content = ModuleOutline.DeleteEndPlates([ModuleItem.OfPlate(deleted.Id)]).Apply(original);

        content = ModuleOutline.AddEndPlate(0, 1).Apply(content);

        var plate = content.Module.Drawing.EndPlates[^1];
        Assert.AreEqual(0, deleted.LeftCorner.DistanceTo(plate.LeftCorner), Precision);
        Assert.AreEqual(0, deleted.RightCorner.DistanceTo(plate.RightCorner), Precision);
        AssertPlateIsOnOutline(content, plate, original);
    }

    [TestMethod]
    [DataRow(10000)]
    [DataRow(-10000)]
    public void MovedPlateStopsWhereItsLineEnds(double distance)
    {
        var original = Straight();
        var content = WithMiddleLine(original, 300);
        content = ModuleOutline.AddEndPlate(UpperSide(content), 1).Apply(content);
        var plate = content.Module.Drawing.EndPlates[^1];

        content = ModuleOutline.MoveEndPlates([ModuleItem.OfPlate(plate.Id)], plate.Pose.Left * distance).Apply(content);

        var moved = content.Module.Drawing.EndPlates[^1];
        Assert.AreEqual(300, moved.Width, Precision, "It keeps its width.");
        Assert.AreEqual(350, plate.Pose.Position.DistanceTo(moved.Pose.Position), 0.1, "It stops at the corner.");
        AssertPlateIsOnOutline(content, moved, original);
    }

    [TestMethod]
    public void WidenedPlateStopsWhereItsLineEnds()
    {
        var original = Straight();
        var content = WithMiddleLine(original, 300);
        content = ModuleOutline.AddEndPlate(UpperSide(content), 1).Apply(content);

        content = ModuleOutline.SetEndPlateWidth(content.Module.Drawing.EndPlates[^1].Id, 5000).Apply(content);

        var plate = content.Module.Drawing.EndPlates[^1];
        Assert.AreEqual(1000, plate.Width, 0.1);
        AssertPlateIsOnOutline(content, plate, original);
    }

    // A public side after the plate stays where it is, on the second of the two sides.
    [TestMethod]
    public void ZoneBesideTheNewPlateKeepsItsPlace()
    {
        var content = WithMiddleLine(Straight(), 300);
        var side = UpperSide(content);
        content = content with { Module = content.Module.With(m => m.Drawing = m.Drawing.With(d => d.PublicSides = [new PublicSide { Attachment = new SideAttachment { SideIndex = side, From = 700, To = 900 } }])) };

        content = ModuleOutline.AddEndPlate(side, 1).Apply(content);

        var attachment = content.Module.Drawing.PublicSides.Single().Attachment;
        Assert.AreEqual(side + 1, attachment.SideIndex);
        Assert.AreEqual(50, attachment.From, 0.1);
        Assert.AreEqual(250, attachment.To!.Value, 0.1);
    }

    // The new plate gets an end profile in the Ends pane, though the module, drawn by hand now, isn't redrawn: the exit is
    // added as it is, at the module's upper edge.
    [TestMethod]
    public void EndPlateOnASideGetsAnEndProfileWithoutRedrawing()
    {
        var content = WithMiddleLine(Straight(), 600);
        content = ModuleOutline.AddEndPlate(UpperSide(content), 1).Apply(content);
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
