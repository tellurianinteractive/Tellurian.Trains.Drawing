using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;
using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Drawing.Editing.Tools;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Marking a part of a track and making it a station track (MD-8).</summary>
[TestClass]
public sealed class TrackPartsTests
{
    private const int Long = 1;
    private const int Siding = 2;
    private const double SnapDistance = 10;

    private static ModuleTracks Tracks(double foulingDistance = 45) => new(new ModuleStandard { Id = Guid.NewGuid(), ShortName = "Test", FoulingDistance = foulingDistance });

    /// <summary>A track 5 m long, and a siding branching off it at 1000 mm and running 50 mm beside it from 1500 mm.</summary>
    private static ModuleFileContent Station() => new()
    {
        Module = new Module { Id = Guid.NewGuid(), Name = "Öxnered" }.With(m => m.Drawing.TrackElements =
        [
            new FlexTrack { Id = Long, Path = PathDrawing.Polyline([new(0, 0), new(5000, 0)]), IsFutureExtension = true, Gauges = [16.5] },
            new FlexTrack { Id = Siding, Path = PathDrawing.Polyline([new(1000, 0), new(1500, 50), new(4000, 50)]) },
        ]),
    };

    private static FlexTrack Element(ModuleFileContent content, int id) => (FlexTrack)content.Module.Drawing.TrackElements.Single(e => e.Id == id);

    private static (double From, double To)[] Spans(ModuleFileContent content) =>
        [.. content.Module.Drawing.TrackElements.Where(e => e.Id != Siding).Select(e => e.Routes()[0]).Select(r => (r.Start.X, r.End.X))];

    [TestMethod]
    public void AMarkedPartWhereNothingMeetsTheTrackBecomesANewStationTrack()
    {
        var content = Station();

        var made = Tracks().MakePart(new(Long, 2000, 3500), trackId: 1).Apply(content);

        Assert.AreSequenceEqual(new[] { (0.0, 2000.0), (2000.0, 3500.0), (3500.0, 5000.0) }, Spans(made));
        var track = made.Module.Tracks.Single();
        Assert.AreEqual("1", track.Designation);
        Assert.AreEqual(1.5, track.Length, 1e-9);
        Assert.IsFalse(track.IsLengthEntered, "It is free all along, so the length follows the drawing.");
        Assert.IsFalse(track.IsStub, "The rest of the track is joined at both ends.");
        Assert.AreEqual(1, Element(made, Long).StationTrackId);
        Assert.AreEqual(1, made.Module.Drawing.TrackElements.Count(e => e.StationTrackId is not null));
        Assert.HasCount(4, made.Module.Drawing.TrackElements.Select(e => e.Id).Distinct());
        Assert.IsFalse(Element(made, Long).IsFutureExtension, "Only the pieces with the track's ends.");
        Assert.IsTrue(made.Module.Drawing.TrackElements.All(e => e.Id == Siding || e.Gauges is [16.5]));
    }

    [TestMethod]
    public void APartMarkedCloserToThePointsThanTheFoulingDistanceKeepsTheMarkedLength()
    {
        var made = Tracks().MakePart(new(Long, 1200, 3500), trackId: 1).Apply(Station());

        var track = made.Module.Tracks.Single();
        Assert.AreEqual(2.3, track.Length, 1e-9);
        Assert.IsTrue(track.IsLengthEntered);
    }

    [TestMethod]
    public void TheRestLeavesTheTrackThePartIsMadeButKeepsAnother()
    {
        var whole = Tracks().Assign(Long, 1).Apply(Tracks().Add("1").Apply(Station()));

        var same = Tracks().MakePart(new(Long, 2000, 3500), trackId: 1).Apply(whole);
        var other = Tracks().MakePart(new(Long, 2000, 3500), trackId: 2).Apply(whole);
        var none = Tracks().MakePart(new(Long, 2000, 3500), trackId: null).Apply(whole);

        int?[] Of(ModuleFileContent content) => [.. content.Module.Drawing.TrackElements.Where(e => e.Id != Siding).Select(e => e.StationTrackId)];
        Assert.AreSequenceEqual(new int?[] { null, 1, null }, Of(same));
        Assert.AreEqual(1.5, same.Module.Tracks.Single().Length, 1e-9);
        Assert.AreSequenceEqual(new int?[] { 1, 2, 1 }, Of(other));
        Assert.AreSequenceEqual(new int?[] { 1, null, 1 }, Of(none));
    }

