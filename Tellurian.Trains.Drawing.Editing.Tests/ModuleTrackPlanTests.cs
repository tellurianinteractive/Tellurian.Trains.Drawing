using System.Globalization;
using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Drawing.Editing.Snapping;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// Tracks drawn as polylines (spec MD-6) on a 1000 mm station drawn without through tracks: a main track drawn from the
/// inner end of the straight track at the west end, and sidings branching off it.
/// </summary>
[TestClass]
public sealed class ModuleTrackPlanTests
{
    private const string Profile = TestCatalogue.FremoSingleTrack;
    private const double Reach = 5;

    private static readonly AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = Profile };
    private static readonly AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = Profile };

    private static Catalogue Catalogue => TestCatalogue.Instance;
    private static readonly ModuleScene Scene = new();

    private static ModuleFileContent Station()
    {
        var module = ModuleAutoDraw.Create(new() { Name = "Station", Standard = "FREMO/H0-RE", Straight = 1000, NumberOfThroughTracks = 0, Exits = [West, East] }, Catalogue).Module!;
        return ModuleFileContent.Create(module, Catalogue.FindEndProfile);
    }

    /// <summary>The free ends: the inner ends of the straight tracks from the end plates, west first.</summary>
    private static Point[] FreeEnds(ModuleFileContent content) =>
        [.. ModuleGeometry.FreeTrackEnds(content.Module.Drawing, content.FindEndProfile).OrderBy(p => p.X)];

    /// <summary>The station with a main track from the west straight track's inner end to the east one's, through a bend at 500 mm.</summary>
    private static (ModuleFileContent Content, int MainId) WithMainTrack()
    {
        var content = Station();
        var ends = FreeEnds(content);
        content = ModuleTrackPlan.Add([ends[0], new(500, ends[0].Y), ends[1]]).Apply(content);
        return (content, content.Module.Drawing.TrackElements[^1].Id);
    }

    private static FlexTrack Track(ModuleFileContent content, int id) => ModuleTrackPlan.Track(content.Module.Drawing, id)!;

    /// <summary>The station with a turntable 200 mm across round (500, 300), as imported from a drawing.</summary>
    private static (ModuleFileContent Content, int TurntableId) WithTurntable()
    {
        var content = Station();
        var drawing = content.Module.Drawing.With(d =>
        {
            d.TrackElements = [.. d.TrackElements, new Turntable { Center = new(500, 300), Diameter = 200 }];
            d.NumberTrackElements();
        });
        content = content with { Module = content.Module.With(m => m.Drawing = drawing) };
        return (content, content.Module.Drawing.TrackElements.OfType<Turntable>().Single().Id);
    }

    [TestMethod]
    public void ATurntableIsSelectedByItsRimAndGetsANewDiameter()
    {
        var (content, id) = WithTurntable();

        Assert.IsTrue(Scene.TryHitTest(content, new(600, 300), 2, out var item), "The rim, 100 mm right of the centre.");
        Assert.AreEqual(ModuleItem.OfTrack(id), item);
        Assert.AreEqual(new BoundingBox(new(400, 200), new(600, 400)), Scene.BoundsOf(content, item));
        Assert.IsFalse(Scene.TryHitTest(content, new(500, 300), 2, out _), "Not inside the pit.");

        var changed = ModuleTrackPlan.SetTurntableDiameter(id, 250).Apply(content);
        Assert.AreEqual(250, changed.Module.Drawing.TrackElements.OfType<Turntable>().Single().Diameter);
        Assert.AreSame(content, ModuleTrackPlan.SetTurntableDiameter(id, 0).Apply(content), "A diameter must be positive.");
    }

    [TestMethod]
    public void ATrackDrawnToTheRimMeetsItAtRightAngles()
    {
        var (content, _) = WithTurntable();

        // From (900, 500) to a point 2 mm outside the rim due east of the centre, round the rim from where the track points at it.
        var near = new Point(500, 300) + (Vector.FromAngle(new Angle(0), 102));
        var added = ModuleTrackPlan.Add([new(900, 500), near]).Apply(content);

        var points = ModuleTrackPlan.Points(added.Module.Drawing.TrackElements[^1]);
        var expected = new Point(500, 300) + ((new Point(900, 500) - new Point(500, 300)).Normalized * 100);
        Assert.IsTrue(points[^1].IsCloseTo(expected, 1e-9), $"The end moves round the rim to where the track points at the centre: {points[^1]}.");
    }

    [TestMethod]
    public void ATrackDrawnToTheRimGoesToTheNearestTrackAngle()
    {
        var (content, id) = WithTurntable();
        content = ModuleTrackPlan.SetTurntableTrackAngles(id, [0, 30, 60]).Apply(content);

        // Towards the centre it would meet the rim at about 26.6°: the nearest track angle is 30°.
        var added = ModuleTrackPlan.Add([new(900, 500), new Point(500, 300) + Vector.FromAngle(new Angle(0), 102)]).Apply(content);

        var end = ModuleTrackPlan.Points(added.Module.Drawing.TrackElements[^1])[^1];
        Assert.IsTrue(end.IsCloseTo(new Point(500, 300) + Vector.FromAngle(new Angle(30), 100), 1e-9), $"At 30° on the rim: {end}.");
    }

    [TestMethod]
    public void TrackAnglesAreSetInOrderOnceEachAndClearedWhenEmpty()
    {
        var (content, id) = WithTurntable();

        var set = ModuleTrackPlan.SetTurntableTrackAngles(id, [370, 20, 10, -20]).Apply(content);
        var cleared = ModuleTrackPlan.SetTurntableTrackAngles(id, []).Apply(set);

        CollectionAssert.AreEqual(new List<double> { 10, 20, 340 }, set.Module.Drawing.TrackElements.OfType<Turntable>().Single().TrackAngles);
        Assert.IsNull(cleared.Module.Drawing.TrackElements.OfType<Turntable>().Single().TrackAngles, "Tracks may meet it anywhere.");
    }

    [TestMethod]
    [DataRow("en", "0, 15, 30.5", new[] { 0.0, 15, 30.5 })]
    [DataRow("sv", "0; 15; 30,5", new[] { 0.0, 15, 30.5 })]
    [DataRow("en", "30 0 15", new[] { 0.0, 15, 30 })]
    [DataRow("en", "", new double[0])]
    public void TrackAnglesAreReadInTheLanguagesWay(string language, string text, double[] expected)
    {
        var culture = CultureInfo.GetCultureInfo(language);

        Assert.IsTrue(TurntableTracks.TryParseAngles(text, culture, out var angles));
        CollectionAssert.AreEqual(expected, angles.ToArray());
        Assert.IsFalse(TurntableTracks.TryParseAngles("0, ten", CultureInfo.GetCultureInfo("en"), out _));
        Assert.AreEqual(expected.Length == 0 ? "" : string.Join($"{culture.TextInfo.ListSeparator} ", expected.Select(a => a.ToString("0.#", culture))), TurntableTracks.FormatAngles(angles, culture));
    }

    [TestMethod]
    public void MovingATurntableMovesItsCentre()
    {
        var (content, id) = WithTurntable();

        var moved = ModuleTrackPlan.Move([ModuleItem.OfTrack(id)], new Vector(50, -20)).Apply(content);

        Assert.AreEqual(new Point(550, 280), moved.Module.Drawing.TrackElements.OfType<Turntable>().Single().Center);
    }

    [TestMethod]
    public void TrackIsAddedThroughItsPointsAndJoinsTheStraightTracks()
    {
        var (content, id) = WithMainTrack();

        Assert.HasCount(3, ModuleTrackPlan.Points(Track(content, id)));
        Assert.IsFalse(Track(content, id).IsGenerated, "Drawn by hand.");
        Assert.IsPositive(id, "It has an id.");
        Assert.IsEmpty(FreeEnds(content), "Joined at both ends.");
        Assert.IsFalse(ModuleRedraw.CanRedraw(content), "A module with tracks drawn by hand isn't redrawn from its template.");
    }

    [TestMethod]
    public void TrackOfOnePointIsNotAdded()
    {
        var content = Station();
        Assert.AreSame(content, ModuleTrackPlan.Add([new(100, 0), new(100, 0)]).Apply(content));
    }

    [TestMethod]
    public void PointIsPlacedToFractionsOfAMillimetre()
    {
        var (content, id) = WithMainTrack();
        content = ModuleTrackPlan.SetPoint(id, 1, new(512.3, 40.7)).Apply(content);
        Assert.AreEqual(new Point(512.3, 40.7), ModuleTrackPlan.Points(Track(content, id))[1]);
    }

    // Dragging the joint at the inner end of the west straight track: the main track's end follows, and so does that
    // straight track, which keeps its other end on the end plate.
    [TestMethod]
    public void MovingAnEndMovesTheTracksJoinedThere()
    {
        var (content, id) = WithMainTrack();
        var joint = FreeEnds(Station())[0];
        var to = joint + new Vector(10, 0);

        content = ModuleTrackPlan.SetPoint(id, 0, to).Apply(content);

        Assert.AreEqual(to, ModuleTrackPlan.Points(Track(content, id))[0]);
        Assert.IsTrue(content.Module.Drawing.TrackElements.Any(t => t.Id != id && t.Routes()[0].End.IsCloseTo(to)), "The straight track from the end follows.");
        Assert.IsEmpty(FreeEnds(content));
    }

    // A siding branching off the main track a quarter of the way along its first line stays a quarter of the way along when
    // the bend at the line's other end is moved.
    [TestMethod]
    public void BranchBetweenPointsStaysOnItsTrackWhenAPointMoves()
    {
        var (content, id) = WithMainTrack();
        var main = ModuleTrackPlan.Points(Track(content, id));
        var start = Point.Lerp(main[0], main[1], 0.25);
        content = ModuleTrackPlan.Add([start, start + new Vector(100, 80)]).Apply(content);
        var sidingId = content.Module.Drawing.TrackElements[^1].Id;

        content = ModuleTrackPlan.SetPoint(id, 1, main[1] + new Vector(0, 60)).Apply(content);

        var moved = ModuleTrackPlan.Points(Track(content, id));
        var sidingStart = ModuleTrackPlan.Points(Track(content, sidingId))[0];
        Assert.IsTrue(sidingStart.IsCloseTo(Point.Lerp(moved[0], moved[1], 0.25)), $"{sidingStart} should be a quarter along the moved line.");
        Assert.AreEqual(start + new Vector(100, 80), ModuleTrackPlan.Points(Track(content, sidingId))[1], "Its other end stays.");
    }

    [TestMethod]
    public void PointIsInsertedInTheMiddleOfALineAndDeleted()
    {
        var (content, id) = WithMainTrack();
        var before = ModuleTrackPlan.Points(Track(content, id));

        content = ModuleTrackPlan.InsertPoint(id, 0).Apply(content);
        Assert.AreEqual(Point.Lerp(before[0], before[1], 0.5), ModuleTrackPlan.Points(Track(content, id))[1]);

        content = ModuleTrackPlan.Delete([ModuleItem.OfTrackPoint(id, 1)]).Apply(content);
        CollectionAssert.AreEqual(before.ToArray(), ModuleTrackPlan.Points(Track(content, id)).ToArray());
    }

    private static readonly bool[] OnlyTheOuterParts = [true, false, true];

    [TestMethod]
    public void TrackIsSplitAtItsPointsIntoTracksJoinedEndToEnd()
    {
        var (content, id) = WithMainTrack();
        content = ModuleTrackPlan.InsertPoint(id, 0).Apply(content);
        content = ModuleTrackPlan.SetGauge(id, 12, hasIt: true).Apply(content);
        content = ModuleTrackPlan.SetFutureExtension(id, true).Apply(content);
        var points = ModuleTrackPlan.Points(Track(content, id));
        var count = content.Module.Drawing.TrackElements.Count;
        var problems = TrackPlanCheck.Problems(content.Module.Drawing, content.FindEndProfile, 0.5).Count;

        content = ModuleTrackPlan.Split(id).Apply(content);

        var parts = content.Module.Drawing.TrackElements.Skip(count - 1).Cast<FlexTrack>().ToList();
        Assert.HasCount(count + 2, content.Module.Drawing.TrackElements);
        Assert.AreEqual(id, parts[0].Id, "The first part keeps the track's id.");
        Assert.HasCount(3, parts.Select(p => p.Id).Distinct());
        for (var p = 0; p < parts.Count; p++)
        {
            Assert.AreSequenceEqual(new[] { points[p], points[p + 1] }, ModuleTrackPlan.Points(parts[p]));
            Assert.Contains(12.0, parts[p].Gauges!, "Each part keeps the gauges.");
        }
        Assert.AreSequenceEqual(OnlyTheOuterParts, parts.Select(p => p.IsFutureExtension), "Only the parts with the track's ends.");
        Assert.HasCount(problems, TrackPlanCheck.Problems(content.Module.Drawing, content.FindEndProfile, 0.5), "The parts stay joined.");
        Assert.AreSame(content, ModuleTrackPlan.Split(parts[0].Id).Apply(content), "A line with nothing meeting it between its ends.");
    }

    // A siding branching off a quarter along the main track's first line: the main track is split there and at its bend.
    [TestMethod]
    public void TrackIsSplitWhereATrackBranchesOff()
    {
        var (content, id) = WithMainTrack();
        var main = ModuleTrackPlan.Points(Track(content, id));
        var branch = Point.Lerp(main[0], main[1], 0.25);
        content = ModuleTrackPlan.Add([branch, branch + new Vector(100, 80)]).Apply(content);

        content = ModuleTrackPlan.Split(id).Apply(content);

        Assert.AreSequenceEqual(new[] { main[0], branch }, ModuleTrackPlan.Points(Track(content, id)));
        Assert.IsEmpty(TrackPlanCheck.Problems(content.Module.Drawing, content.FindEndProfile, 0.5), "A turnout where the parts and the siding meet.");
    }

    // A track from inside the module to 100 mm beyond its lower side: split where it crosses the side.
    [TestMethod]
    public void TrackIsSplitWhereItCrossesTheOutline()
    {
        var content = Station();
        var outline = ModuleJoints.Outline(content)!.Bounds;
        var (inside, outside) = (new Point(300, outline.Min.Y + 100), new Point(300, outline.Min.Y - 100));
        content = ModuleTrackPlan.Add([inside, outside]).Apply(content);
        var id = content.Module.Drawing.TrackElements[^1].Id;

        content = ModuleTrackPlan.Split(id).Apply(content);

        var parts = ModuleTrackPlan.Points(Track(content, id));
        Assert.AreEqual(inside, parts[0]);
        Assert.AreEqual(outline.Min.Y, parts[1].Y, TestTolerance.Precision);
    }

    // A diagonal crossing the main track at its bend, and another crossing its first line: split at a slip, not at a flat crossing.
    [TestMethod]
    public void TrackIsSplitAtASlipButNotAtAFlatCrossing()
    {
        var (content, id) = WithMainTrack();
        var main = ModuleTrackPlan.Points(Track(content, id));
        var slipAt = Point.Lerp(main[0], main[1], 0.5);
        content = ModuleTrackPlan.Add([main[1] + new Vector(-60, -100), main[1] + new Vector(60, 100)]).Apply(content);
        content = ModuleTrackPlan.Add([slipAt + new Vector(-60, -100), slipAt + new Vector(60, 100)]).Apply(content);
        var crossings = TrackCrossings.Of(content.Module.Drawing);
        Assert.HasCount(2, crossings);
        var slipIndex = crossings.ToList().FindIndex(c => c.At.IsCloseTo(slipAt));
        content = ModuleCrossings.SetKind(slipIndex, CrossingKind.DoubleSlip).Apply(content);

        var split = ModuleTrackPlan.Split(id).Apply(content);

        Assert.AreSequenceEqual(new[] { main[0], slipAt }, ModuleTrackPlan.Points(Track(split, id)), "Split at the slip.");
        Assert.AreSequenceEqual(new[] { slipAt, main[1], main[2] }, ModuleTrackPlan.Points(split.Module.Drawing.TrackElements[^3]), "Not at the flat crossing at the bend.");
        Assert.HasCount(2, TrackCrossings.Of(split.Module.Drawing), "The slip is still a crossing.");
        var followed = ModuleCrossings.Follow(content, split);
        Assert.HasCount(1, followed.Module.Drawing.CrossingSlips, "and keeps its slips.");
        Assert.HasCount(2, followed.Module.Drawing.CrossingSlips.Single().Bars(followed.Module.Drawing));
    }

    [TestMethod]
    public void PointCanBePlacedOnAnother()
    {
        var (content, id) = WithMainTrack();
        content = ModuleTrackPlan.InsertPoint(id, 0).Apply(content);
        var before = ModuleTrackPlan.Points(Track(content, id));

        content = ModuleTrackPlan.SetPoint(id, 1, before[0]).Apply(content);

        Assert.AreEqual(before[0], ModuleTrackPlan.Points(Track(content, id))[1]);
        Assert.AreEqual(TrackPlanProblemCode.LineWithoutLength, TrackPlanCheck.Problems(content.Module.Drawing, content.FindEndProfile, 0.5).Single(p => p.At == before[0]).Code);
        content = ModuleTrackPlan.SetPoint(id, 1, before[1]).Apply(content);
        CollectionAssert.AreEqual(before.ToArray(), ModuleTrackPlan.Points(Track(content, id)).ToArray(), "The point is moved away again and the track's end stays.");
    }

    [TestMethod]
    public void TrackKeepsTwoPointsOrIsDeleted()
    {
        var (content, id) = WithMainTrack();
        content = ModuleTrackPlan.Delete([ModuleItem.OfTrackPoint(id, 0), ModuleItem.OfTrackPoint(id, 1)]).Apply(content);
        Assert.IsNull(ModuleTrackPlan.Track(content.Module.Drawing, id));
    }

    [TestMethod]
    public void TrackIsDeleted()
    {
        var (content, id) = WithMainTrack();
        content = ModuleTrackPlan.Delete([ModuleItem.OfTrack(id)]).Apply(content);
        Assert.IsNull(ModuleTrackPlan.Track(content.Module.Drawing, id));
        Assert.HasCount(2, FreeEnds(content), "The straight tracks from the ends are free again.");
    }

    [TestMethod]
    public void TrackPointsAreSelectedBeforeTheTrackAndTheTrackBetweenThem()
    {
        var (content, id) = WithMainTrack();
        var points = ModuleTrackPlan.Points(Track(content, id));

        Assert.IsTrue(Scene.TryHitTest(content, points[1], Reach, out var onPoint));
        Assert.AreEqual(ModuleItem.OfTrackPoint(id, 1), onPoint);
        Assert.IsTrue(Scene.TryHitTest(content, Point.Lerp(points[1], points[2], 0.5), Reach, out var onLine));
        Assert.AreEqual(ModuleItem.OfTrack(id), onLine);
    }

    [TestMethod]
    public void DraggingATrackPointMovesItAndWhatIsJoinedThere()
    {
        var (content, id) = WithMainTrack();
        var document = new EditorDocument<ModuleFileContent>(content);
        var point = ModuleTrackPlan.Points(Track(content, id))[1];

        document.Apply(Scene.Move([ModuleItem.OfTrackPoint(id, 1)], new Vector(0, 25)));

        Assert.AreEqual(point + new Vector(0, 25), ModuleTrackPlan.Points(Track(document.Current, id))[1]);
        document.Undo();
        Assert.AreEqual(point, ModuleTrackPlan.Points(Track(document.Current, id))[1]);
    }

    [TestMethod]
    public void TracksPointsAndTheEndProfilesTrackPositionsAreSnapTargets()
    {
        var (content, id) = WithMainTrack();
        var targets = Scene.AllSnapTargets(content).ToList();

        Assert.IsTrue(targets.OfType<PointTarget>().Any(t => t.Source is ModuleItem { Kind: ModuleItemKind.TrackPoint } item && item.Joint == id));
        Assert.IsTrue(targets.OfType<EdgeTarget>().Any(t => t.Source is ModuleItem { Kind: ModuleItemKind.Track } item && item.Joint == id), "Its lines, to branch off between its points.");
        var exit = content.Module.Drawing.Exit("W")!;
        var position = ModuleGeometry.TrackPositions(exit, Catalogue.FindEndProfile(exit.EndProfile!.Id)!)[0].Position;
        Assert.IsTrue(targets.OfType<PointTarget>().Any(t => t.Point.IsCloseTo(position)));
    }
}
