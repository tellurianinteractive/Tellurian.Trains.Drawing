using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.LocalityDrawings;
using Tellurian.Trains.Drawing.Editing.Selection;
using Tellurian.Trains.Drawing.Editing.Snapping;
using Tellurian.Trains.Drawing.Editing.Tools;

namespace Tellurian.Trains.Drawing.Editing.Tests;

[TestClass]
public sealed class LocalityDrawingEditingTests
{
    private const double Width = 12000;
    private const double Depth = 8000;
    private const double Reach = 50;

    private static LocalityDrawing LocalityDrawing() => Tellurian.Trains.Models.Drawings.LocalityDrawing.Rectangle("Hall", Width, Depth);

    private static LocalityDrawing WithDoor() => LocalityDrawingCommands.AddDoor(new(3000, 100), DoorKind.Door).Apply(LocalityDrawing());

    [TestMethod]
    public void DoorIsPlacedInTheClosestWallHeadingIn()
    {
        var door = WithDoor().Doors.Single();
        Assert.IsTrue(door.Position.IsCloseTo(new(new(3000, 0), new(90)), Precision));
        Assert.AreEqual(LocalityDrawingCommands.DefaultDoorWidth, door.Width);
    }

    [TestMethod]
    public void EmergencyExitIsWider()
    {
        var exit = LocalityDrawingCommands.AddDoor(new(Width, 4000), DoorKind.EmergencyExit).Apply(LocalityDrawing()).Doors.Single();
        Assert.AreEqual(DoorKind.EmergencyExit, exit.Kind);
        Assert.AreEqual(LocalityDrawingCommands.DefaultEmergencyExitWidth, exit.Width);
    }

    [TestMethod]
    public void MovingACornerReshapesTheWallsAndKeepsDoorsInThem()
    {
        var moved = LocalityDrawingCommands.Move([LocalityDrawingItem.Corner(0)], new(0, -1000)).Apply(WithDoor());
        var corners = PathCorners.From(moved.Outline).Corners;
        Assert.IsTrue(corners[0].IsCloseTo(new(0, -1000), Precision));
        Assert.IsTrue(corners[1].IsCloseTo(new(Width, 0), Precision));
        var door = moved.Doors.Single().Position;
        Assert.AreEqual(0, Measure.PointToSegment(door.Position, corners[0], corners[1]), Precision, "The door is still in the wall.");
    }

    [TestMethod]
    public void MovingAWallMovesBothItsCorners()
    {
        var moved = LocalityDrawingCommands.Move([LocalityDrawingItem.Wall(1)], new(500, 0)).Apply(LocalityDrawing());
        var corners = PathCorners.From(moved.Outline).Corners;
        Assert.IsTrue(corners[1].IsCloseTo(new(Width + 500, 0), Precision));
        Assert.IsTrue(corners[2].IsCloseTo(new(Width + 500, Depth), Precision));
        Assert.AreEqual((Width + 500) * Depth, moved.FloorArea, Precision);
    }

    [TestMethod]
    public void MovingTheLastWallMovesTheFirstCorner()
    {
        var moved = LocalityDrawingCommands.Move([LocalityDrawingItem.Wall(3)], new(-500, 0)).Apply(LocalityDrawing());
        var corners = PathCorners.From(moved.Outline).Corners;
        Assert.IsTrue(corners[0].IsCloseTo(new(-500, 0), Precision));
        Assert.IsTrue(corners[3].IsCloseTo(new(-500, Depth), Precision));
    }

    [TestMethod]
    public void MovingADoorSlidesItAlongTheWall()
    {
        var moved = LocalityDrawingCommands.Move([LocalityDrawingItem.Door(0)], new(1000, 300)).Apply(WithDoor());
        Assert.IsTrue(moved.Doors[0].Position.IsCloseTo(new(new(4000, 0), new(90)), Precision));
    }

    [TestMethod]
    public void MovingAPillarMovesItsArea()
    {
        var locality = LocalityDrawingCommands.AddRoundPillar(new(4000, 4000)).Apply(LocalityDrawing());
        var moved = LocalityDrawingCommands.Move([LocalityDrawingItem.Obstacle(0)], new(100, 200)).Apply(locality);
        Assert.IsTrue(moved.Obstacles[0].TryGetCircle(out var center, out var diameter));
        Assert.IsTrue(center.IsCloseTo(new(4100, 4200), Precision));
        Assert.AreEqual(LocalityDrawingCommands.DefaultPillarDiameter, diameter, Precision);
    }