    [TestMethod]
    public void APartFromAnEndLeavesOnePieceAndTheWholeTrackNone()
    {
        Assert.AreSequenceEqual(new[] { (0.0, 3500.0), (3500.0, 5000.0) }, Spans(Tracks().MakePart(new(Long, 0.4, 3500), 1).Apply(Station())));
        Assert.AreSequenceEqual(new[] { (0.0, 5000.0) }, Spans(Tracks().MakePart(new(Long, 0, 5000), 1).Apply(Station())));
    }

    [TestMethod]
    public void APartOfACurvedTrackKeepsItsArc()
    {
        var arc = new PathBuilder(Pose.Origin).Straight(500).Curve(2000, 60).Build();
        var content = Station();
        content = content with { Module = content.Module.With(m => m.Drawing.TrackElements = [new FlexTrack { Id = Long, Path = PathDrawing.From(arc) }]) };

        var made = Tracks().MakePart(new(Long, 300, 1500), 1).Apply(content);

        Assert.AreEqual(1200, Element(made, Long).TrackLength, 1e-6);
        Assert.AreEqual(arc.Length, made.Module.Drawing.TrackElements.Sum(e => e.TrackLength), 1e-6);
        Assert.IsInstanceOfType<ArcStep>(Element(made, Long).Path.Steps[^1]);
    }

    [TestMethod]
    public void APartThatIsNotOnATrackChangesNothing()
    {
        var content = Station();
        Assert.AreSame(content, Tracks().MakePart(new(99, 0, 100), 1).Apply(content));
        Assert.AreSame(content, Tracks().MakePart(new(Long, 6000, 7000), 1).Apply(content));
    }

    [TestMethod]
    public void ThePartIsMarkedWithTwoClicksOrADragAndSnaps()
    {
        var document = new EditorDocument<ModuleFileContent>(Station());
        var tool = new TrackPartTool(document);

        tool.PointerDown(new(new(3500.3, 4), SnapDistance));
        tool.PointerUp(new(new(3500.3, 4), SnapDistance));
        Assert.IsTrue(tool.IsMarking, "A click chooses the start.");
        tool.PointerMove(new(new(2000, 300), SnapDistance));
        Assert.AreEqual(new TrackPart(Long, 2000, 3500), tool.Part, "It follows the pointer along the track, in whole millimetres.");
        tool.PointerDown(new(new(1006, 0), SnapDistance));
        Assert.IsFalse(tool.IsMarking);
        Assert.AreEqual(new TrackPart(Long, 1000, 3500), tool.Part, "It snaps to where the siding branches off.");

        tool.PointerDown(new(new(2000, 0), SnapDistance));
        tool.PointerUp(new(new(4992, 0), SnapDistance));
        Assert.AreEqual(new TrackPart(Long, 2000, 5000), tool.Part);

        tool.Mark(Long, 2100, 4000);
        tool.Mark(Long, 4500, 4000);
        Assert.AreEqual(new TrackPart(Long, 2100, 4000), tool.Part, "Ends the wrong way round change nothing.");
        Assert.IsTrue(tool.KeyDown("Escape"));
        Assert.IsNull(tool.Part);
        tool.PointerDown(new(new(2000, 500), SnapDistance));
        Assert.IsFalse(tool.IsMarking, "No track there.");
    }

    [TestMethod]
    public void AMarkedPartIsDroppedWithItsTrack()
    {
        var document = new EditorDocument<ModuleFileContent>(Station());
        var tool = new TrackPartTool(document);
        tool.Mark(Long, 2000, 3000);

        tool.Revalidate();
        Assert.IsNotNull(tool.Part);
        document.Apply(ModuleTrackPlan.Delete([ModuleItem.OfTrack(Long)]));
        tool.Revalidate();
        Assert.IsNull(tool.Part);
    }
}
