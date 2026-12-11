using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// Track joints, where the ends of track parts meet, and the straight track from the end plates of a module drawn without
/// through tracks, whose inner end is a joint that tracks drawn inside the module are joined to.
/// </summary>
[TestClass]
public sealed class TrackJointsTests
{
    private const string Profile = TestCatalogue.FremoSingleTrack;

    private static readonly AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = Profile };
    private static readonly AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = Profile };

    private static Catalogue Catalogue => TestCatalogue.Instance;

    private static FlexTrack Line(params Point[] points) => new() { Path = PathDrawing.Polyline(points) };

    /// <summary>A 1000 mm station drawn without through tracks: a straight track of the default length from each end plate.</summary>
    private static ModuleFileContent Station()
    {
        var module = ModuleAutoDraw.Create(new() { Name = "Station", Standard = "FREMO/H0-RE", Straight = 1000, NumberOfThroughTracks = 0, Exits = [West, East] }, Catalogue).Module!;
        return ModuleFileContent.Create(module, Catalogue.FindEndProfile);
    }

    /// <summary>The inner end of the straight track from the first end profile track position.</summary>
    private static Point InnerEnd(ModuleFileContent content, double length)
    {
        var exit = content.Module.Drawing.Exit("W")!;
        var position = ModuleGeometry.TrackPositions(exit, Catalogue.FindEndProfile(exit.EndProfile!.Id)!)[0];
        return position.Position - position.Forward * length;
    }

    [TestMethod]
    public void MovingAJointMovesEveryEndThere()
    {
        var drawing = new ModuleDrawing { TrackElements = [Line(new(0, 0), new(100, 0)), Line(new(100, 0), new(200, 50)), Line(new(300, 0), new(400, 0))] };

        var moved = TrackJoints.Moved(drawing, new(100, 0), new(120, 10));

        var routes = moved.TrackElements.Select(t => t.Routes().Single()).ToList();
        Assert.AreEqual(new Point(120, 10), routes[0].End);
        Assert.AreEqual(new Point(120, 10), routes[1].Start);
        Assert.AreEqual(new Point(0, 0), routes[0].Start, "The other ends stay.");
        Assert.AreEqual(new Point(300, 0), routes[2].Start, "A part not at the joint stays.");
    }

    [TestMethod]
    public void NoTrackAtThePointLeavesTheDrawing()
    {
        var drawing = new ModuleDrawing { TrackElements = [Line(new(0, 0), new(100, 0))] };
        Assert.AreSame(drawing, TrackJoints.Moved(drawing, new(50, 50), new(60, 60)));
    }

    [TestMethod]
    public void CurvedTrackIsNotMoved()
    {
        var curve = new FlexTrack { Path = PathDrawing.From(new PathBuilder(Pose.Origin).Curve(500, 30).Build()) };
        var drawing = new ModuleDrawing { TrackElements = [curve] };
        Assert.AreSame(drawing, TrackJoints.Moved(drawing, Point.Origin, new(10, 10)));
    }

    [TestMethod]
    public void StationHasAStraightTrackFromEachEndOfTheDefaultLength()
    {
        var content = Station();
        Assert.AreEqual(ModuleAutoDraw.DefaultEndTrackLength, ModuleEnds.EndTrackLength(content.Module.Drawing), Precision);
        Assert.IsTrue(ModuleGeometry.FreeTrackEnds(content.Module.Drawing, Catalogue.FindEndProfile).Any(p => p.IsCloseTo(InnerEnd(content, ModuleAutoDraw.DefaultEndTrackLength))),
            "Its inner end is where tracks are joined.");
    }

    // A track drawn by hand from the inner end of the straight track follows when the length changes, as when its joint is dragged.
    [TestMethod]
    public void ChangingTheLengthMovesTheJointAndTheTracksJoinedThere()
    {
        var content = Station();
        var joint = InnerEnd(content, ModuleAutoDraw.DefaultEndTrackLength);
        var drawn = Line(joint, new(500, 200));
        content = content with { Module = content.Module.With(m => m.Drawing = m.Drawing.With(d => d.TrackElements = [.. d.TrackElements, drawn])) };
        var document = new EditorDocument<ModuleFileContent>(content);

        Assert.IsTrue(document.Apply(ModuleEnds.SetEndTrackLength(60, Catalogue)));

        var drawing = document.Current.Module.Drawing;
        var moved = InnerEnd(document.Current, 60);
        Assert.AreEqual(60, ModuleEnds.EndTrackLength(drawing), Precision);
        Assert.IsTrue(drawing.TrackElements[^1].Routes().Single().Start.IsCloseTo(moved), "The drawn track follows the joint.");
        Assert.AreEqual(new Point(500, 200), drawing.TrackElements[^1].Routes().Single().End);
        Assert.IsTrue(drawing.TrackElements.Take(2).Any(t => Math.Abs(t.TrackLength - 60) < Precision), "The straight track from the end is 60 mm.");

        document.Undo();
        Assert.AreEqual(ModuleAutoDraw.DefaultEndTrackLength, ModuleEnds.EndTrackLength(document.Current.Module.Drawing), Precision);
    }

    // The straight tracks drawn 0.2 mm off the end profile's track positions, as when the catalogue's end profile differs a
    // little from the one the module was drawn with: they are still found, and get the new length.
    [TestMethod]
    public void StraightTracksALittleOffTheTrackPositionsGetTheLength()
    {
        var content = Station();
        var shift = new Vector(0, 0.2);
        content = content with
        {
            Module = content.Module.With(m => m.Drawing = m.Drawing.With(d => d.TrackElements =
                [.. d.TrackElements.Select(t => t is FlexTrack flex ? flex.With(f => f.Path = PathDrawing.Polyline([.. Tellurian.Trains.Drawing.Editing.Modules.ModuleTrackPlan.Points(flex).Select(p => p + shift)])) : t)]))
        };

        var changed = ModuleEnds.SetEndTrackLength(5, Catalogue).Apply(content);

        Assert.IsTrue(changed.Module.Drawing.TrackElements.All(t => Math.Abs(t.TrackLength - 5) < Precision), "Both straight tracks are 5 mm.");
    }

    // With a track drawn by hand the module isn't redrawn, so the end profile is moved directly: its straight track goes
    // with it, and the drawn track joined at its inner end follows.
    [TestMethod]
    public void TheStraightTrackFollowsItsEndProfileMovedOnAModuleDrawnByHand()
    {
        var content = Station();
        var joint = InnerEnd(content, ModuleAutoDraw.DefaultEndTrackLength);
        content = content with { Module = content.Module.With(m => m.Drawing = m.Drawing.With(d => d.TrackElements = [.. d.TrackElements, Line(joint, new(500, 200))])) };
        Assert.IsFalse(ModuleRedraw.CanRedraw(content));
        var before = ModuleEnds.FromUpperEdge(content.Module.Drawing, content.Module.Drawing.Exit("W")!, Catalogue.FindEndProfile(content.Module.Drawing.Exit("W")!.EndProfile!.Id))!.Value;

        content = ModuleEnds.SetFromUpperEdge("W", before + 30, Catalogue).Apply(content);

        var drawing = content.Module.Drawing;
        var moved = InnerEnd(content, ModuleAutoDraw.DefaultEndTrackLength);
        Assert.IsFalse(moved.IsCloseTo(joint), "The end profile moved.");
        Assert.IsEmpty(ModuleGeometry.OpenTrackPositions(drawing, Catalogue.FindEndProfile), "Every end profile track has its straight track.");
        Assert.IsTrue(drawing.TrackElements[^1].Routes().Single().Start.IsCloseTo(moved), "The drawn track follows the inner end.");
    }

    // A module whose straight tracks are missing, e.g. one whose end profiles moved before the tracks followed, gets them.
    [TestMethod]
    public void MissingStraightTracksAreAdded()
    {
        var content = Station();
        content = content with { Module = content.Module.With(m => m.Drawing = m.Drawing.With(d => d.TrackElements = [])) };
        Assert.HasCount(2, ModuleGeometry.OpenTrackPositions(content.Module.Drawing, Catalogue.FindEndProfile));

        content = ModuleEnds.WithEndTracks(content, Catalogue.FindEndProfile);

        Assert.IsEmpty(ModuleGeometry.OpenTrackPositions(content.Module.Drawing, Catalogue.FindEndProfile));
        Assert.IsTrue(content.Module.Drawing.TrackElements.All(t => Math.Abs(t.TrackLength - ModuleAutoDraw.DefaultEndTrackLength) < Precision));
    }

    [TestMethod]
    public void ModuleWithThroughTracksIsNotChanged()
    {
        var module = ModuleAutoDraw.Create(new() { Name = "Line", Standard = "FREMO/H0-RE", Straight = 1000, Exits = [West, East] }, Catalogue).Module!;
        var content = ModuleFileContent.Create(module, Catalogue.FindEndProfile);
        Assert.AreSame(content, ModuleEnds.SetEndTrackLength(60, Catalogue).Apply(content));
    }
}
