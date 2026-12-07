using Tellurian.Trains.Drawing.Import.EndProfiles;

namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>
/// End profiles imported from the FREMO drawings in <c>TestData/EndProfiles/</c>, converted from DWG to DXF, and from
/// small drawings made here.
/// </summary>
[TestClass]
public sealed class EndProfileDxfImporterTests
{
    private const double FremoCentreHoleBelowRailTop = 69;
    private const double FremoSideHoleBelowRailTop = 83;
    private const double FremoSideHoleOffset = 180;
    private const double H0Gauge = 16.5;

    /// <summary>The radius the drawing of B96 notes for the curve up to the right of the plate.</summary>
    private const double B96ArcRadius = 547.4;

    [TestMethod]
    public void B96HasThePlateOfItsDrawingAndTheScrewHolesOfTheCatalogue()
    {
        var profile = Imported("B96_NA.dxf");
        var catalogue = RegistryCatalogue.H0("B96L");

        var plate = profile.Plate!;
        var expected = PlateShape.From(catalogue)!;
        Assert.AreEqual(expected.Left, plate.Left, DrawingRounding);
        Assert.AreEqual(expected.Right, plate.Right, DrawingRounding);
        Assert.AreEqual(expected.Bottom, plate.Bottom, DrawingRounding);
        // Up to the arc, as the drawing's measures give it; the catalogue's, drawn by hand, has its left slope 1 mm off and its arc another centre.
        Point[] measured = [new(-250, -62), new(-61, -34), new(-35, -8), new(-24, -8), new(-20, -4), new(20, -4), new(24, -8), new(35, -8), new(45, -18), new(55, -18), new(60, -13)];
        for (var i = 0; i < measured.Length; i++)
            Assert.IsTrue(plate.UpperEdge[i].IsCloseTo(measured[i], DrawingRounding), $"Corner {i} is {plate.UpperEdge[i]}, not {measured[i]}.");
        var arc = plate.Edge.Segments.OfType<ArcSegment>().MaxBy(a => a.Radius)!;
        Assert.AreEqual(B96ArcRadius, arc.Radius, DrawingRounding, "The radius the drawing gives.");
        Assert.AreEqual(0, profile.Tracks.Single().Offset, Precision);
        static IEnumerable<Point> Centres(EndProfile p) => p.ScrewHoles.Select(h => h.Center).OrderBy(c => c.X).ThenBy(c => c.Y);
        Assert.AreSequenceEqual(Centres(catalogue), Centres(profile));
    }

    [TestMethod]
    public void TheArcsOfThePlateAreKeptAsArcs()
    {
        var plate = Imported("B96_NA.dxf").Plate!;

        Assert.AreEqual(2, plate.Segments.Count(s => s.Kind == PlateSegmentKind.Arc));
    }

    [TestMethod]
    public void ADoubleTrackBedGetsTwoTracksTheUsualDistanceApartAndAHighPlateItsLowerHoles()
    {
        var result = Import("2B00_HA.dxf");
        var profile = result.EndProfile!;

        var offsets = profile.Tracks.Select(t => t.Offset).ToList();
        Assert.AreSequenceEqual([-23.0, 23.0], offsets);
        // FREMO has a screw hole under each track.
        foreach (var offset in offsets)
            Assert.Contains(h => h.Center.IsCloseTo(new Point(offset, -FremoCentreHoleBelowRailTop), Precision), profile.ScrewHoles, $"A hole under the track at {offset}.");
        Assert.HasCount(10, profile.ScrewHoles);
        Assert.AreEqual(546, profile.Plate!.Width, Precision);
        Assert.Contains(f => f.Code == ImportFindingCode.TrackSpacingAssumed, result.Findings);
        Assert.AreEqual(1, result.Findings.Single(f => f.Code == ImportFindingCode.OpeningsIgnored).Count, "The cable hole.");
    }

    [TestMethod]
    public void DrawnRailsGiveRailTopAndGauge()
    {
        var result = Import("B02_HA.dxf");
        var profile = result.EndProfile!;

        var track = profile.Tracks.Single();
        Assert.AreEqual(0, track.Offset, Precision);
        Assert.AreEqual(H0Gauge, track.Gauges.Single(), Precision);
        Assert.IsNull(profile.TrackHeight, "The drawn track is as high as the default.");
        Assert.DoesNotContain(f => f.Code == ImportFindingCode.RailTopAssumed, result.Findings);
        // The drawing says rail top is 199 mm above the bottom of the plate.
        Assert.AreEqual(-199, profile.Plate!.Bottom, Precision);
        Assert.Contains(h => h.Center.IsCloseTo(new Point(0, -FremoCentreHoleBelowRailTop), Precision), profile.ScrewHoles);
    }

