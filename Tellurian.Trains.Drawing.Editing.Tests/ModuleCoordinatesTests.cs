using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Drawing.Editing.Snapping;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// Positions measured from a corner of the module outline's bounding box (spec MD-6), on a 1000 mm straight module, and
/// tracks copied parallel to another at a centre distance.
/// </summary>
[TestClass]
public sealed class ModuleCoordinatesTests
{
    private static readonly AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
    private static readonly AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = TestCatalogue.FremoSingleTrack };

    private static ModuleFileContent Module()
    {
        var catalogue = TestCatalogue.Instance;
        var module = ModuleAutoDraw.Create(new() { Name = "Module", Standard = "FREMO/H0-RE", Straight = 1000, NumberOfThroughTracks = 0, Exits = [West, East] }, catalogue).Module!;
        return ModuleFileContent.Create(module, catalogue.FindEndProfile);
    }

    private static BoundingBox Bounds(ModuleFileContent content) => ModuleJoints.Outline(content)!.Bounds;

    [TestMethod]
    public void LowerLeftCornerIsTheDefault()
    {
        var content = Module();
        Assert.AreEqual(Bounds(content).Min, ModuleCoordinates.Origin(content));
        Assert.AreEqual(new Point(10, 20), ModuleCoordinates.ToShown(content, Bounds(content).Min + new Vector(10, 20)));
    }

    // From each corner, a point 10 mm in from its sides and 20 mm in from its ends is (10, 20): distances into the module.
    [TestMethod]
    [DataRow(ModuleCorner.LowerLeft)]
    [DataRow(ModuleCorner.LowerRight)]
    [DataRow(ModuleCorner.UpperLeft)]
    [DataRow(ModuleCorner.UpperRight)]
    public void PositionsAreMeasuredIntoTheModuleFromTheCorner(ModuleCorner corner)
    {
        var content = Module();
        var origin = ModuleCoordinates.Origin(content, corner);
        var inside = new Point(origin.X + (origin.X == Bounds(content).Min.X ? 10 : -10), origin.Y + (origin.Y == Bounds(content).Min.Y ? 20 : -20));

        Assert.AreEqual(new Point(10, 20), ModuleCoordinates.ToShown(content, inside, corner));
        Assert.AreEqual(inside, ModuleCoordinates.FromShown(content, new(10, 20), corner));
    }

    [TestMethod]
    public void TrackIsCopiedParallelAtTheCentreDistance()
    {
        var content = ModuleTrackPlan.Add([new(0, 0), new(400, 0), new(800, 100)]).Apply(Module());
        var id = content.Module.Drawing.TrackElements[^1].Id;

        var left = ModuleTrackPlan.ParallelCopy(id, 45, toTheLeft: true).Apply(content);
        var right = ModuleTrackPlan.ParallelCopy(id, 45, toTheLeft: false).Apply(content);

        var leftPoints = ModuleTrackPlan.Points(left.Module.Drawing.TrackElements[^1]);
        var rightPoints = ModuleTrackPlan.Points(right.Module.Drawing.TrackElements[^1]);
        Assert.AreEqual(new Point(0, 45), leftPoints[0], "To the left of the way from its first point to its last.");
        Assert.AreEqual(new Point(0, -45), rightPoints[0]);
        Assert.HasCount(3, leftPoints, "The bend is kept.");
        Assert.AreNotEqual(id, left.Module.Drawing.TrackElements[^1].Id, "A track of its own.");
    }

    [TestMethod]
    public void GridStartsAtItsOrigin()
    {
        var snap = new SnapEngine { GridSpacing = 10, GridOrigin = new(3, 4), SnapsAlwaysToGrid = true };
        Assert.AreEqual(new Point(23, 34), snap.Snap(new(21.9, 35.1), 1).Point);
    }
}
