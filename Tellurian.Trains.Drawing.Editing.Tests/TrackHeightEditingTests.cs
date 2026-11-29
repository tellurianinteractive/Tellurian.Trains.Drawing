using Tellurian.Trains.Drawing.Editing.EndProfiles;
using Tellurian.Trains.Drawing.Model.EndProfiles;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// Changing track heights: rail top stays at Y = 0, the plate stays, and only the level segment of the plate's upper
/// edge that a track rests on moves with its track bed.
/// </summary>
[TestClass]
public sealed class TrackHeightEditingTests
{
    private const double Bottom = -108;

    /// <summary>A 500 mm plate with its top at the default track bed, 4 mm below rail top, and one centred track.</summary>
    private static EndProfile Level() => EndProfileTemplate.Create(new()
    {
        Designation = "LEVEL",
        Scale = "H0",
        PlateWidth = 500,
        PlateTop = -TrackCrossSection.DefaultHeight,
        PlateBottom = Bottom,
        Gauge = 16.5,
    });

    /// <summary>Landscape 20 mm below rail top at the sides, the track bed between x −40 and 40, slopes between.</summary>
    private static EndProfile Embankment() => Level().With(p =>
    {
        p.Plate = new PlateShape([new(-250, -20), new(-60, -20), new(-40, -4), new(40, -4), new(60, -20), new(250, -20)], Bottom);
        p.Outline = p.Plate.Outline();
        p.GroundLine = p.Plate.GroundLine();
    });

    [TestMethod]
    public void TheProfilesTrackHeightMovesTheWholeTrackBedSegment()
    {
        var changed = EndProfileCommands.SetDefaultTrackHeight(5).Apply(Level());

        var plate = PlateShape.From(changed)!;
        Assert.AreEqual(5, changed.TrackHeight);
        Assert.AreEqual(-5, plate.UpperEdge[0].Y, Precision);
        Assert.AreEqual(-5, plate.UpperEdge[^1].Y, Precision);
        Assert.AreEqual(Bottom, plate.Bottom, Precision);
        Assert.IsEmpty(EndProfileValidation.Validate(changed));
    }

    [TestMethod]
    public void TheDefaultTrackHeightIsStoredAsNone()
    {
        var changed = EndProfileCommands.SetDefaultTrackHeight(TrackCrossSection.DefaultHeight).Apply(EndProfileCommands.SetDefaultTrackHeight(5).Apply(Level()));

        Assert.IsNull(changed.TrackHeight);
        Assert.AreEqual(-TrackCrossSection.DefaultHeight, PlateShape.From(changed)!.UpperEdge[0].Y, Precision);
    }

    [TestMethod]
    public void OnlyTheSegmentTheTrackRestsOnMoves()
    {
        var before = PlateShape.From(Embankment())!;

        var changed = EndProfileCommands.SetTrackHeight(0, 6).Apply(Embankment());

        var plate = PlateShape.From(changed)!;
        Assert.AreEqual(6, changed.Tracks[0].Height);
        Assert.AreEqual(new Point(-40, -6), plate.UpperEdge[2]);
        Assert.AreEqual(new Point(40, -6), plate.UpperEdge[3]);
        Assert.AreEqual(before.UpperEdge[1], plate.UpperEdge[1]);
        Assert.AreEqual(before.UpperEdge[4], plate.UpperEdge[4]);
        Assert.IsEmpty(EndProfileValidation.Validate(changed));
    }

    [TestMethod]
    public void APlateThatIsNotAtTheTrackBedStaysAndIsWarnedAbout()
    {
        var notAtBed = Level().With(p => p.Outline = PathDrawing.Polyline([new(-250, Bottom), new(250, Bottom), new(250, -10), new(-250, -10)], isClosed: true));

        var changed = EndProfileCommands.SetDefaultTrackHeight(5).Apply(notAtBed);

        Assert.AreEqual(-10, PlateShape.From(changed)!.UpperEdge[0].Y, Precision);
        Assert.AreEqual(EndProfileProblemCode.TrackNotOnPlate, EndProfileValidation.Validate(changed).Single().Code);
    }

    [TestMethod]
    public void AnOldDrawingWithoutTrackHeightsHasTheDefault()
    {
        var old = Level();

        Assert.IsNull(old.TrackHeight);
        Assert.AreEqual(TrackCrossSection.DefaultHeight, old.TrackHeightOf(old.Tracks[0]), Precision);
        Assert.AreEqual(-Bottom - TrackCrossSection.DefaultHeight, -PlateShape.From(old)!.Bottom - old.DefaultTrackHeight, Precision);
    }
}