    [TestMethod]
    public void DeletingCornersKeepsThree()
    {
        var locality = LocalityDrawingCommands.Delete([LocalityDrawingItem.Corner(0), LocalityDrawingItem.Corner(1)]).Apply(LocalityDrawing());
        Assert.AreEqual(3, locality.WallCount, "Only one corner could go.");
    }

    [TestMethod]
    public void DeletesObstaclesDoorsAndZones()
    {
        var locality = LocalityDrawingCommands.AddNoGoZone(PathDrawing.Rectangle(new(6000, 7800), 800, 400, Angle.Zero), "Fire hose").Apply(
            LocalityDrawingCommands.AddRectangularPillar(new(4000, 4000)).Apply(WithDoor()));
        var deleted = LocalityDrawingCommands.Delete([LocalityDrawingItem.Obstacle(0), LocalityDrawingItem.Door(0), LocalityDrawingItem.NoGoZone(0), LocalityDrawingItem.Wall(0)]).Apply(locality);
        Assert.IsEmpty(deleted.Obstacles);
        Assert.IsEmpty(deleted.Doors);
        Assert.IsEmpty(deleted.NoGoZones);
        Assert.AreEqual(4, deleted.WallCount, "Walls aren't deleted.");
    }

    [TestMethod]
    public void OpenPathsDontReplaceTheWallsOrAddAreas()
    {
        var open = PathDrawing.Polyline([new(0, 0), new(1000, 0), new(1000, 1000)]);
        var locality = LocalityDrawing();
        Assert.AreSame(locality, LocalityDrawingCommands.SetOutline(open).Apply(locality));
        Assert.AreSame(locality, LocalityDrawingCommands.AddFurniture(open).Apply(locality));
        Assert.AreSame(locality, LocalityDrawingCommands.AddNoGoZone(open, "x").Apply(locality));
    }

    [TestMethod]
    public void NewRectangleKeepsTheLowerLeftCorner()
    {
        var shifted = LocalityDrawingCommands.Move([LocalityDrawingItem.Corner(0), LocalityDrawingItem.Corner(1), LocalityDrawingItem.Corner(2), LocalityDrawingItem.Corner(3)], new(100, 200)).Apply(LocalityDrawing());
        var resized = LocalityDrawingCommands.SetRectangle(20000, 10000).Apply(shifted);
        var bounds = resized.Outline.ToPath().Bounds;
        Assert.IsTrue(bounds.Min.IsCloseTo(new(100, 200), Precision));
        Assert.AreEqual(20000, bounds.Width, Precision);
        Assert.AreEqual(10000, bounds.Height, Precision);
    }

    [TestMethod]
    public void WallLengthAndArc()
    {
        var longer = LocalityDrawingCommands.SetWallLength(0, 15000).Apply(LocalityDrawing());
        Assert.IsTrue(PathCorners.From(longer.Outline).Corners[1].IsCloseTo(new(15000, 0), Precision));
        var curved = LocalityDrawingCommands.SetWallSweep(2, 20).Apply(LocalityDrawing());
        Assert.IsInstanceOfType<ArcStep>(curved.Outline.Steps[2]);
        Assert.AreSame(curved, LocalityDrawingCommands.SetWallSweep(2, 360).Apply(curved), "A full turn isn't a wall.");
    }

    [TestMethod]
    public void ChangedDoorStaysInTheWall()
    {
        var locality = WithDoor();
        var changed = LocalityDrawingCommands.SetDoor(0, locality.Doors[0].With(e => { e.Width = 1500; e.Position = new(new(3000, 500), Angle.Zero); })).Apply(locality);
        Assert.AreEqual(1500, changed.Doors[0].Width);
        Assert.IsTrue(changed.Doors[0].Position.IsCloseTo(new(new(3000, 0), new(90)), Precision));
    }