    [TestMethod]
    public void TheBedOfATrackRailsArentDrawnOnIsTheDefaultTrackHeightBelowRailTop()
    {
        var result = Import("B96_NA.dxf");
        var profile = result.EndProfile!;

        Assert.Contains(f => f.Code == ImportFindingCode.RailTopAssumed, result.Findings);
        Assert.IsTrue(profile.Plate!.IsLevel(-20, 20, -TrackCrossSection.DefaultHeight, DrawingRounding));
        Assert.Contains(h => h.Center.IsCloseTo(new Point(-FremoSideHoleOffset, -FremoSideHoleBelowRailTop), Precision), profile.ScrewHoles);
        Assert.IsEmpty(result.Findings.Where(f => f.Code == ImportFindingCode.EndProfileProblem));
    }

    [TestMethod]
    public void ARecessInTheBottomAndALargeCircleAreLeftOut()
    {
        var result = Import("Alp_10.dxf");
        var profile = result.EndProfile!;

        Assert.AreEqual(400, profile.Plate!.Width, Precision);
        Assert.AreEqual(2, result.Findings.Single(f => f.Code == ImportFindingCode.OpeningsIgnored).Count, "The cable passage in the bottom and the optional cable hole.");
        Assert.HasCount(4, profile.ScrewHoles);
        Assert.IsTrue(profile.ScrewHoles.All(h => h.Diameter <= ImportTolerances.MaxScrewHoleDiameter));
        Assert.AreEqual(-50, profile.Tracks.Single().Offset, Precision);
    }

    [TestMethod]
    public void ARectangleWithARaisedTrackBedIsAnEndProfile()
    {
        // A plate 400 wide and 100 high, with a track bed 40 wide raised 5 at its middle, and a screw hole.
        var dxf = TestDxf.Entities(
            TestDxf.Polyline(isClosed: true, (0, 0, 0), (400, 0, 0), (400, 100, 0), (220, 100, 0), (220, 105, 0), (180, 105, 0), (180, 100, 0), (0, 100, 0)),
            TestDxf.Circle(200, 40, 6),
            TestDxf.Circle(200, 40, 6));

        var profile = EndProfileDxfImporter.Import(dxf, "Test").EndProfile!;

        Assert.AreEqual("Test", profile.Designation, StringComparer.Ordinal);
        Assert.AreEqual("H0", profile.Scale, StringComparer.Ordinal);
        Assert.AreEqual(0, profile.Tracks.Single().Offset, Precision);
        Assert.AreEqual(-(105 + TrackCrossSection.DefaultHeight), profile.Plate!.Bottom, Precision);
        Assert.AreEqual(new ScrewHole(new Point(0, 40 - 105 - TrackCrossSection.DefaultHeight), 12), profile.ScrewHoles.Single(), "The same circle drawn twice is one hole.");
    }

    [TestMethod]
    public void AFlatPlateHasNoTracks()
    {
        var dxf = TestDxf.Entities(TestDxf.Polyline(isClosed: true, (0, 0, 0), (400, 0, 0), (400, 100, 0), (0, 100, 0)));

        var result = EndProfileDxfImporter.Import(dxf, "Flat");

        Assert.IsNull(result.EndProfile);
        Assert.Contains(f => f.Code == ImportFindingCode.NoTrackBed, result.Findings);
    }

    [TestMethod]
    public void LinesThatDontCloseAreNoEndPlate()
    {
        var dxf = TestDxf.Entities(TestDxf.Line(0, 0, 400, 0), TestDxf.Line(400, 0, 400, 100));

        var result = EndProfileDxfImporter.Import(dxf, "Open");

        Assert.IsNull(result.EndProfile);
        Assert.Contains(f => f.Code == ImportFindingCode.NoEndPlate, result.Findings);
    }

    private static EndProfile Imported(string name) =>
        Import(name).EndProfile ?? throw new AssertFailedException($"{name} gave no end profile: {string.Join(' ', Import(name).Findings)}");

    private static EndProfileImportResult Import(string name)
    {
        using var stream = SampleDrawings.Open(name);
        return EndProfileDxfImporter.Import(stream, Path.GetFileNameWithoutExtension(name));
    }
}
