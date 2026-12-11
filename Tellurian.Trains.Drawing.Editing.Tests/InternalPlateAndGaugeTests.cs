using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// An end plate marked internal, joining a particular other module without an end profile (as the oblique plate of Idån's
/// terminus), and the gauges of a drawn track: standard, narrow, or mixed on three rails.
/// </summary>
[TestClass]
public sealed class InternalPlateAndGaugeTests
{
    private const double PlateWidth = 300;
    private const double Length = 1000;

    private static readonly Catalogue Catalogue = Catalogue.Empty;
    private static readonly ModuleStandard H0Standard = new() { Id = Guid.NewGuid(), ShortName = "FREMO/H0-RE", Scale = new Scale { ShortName = "H0", Denominator = 87 } };

    [TestMethod]
    public void AnInternalPlateGetsAnExitWithoutEndProfileAndIsNoLongerMissingOne()
    {
        var content = Content();
        Assert.HasCount(2, content.Module.Drawing.PlatesWithoutEndProfile());

        content = ModuleEnds.SetInternalPlate(2, true, Catalogue).Apply(content);

        var drawing = content.Module.Drawing;
        Assert.IsTrue(drawing.EndPlate(2)!.IsInternal);
        var exit = drawing.ExitsOn(2).Single();
        Assert.IsNull(exit.EndProfile);
        Assert.IsTrue(exit.Pose.IsCloseTo(drawing.EndPlate(2)!.ExitPose(0)), "Centred on the plate.");
        CollectionAssert.AreEqual(new[] { 1 }, drawing.PlatesWithoutEndProfile().Select(p => p.Id).ToArray());
    }

    [TestMethod]
    public void AnUnmarkedInternalPlateLosesItsExitWithoutEndProfile()
    {
        var content = ModuleEnds.SetInternalPlate(2, true, Catalogue).Apply(Content());

        content = ModuleEnds.SetInternalPlate(2, false, Catalogue).Apply(content);

        Assert.IsFalse(content.Module.Drawing.EndPlate(2)!.IsInternal);
        Assert.IsEmpty(content.Module.Drawing.ExitsOn(2));
    }

    [TestMethod]
    public void ANarrowGaugeTrackIsGivenItsGauge()
    {
        var content = Content();

        content = ModuleTrackPlan.SetGauge(1, 12, hasIt: true).Apply(content);
        content = ModuleTrackPlan.SetGauge(1, 16.5, hasIt: false).Apply(content);

        CollectionAssert.AreEqual(new[] { 12.0 }, Track(content).Gauges);
        Assert.IsTrue(TrackGauges.IsNarrow(Track(content), H0Standard.Scale));
    }

    [TestMethod]
    public void TwoGaugesMakeAMixedGaugeTrackAndTheStandardAloneStatesNone()
    {
        var content = ModuleTrackPlan.SetGauge(1, 12, hasIt: true).Apply(Content());
        CollectionAssert.AreEqual(new[] { 12.0, 16.5 }, Track(content).Gauges, "Standard gauge and H0m on three rails.");
        Assert.IsTrue(TrackGauges.IsMixed(Track(content)));

        content = ModuleTrackPlan.SetGauge(1, 12, hasIt: false).Apply(content);
        Assert.IsNull(Track(content).Gauges);

        Assert.AreSame(content, ModuleTrackPlan.SetGauge(1, 16.5, hasIt: false).Apply(content), "A track keeps at least one gauge.");
    }

    [TestMethod]
    public void AGivenGaugeReplacesTheLegacyNarrowGaugeMark()
    {
        var content = Content();
        content = content with { Module = content.Module.With(m => m.Drawing.TrackElements[0].IsNarrowGauge = true) };

        content = ModuleTrackPlan.SetGauge(1, 16.5, hasIt: true).Apply(content);

        CollectionAssert.AreEqual(new[] { 12.0, 16.5 }, Track(content).Gauges, "Read as H0m, now mixed with standard gauge.");
        Assert.IsFalse(Track(content).IsNarrowGauge);
    }

    private static TrackElement Track(ModuleFileContent content) => content.Module.Drawing.TrackElements.Single(t => t.Id == 1);

    /// <summary>A straight H0 module with end plates without end profiles and one straight track between them.</summary>
    private static ModuleFileContent Content()
    {
        var left = new ModuleEndPlate { Id = 1, Pose = new Pose(Point.Origin, Angle.Half), Width = PlateWidth };
        var right = new ModuleEndPlate { Id = 2, Pose = new Pose(new Point(Length, 0), Angle.Zero), Width = PlateWidth };
        var drawing = new ModuleDrawing
        {
            EndPlates = [left, right],
            Sides =
            [
                new ModuleSide { FromPlate = 1, ToPlate = 2, Mode = SideMode.Custom, Path = PathDrawing.Polyline([left.RightCorner, right.LeftCorner]) },
                new ModuleSide { FromPlate = 2, ToPlate = 1, Mode = SideMode.Custom, Path = PathDrawing.Polyline([right.RightCorner, left.LeftCorner]) },
            ],
            TrackElements = [new StraightTrack { Id = 1, Start = Pose.Origin, Length = Length }],
        };
        return new ModuleFileContent { Module = new Module { Name = "Idån", Standard = H0Standard, Drawing = drawing } };
    }
}