    [TestMethod]
    public void HitTestPrefersCornersThenDoorsThenWalls()
    {
        var scene = new LocalityDrawingScene();
        var locality = WithDoor();
        Assert.IsTrue(scene.TryHitTest(locality, new(10, 10), Reach, out var corner));
        Assert.AreEqual(LocalityDrawingItem.Corner(0), corner);
        Assert.IsTrue(scene.TryHitTest(locality, new(3200, 10), Reach, out var door));
        Assert.AreEqual(LocalityDrawingItem.Door(0), door);
        Assert.IsTrue(scene.TryHitTest(locality, new(Width - 10, 4000), Reach, out var wall));
        Assert.AreEqual(LocalityDrawingItem.Wall(1), wall);
        Assert.IsFalse(scene.TryHitTest(locality, new(6000, 4000), Reach, out _), "The floor isn't an item.");
    }

    [TestMethod]
    public void HitTestFindsObstaclesAndZonesInside()
    {
        var scene = new LocalityDrawingScene();
        var locality = LocalityDrawingCommands.AddNoGoZone(PathDrawing.Rectangle(new(8000, 6000), 1000, 1000, Angle.Zero), "Fire hose").Apply(
            LocalityDrawingCommands.AddRoundPillar(new(4000, 4000)).Apply(LocalityDrawing()));
        Assert.IsTrue(scene.TryHitTest(locality, new(4050, 4000), Reach, out var pillar));
        Assert.AreEqual(LocalityDrawingItem.Obstacle(0), pillar);
        Assert.IsTrue(scene.TryHitTest(locality, new(8100, 6100), Reach, out var zone));
        Assert.AreEqual(LocalityDrawingItem.NoGoZone(0), zone);
    }

    [TestMethod]
    public void WallTargetsMoveWithTheirCorners()
    {
        var scene = new LocalityDrawingScene();
        var locality = LocalityDrawing();
        var lastWall = scene.SnapTargetsOf(locality, LocalityDrawingItem.Wall(3)).Single();
        Assert.IsTrue(scene.MovesWith(lastWall, new HashSet<LocalityDrawingItem> { LocalityDrawingItem.Corner(0) }), "The last wall ends at corner 0.");
        Assert.IsTrue(scene.MovesWith(lastWall, new HashSet<LocalityDrawingItem> { LocalityDrawingItem.Corner(3) }));
        Assert.IsFalse(scene.MovesWith(lastWall, new HashSet<LocalityDrawingItem> { LocalityDrawingItem.Corner(1) }));
        Assert.IsTrue(scene.MovesWith(lastWall, new HashSet<LocalityDrawingItem> { LocalityDrawingItem.Wall(3) }));
    }

    [TestMethod]
    public void DraggingACornerDoesntSnapToItsOwnWalls()
    {
        var document = new EditorDocument<LocalityDrawing>(LocalityDrawing());
        var selection = new SelectionSet<LocalityDrawingItem>();
        var scene = new LocalityDrawingScene();
        var snap = new SnapEngine(LocalityDrawingScene.IndexCellSize);
        snap.AddRange(scene.AllSnapTargets(document.Current));
        var tool = new SelectMoveTool<LocalityDrawing, LocalityDrawingItem>(document, selection, scene, snap);

        // Drag corner 1 (Width, 0) to just beside its own wall 1, which would otherwise pull it back onto the wall line.
        tool.PointerDown(new(new(Width, 0), Reach));
        tool.PointerMove(new(new(Width + 20, 3000), Reach));
        tool.PointerUp(new(new(Width + 20, 3000), Reach));

        Assert.IsTrue(PathCorners.From(document.Current.Outline).Corners[1].IsCloseTo(new(Width + 20, 3000), Precision));
    }

    [TestMethod]
    public void ACommandThatChangesNothingAddsNoUndoStep()
    {
        var document = new EditorDocument<LocalityDrawing>(LocalityDrawing(), comparer: LocalityDrawingContentComparer.Comparer);

        // Moving nothing still copies the locality, which is a mutable class.
        Assert.IsFalse(document.Apply(LocalityDrawingCommands.Move([], new(100, 0))));
        Assert.IsFalse(document.CanUndo);
        Assert.IsTrue(document.Apply(LocalityDrawingCommands.AddRoundPillar(new(4000, 4000))));
        Assert.IsTrue(document.CanUndo);
    }

    [TestMethod]
    public void ItemsRoundTripAsText()
    {
        Assert.IsTrue(LocalityDrawingItem.TryParse(LocalityDrawingItem.NoGoZone(2).ToString(), out var item));
        Assert.AreEqual(LocalityDrawingItem.NoGoZone(2), item);
        Assert.IsFalse(LocalityDrawingItem.TryParse("Nothing:1", out _));
    }

