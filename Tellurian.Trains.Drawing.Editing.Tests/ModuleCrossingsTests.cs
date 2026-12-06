using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Crossings marked as flat crossings, single slips or double slips, as after an import.</summary>
[TestClass]
public sealed class ModuleCrossingsTests
{
    // A horizontal track and a diagonal rising at 40° crossing it at (500, 0), as two polylines.
    private static ModuleFileContent Content() => new()
    {
        Module = new Module
        {
            Name = "Crossing",
            Drawing = new ModuleDrawing
            {
                TrackElements =
                [
                    new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new Point(0, 0), new Point(1000, 0)]) },
                    new FlexTrack { Id = 2, Path = PathDrawing.Polyline([new Point(500, 0) - Vector.FromAngle(new Angle(40), 300), new Point(500, 0) + Vector.FromAngle(new Angle(40), 300)]) },
                ],
            },
        },
    };

    private static CrossingKind Kind(ModuleFileContent content) =>
        ModuleCrossings.KindOf(content.Module.Drawing, TrackCrossings.Of(content.Module.Drawing).Single());

    [TestMethod]
    public void ACrossingIsFlatUntilMarked()
    {
        Assert.AreEqual(CrossingKind.Flat, Kind(Content()));
    }

    [TestMethod]
    public void ASingleSlipStartsInTheFirstObtuseAngleAndTheTracksStayAsDrawn()
    {
        var content = Content();

        var marked = ModuleCrossings.SetKind(0, CrossingKind.SingleSlip).Apply(content);

        var slips = marked.Module.Drawing.CrossingSlips.Single();
        Assert.AreEqual(CrossingKind.SingleSlip, Kind(marked));
        Assert.IsTrue(slips.At.IsCloseTo(new Point(500, 0), Precision));
        Assert.AreEqual(TrackCrossings.Of(content.Module.Drawing)[0].ObtuseAngles[0].Degrees, slips.Toward, Precision);
        Assert.HasCount(2, marked.Module.Drawing.TrackElements);
        Assert.HasCount(1, slips.Bars(marked.Module.Drawing));
    }

    [TestMethod]
    public void OtherSideMovesTheSlipToTheOppositeAngle()
    {
        var marked = ModuleCrossings.SetKind(0, CrossingKind.SingleSlip).Apply(Content());
        var before = marked.Module.Drawing.CrossingSlips.Single().Toward;

        var moved = ModuleCrossings.OtherSide(0).Apply(marked);

        var after = moved.Module.Drawing.CrossingSlips.Single().Toward;
        Assert.AreEqual(180, Math.Abs((new Angle(after) - new Angle(before)).Signed.Degrees), Precision);
    }

    [TestMethod]
    public void ADoubleSlipKeepsTheSideAndHasTwoBars()
    {
        var single = ModuleCrossings.OtherSide(0).Apply(ModuleCrossings.SetKind(0, CrossingKind.SingleSlip).Apply(Content()));

        var both = ModuleCrossings.SetKind(0, CrossingKind.DoubleSlip).Apply(single);

        Assert.AreEqual(CrossingKind.DoubleSlip, Kind(both));
        Assert.AreEqual(single.Module.Drawing.CrossingSlips.Single().Toward, both.Module.Drawing.CrossingSlips.Single().Toward, Precision);
        Assert.HasCount(2, both.Module.Drawing.CrossingSlips.Single().Bars(both.Module.Drawing));
        Assert.AreSame(both, ModuleCrossings.OtherSide(0).Apply(both), "a double slip has no other side");
    }

    [TestMethod]
    public void AFlatCrossingHasNoSlips()
    {
        var marked = ModuleCrossings.SetKind(0, CrossingKind.DoubleSlip).Apply(Content());

        var flat = ModuleCrossings.SetKind(0, CrossingKind.Flat).Apply(marked);

        Assert.IsEmpty(flat.Module.Drawing.CrossingSlips);
        Assert.AreEqual(CrossingKind.Flat, Kind(flat));
    }

    [TestMethod]
    public void ASlipFollowsItsCrossingWhenATrackIsMovedAndKeepsItsSide()
    {
        var document = new EditorDocument<ModuleFileContent>(ModuleCrossings.SetKind(0, CrossingKind.SingleSlip).Apply(Content()), consequences: ModuleCrossings.Follow);
        var before = document.Current.Module.Drawing.CrossingSlips.Single();
        var beforeBar = Middle(before.Bars(document.Current.Module.Drawing).Single());

        // The diagonal's upper end moved 200 mm to the right: it crosses the horizontal track further right, more steeply.
        var diagonal = ModuleTrackPlan.Points(document.Current.Module.Drawing.TrackElements.Single(t => t.Id == 2));
        document.Apply(ModuleTrackPlan.SetPoint(2, 1, diagonal[1] + new Vector(200, 0)));

        var drawing = document.Current.Module.Drawing;
        var after = drawing.CrossingSlips.Single();
        var crossing = TrackCrossings.Of(drawing).Single();
        Assert.IsTrue(after.At.IsCloseTo(crossing.At, Precision));
        Assert.IsGreaterThan(before.At.X, after.At.X);
        Assert.AreEqual(CrossingKind.SingleSlip, ModuleCrossings.KindOf(drawing, crossing));
        var afterBar = Middle(after.Bars(drawing).Single());
        Assert.IsTrue((beforeBar.Y > before.At.Y) == (afterBar.Y > after.At.Y), "still on the same side of the horizontal track");
    }

    [TestMethod]
    public void ASlipWhoseTracksNoLongerCrossIsTakenAwayAndUndoBringsItBack()
    {
        var document = new EditorDocument<ModuleFileContent>(ModuleCrossings.SetKind(0, CrossingKind.DoubleSlip).Apply(Content()), consequences: ModuleCrossings.Follow);
        var diagonal = ModuleTrackPlan.Points(document.Current.Module.Drawing.TrackElements.Single(t => t.Id == 2));

        // Both ends of the diagonal above the horizontal track: they no longer cross.
        document.Apply(ModuleTrackPlan.SetPoint(2, 0, new Point(diagonal[0].X, 50)));

        Assert.IsEmpty(TrackCrossings.Of(document.Current.Module.Drawing));
        Assert.IsEmpty(document.Current.Module.Drawing.CrossingSlips);
        document.Undo();
        Assert.HasCount(1, document.Current.Module.Drawing.CrossingSlips);
    }

    private static Point Middle((Point Start, Point End) bar) => Point.Lerp(bar.Start, bar.End, 0.5);
}