    [TestMethod]
    public void DoorPositionAlongItsWall()
    {
        var locality = WithDoor();
        var (wall, distance) = locality.WallPositionOf(locality.Doors[0].Position.Position);
        Assert.AreEqual(0, wall);
        Assert.AreEqual(3000, distance, Precision);

        var moved = LocalityDrawingCommands.SetDoorPosition(0, 1, 2000).Apply(locality);
        Assert.IsTrue(moved.Doors[0].Position.IsCloseTo(new(new(Width, 2000), new(180)), Precision), "In wall 1, 2 m from corner 2, heading in.");
    }

    [TestMethod]
    public void DoorOpeningStaysWithinItsWall()
    {
        var moved = LocalityDrawingCommands.SetDoorPosition(0, 0, 100).Apply(WithDoor());
        Assert.AreEqual(LocalityDrawingCommands.DefaultDoorWidth / 2, moved.Doors[0].Position.Position.X, Precision);
    }

    [TestMethod]
    public void DoorDimensionsMeasureFromTheCornersToTheOpening()
    {
        var dimensions = LocalityDrawingScene.DoorDimensions(WithDoor(), 0, 300);
        Assert.HasCount(2, dimensions);
        Assert.AreEqual(3000 - LocalityDrawingCommands.DefaultDoorWidth / 2, dimensions[0].Length, Precision);
        Assert.AreEqual(Width - 3000 - LocalityDrawingCommands.DefaultDoorWidth / 2, dimensions[1].Length, Precision);
        Assert.IsTrue(dimensions.All(d => d.Line().Start.Y > 0), "The dimension lines are inside the locality.");
    }

    [TestMethod]
    public void DoorInACurvedWallHasNoStraightDimensions()
    {
        var locality = LocalityDrawingCommands.SetWallSweep(0, 20).Apply(WithDoor());
        Assert.IsEmpty(LocalityDrawingScene.DoorDimensions(locality, 0, 300));
    }

    [TestMethod]
    [DataRow(19950.0, 6000.0, 20000.0, 6000.0, 180.0)]
    [DataRow(50.0, 6000.0, 0.0, 6000.0, 0.0)]
    [DataRow(10000.0, 11950.0, 10000.0, 12000.0, 270.0)]
    public void DoorsGoInTheShortWallsToo(double x, double y, double expectedX, double expectedY, double heading)
    {
        var locality = LocalityDrawingCommands.AddDoor(new(x, y), DoorKind.Door).Apply(Tellurian.Trains.Models.Drawings.LocalityDrawing.Rectangle("Hall", 20000, 12000));
        Assert.IsTrue(locality.Doors[0].Position.IsCloseTo(new(new(expectedX, expectedY), new(heading)), Precision), locality.Doors[0].Position.ToString());
    }

    [TestMethod]
    public void DraggingARectanglesCornerKeepsTheOppositeCornerAndItsShape()
    {
        var locality = LocalityDrawingCommands.AddRectangularPillar(new(4000, 4000), 400, 400).Apply(LocalityDrawing());
        var corners = PathCorners.From(locality.Obstacles[0].Area).Corners;
        var opposite = corners[0];
        var handle = LocalityDrawingItem.ObstacleHandle(0, 2);
        var resized = LocalityDrawingCommands.Move([handle], new(600, 300)).Apply(locality);
        Assert.IsTrue(resized.Obstacles[0].TryGetRectangle(out _, out var width, out var depth, out _));
        Assert.AreEqual(1000, width, Precision);
        Assert.AreEqual(700, depth, Precision);
        Assert.IsTrue(PathCorners.From(resized.Obstacles[0].Area).Corners.Any(c => c.IsCloseTo(opposite, Precision)), "The opposite corner stays.");
    }

    [TestMethod]
    public void DraggingARotatedRectanglesCornerKeepsItsRotation()
    {
        var locality = LocalityDrawing().With(h => h.Add(Obstacle.RectangularPillar(new(4000, 4000), 400, 200, new(30))));
        var corner = LocalityDrawingHandles.PositionOf(locality, LocalityDrawingItem.ObstacleHandle(0, 2))!.Value;
        var resized = LocalityDrawingHandles.Drag(locality, LocalityDrawingItem.ObstacleHandle(0, 2), corner + Vector.FromAngle(new(30), 100));
        Assert.IsTrue(resized.Obstacles[0].TryGetRectangle(out _, out var width, out var depth, out var rotation));
        Assert.AreEqual(500, width, Precision);
        Assert.AreEqual(200, depth, Precision);
        Assert.AreEqual(30, rotation.Degrees, Precision);
    }

    [TestMethod]
    public void DraggingAPolygonsCornerMovesOnlyThatCorner()
    {
        var locality = LocalityDrawingCommands.AddFurniture(PathDrawing.Polyline([new(1000, 1000), new(2000, 1000), new(1500, 2000)], isClosed: true)).Apply(LocalityDrawing());
        var resized = LocalityDrawingHandles.Drag(locality, LocalityDrawingItem.ObstacleHandle(0, 2), new(1500, 2500));
        var corners = PathCorners.From(resized.Obstacles[0].Area).Corners;
        Assert.IsTrue(corners[2].IsCloseTo(new(1500, 2500), Precision));
        Assert.IsTrue(corners[0].IsCloseTo(new(1000, 1000), Precision));
    }

    [TestMethod]
    public void DraggingARoundPillarsHandleSetsTheDiameter()
    {
        var locality = LocalityDrawingCommands.AddRoundPillar(new(4000, 4000)).Apply(LocalityDrawing());
        var resized = LocalityDrawingHandles.Drag(locality, LocalityDrawingItem.ObstacleHandle(0, 0), new(4000, 4350));
        Assert.IsTrue(resized.Obstacles[0].TryGetCircle(out var center, out var diameter));
        Assert.AreEqual(700, diameter, Precision);
        Assert.IsTrue(center.IsCloseTo(new(4000, 4000), Precision));
    }

    [TestMethod]
    public void DraggingADoorsEndChangesItsWidthAlongTheWall()
    {
        var locality = WithDoor();
        var (a, b) = DoorSymbols.Opening(locality.Doors[0]);
        var right = a.X > b.X ? 0 : 1;
        var resized = LocalityDrawingHandles.Drag(locality, LocalityDrawingItem.DoorHandle(0, right), new(4000, 300));
        Assert.AreEqual(1500, resized.Doors[0].Width, Precision);
        Assert.IsTrue(resized.Doors[0].Position.IsCloseTo(new(new(3250, 0), new(90)), Precision), "The other end stays at 2500.");
    }

    [TestMethod]
    public void DraggingADoorsFarHandleSetsTheDepthKeptFree()
    {
        var resized = LocalityDrawingHandles.Drag(WithDoor(), LocalityDrawingItem.DoorHandle(0, 2), new(3100, 1800));
        Assert.AreEqual(1800, resized.Doors[0].KeepFreeDepth, Precision);
    }

    [TestMethod]
    public void HandlesDontMakeItemsTooSmall()
    {
        var locality = LocalityDrawingCommands.AddRectangularPillar(new(4000, 4000), 400, 400).Apply(LocalityDrawing());
        var opposite = PathCorners.From(locality.Obstacles[0].Area).Corners[0];
        Assert.AreSame(locality, LocalityDrawingHandles.Drag(locality, LocalityDrawingItem.ObstacleHandle(0, 2), opposite + new Vector(10, 300)));
    }

    [TestMethod]
    public void HandlesCanOnlyBeGrabbedOnSelectedItems()
    {
        var scene = new LocalityDrawingScene();
        var locality = LocalityDrawingCommands.AddRectangularPillar(new(4000, 4000), 400, 400).Apply(LocalityDrawing());
        var corner = LocalityDrawingHandles.PositionOf(locality, LocalityDrawingItem.ObstacleHandle(0, 2))!.Value;
        Assert.IsTrue(scene.TryHitTest(locality, corner, Reach, out var before));
        Assert.AreEqual(LocalityDrawingItem.Obstacle(0), before, "Unselected: the pillar itself.");

        scene.ShowHandlesFor([LocalityDrawingItem.Obstacle(0)]);
        Assert.IsTrue(scene.TryHitTest(locality, corner, Reach, out var after));
        Assert.AreEqual(LocalityDrawingItem.ObstacleHandle(0, 2), after);
        Assert.IsTrue(scene.TryHitTest(locality, new(4000, 4000), Reach, out var inside));
        Assert.AreEqual(LocalityDrawingItem.Obstacle(0), inside, "Inside the pillar it moves as a whole.");
    }

    [TestMethod]
    public void DeletingAHandleDeletesItsItem() =>
        Assert.IsEmpty(LocalityDrawingCommands.Delete([LocalityDrawingItem.DoorHandle(0, 1)]).Apply(WithDoor()).Doors);

    [TestMethod]
    public void HandlesRoundTripAsText()
    {
        Assert.IsTrue(LocalityDrawingItem.TryParse(LocalityDrawingItem.DoorHandle(3, 2).ToString(), out var item));
        Assert.AreEqual(LocalityDrawingItem.DoorHandle(3, 2), item);
        Assert.AreEqual(LocalityDrawingItem.Door(3), item.Owner);
    }

    [TestMethod]
    public void PrintedLocalityDrawingFitsALandscapePage()
    {
        var locality = LocalityDrawing().With(e => e.Address = "Station Road 1");
        var sheet = LocalityDrawingSheet.Create(locality);
        var scale = Math.Min(EndProfileSheet.PageWidth / sheet.Bounds.Width, EndProfileSheet.PageHeight / sheet.Bounds.Height);
        Assert.IsTrue(sheet.Bounds.Width * scale <= EndProfileSheet.PageWidth + Precision);
        Assert.IsTrue(sheet.Bounds.Height * scale <= EndProfileSheet.PageHeight + Precision);
        Assert.IsTrue(sheet.Bounds.Width * scale > EndProfileSheet.PageWidth * 0.9 || sheet.Bounds.Height * scale > EndProfileSheet.PageHeight * 0.9, "It fills the page.");
        Assert.AreEqual(LocalityDrawingSheet.PaperTextSize, sheet.TextSize * scale, LocalityDrawingSheet.PaperTextSize * 0.2, "Labels are about their paper size.");
    }

    [TestMethod]
    public void PrintedTitleAddressAndScaleBarAreBelowTheLocalityDrawing()
    {
        var sheet = LocalityDrawingSheet.Create(LocalityDrawing().With(e => e.Address = "Station Road 1"));
        Assert.AreEqual("Hall", sheet.Title.Text);
        Assert.IsTrue(sheet.Title.Bounds.Max.Y < 0, "Under the walls.");
        Assert.IsTrue(sheet.Subtitle!.Center.Y < sheet.Title.Center.Y);
        Assert.IsTrue(sheet.ScaleBarStart.Y < 0);
        Assert.AreEqual(2000, sheet.ScaleBarLength, "A round length of about a fifth of the 12 m locality.");
        Assert.IsTrue(sheet.Bounds.Contains(sheet.Subtitle.Bounds.Min) && sheet.Bounds.Contains(sheet.ScaleBarStart + new Vector(sheet.ScaleBarLength, 0)));
    }

    [TestMethod]
    public void PrintedInformationIsCentredInTheLocalityDrawing()
    {
        var sheet = LocalityDrawingSheet.Create(LocalityDrawing(), ["12 × 8 m", "Floor area: 96 m²", "Effective floor area: 95.9 m²"]);
        Assert.HasCount(3, sheet.Information);
        Assert.AreEqual(Width / 2, sheet.Information[1].Center.X, Precision);
        Assert.AreEqual(Depth / 2, sheet.Information[1].Center.Y, Precision, "The middle line is in the middle.");
        Assert.IsTrue(sheet.Information[0].Center.Y > sheet.Information[2].Center.Y, "Top to bottom.");
        Assert.IsTrue(sheet.Information.All(l => l.Bounds.Min.X > 0 && l.Bounds.Max.X < Width), "Inside the walls.");
    }

    [TestMethod]
    public void PrintedInformationShrinksToFitANarrowLocalityDrawing()
    {
        var narrow = Tellurian.Trains.Models.Drawings.LocalityDrawing.Rectangle("Corridor", 3000, 20000);
        var sheet = LocalityDrawingSheet.Create(narrow, ["Effective floor area: 59.4 m²"]);
        Assert.IsTrue(sheet.Information[0].Bounds.Width < 3000);
    }

    [TestMethod]
    public void NoInformationWhenNoneIsGiven() => Assert.IsEmpty(LocalityDrawingSheet.Create(LocalityDrawing()).Information);
}
