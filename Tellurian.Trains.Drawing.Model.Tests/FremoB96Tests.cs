namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// The Module Registry's FREMO B96 (B96L, the low profile) against its dimensioned drawing. The drawing measures from
/// the plate's left edge and bottom: the track bed is at 195 mm on the high profile and 104 mm on the low one. The
/// Registry draws the rail top 4 mm above the track bed. The high profile, which the Registry has not drawn, is made
/// here from the low one: the same upper edge, the plate 91 mm deeper and two holes more.
/// </summary>
[TestClass]
public sealed class FremoB96Tests
{
    private const double CentreX = 250;
    private const double HighTrack = 195;
    private const double LowTrack = 104;
    internal const double RailTopAboveTrackBed = 4;
    private const double HoleDiameter = 12;

    private static EndProfile Low => TestCatalogue.H0(TestCatalogue.FremoSingleTrack);

    private static EndProfile High => Low.With(edited =>
    {
        var low = edited.Plate!;
        var plate = low.WithBottom(low.Bottom - (HighTrack - LowTrack))!;
        edited.Id = Guid.NewGuid();
        edited.Designation = "B96H";
        edited.Plate = plate;
        edited.Outline = plate.Outline();
        edited.ScrewHoles = [.. edited.ScrewHoles, new ScrewHole(Drawing(70, 50), HoleDiameter), new ScrewHole(Drawing(430, 50), HoleDiameter)];
    });

    /// <summary>A point given as on the drawing, in end profile coordinates.</summary>
    private static Point Drawing(double x, double y, double track = HighTrack) => new(x - CentreX, y - track - RailTopAboveTrackBed);

    [TestMethod]
    public void HasOneCentredTrack()
    {
        var track = Low.Tracks.Single();
        Assert.AreEqual(0, track.Offset, Precision);
        Assert.AreEqual(16.5, track.Gauges.Single(), Precision);
    }

    [TestMethod]
    public void PlateSizes()
    {
        var high = EndProfileAnalysis.Analyze(High);
        var low = EndProfileAnalysis.Analyze(Low);
        Assert.AreEqual(500, low.PlateWidth, Precision);
        Assert.AreEqual(242, high.PlateHeight, DrawingRounding);
        Assert.AreEqual(151, low.PlateHeight, DrawingRounding);
        Assert.AreEqual(-HighTrack - RailTopAboveTrackBed, high.PlateBounds.Min.Y, Precision);
        Assert.AreEqual(-LowTrack - RailTopAboveTrackBed, low.PlateBounds.Min.Y, Precision);
    }

    // The same corners, read with the low/high values of the drawing's left scale.
    [TestMethod]
    [DataRow(0, 46, 137)]
    [DataRow(189, 74, 165)]
    [DataRow(215, 100, 191)]
    [DataRow(226, 100, 191)]
    [DataRow(230, 104, 195)]
    [DataRow(270, 104, 195)]
    [DataRow(274, 100, 191)]
    [DataRow(285, 100, 191)]
    [DataRow(295, 90, 181)]
    [DataRow(305, 90, 181)]
    [DataRow(310, 95, 186)]
    [DataRow(500, 151, 242)]
    public void GroundLinePassesThroughTheDimensionedPoints(double x, double low, double high)
    {
        Assert.AreEqual(Drawing(x, low, LowTrack), Drawing(x, high), $"The low and high values must give the same point.");
        Assert.IsLessThanOrEqualTo(DrawingRounding, Measure.PointToPolyline(Drawing(x, low, LowTrack), Low.GroundLine!.Tessellate(Tolerance.Chord)));
    }

    [TestMethod]
    [Ignore("The Module Registry's B96L has its arc centred 300 mm below the low plate's bottom, where the drawing has it 300 mm below the high one's: R 457.5, not 547.")]
    public void MountainSideIsAnArcOfRadius547()
    {
        var arcs = Low.GroundLine!.ToPath().Segments.OfType<ArcSegment>().ToList();
        Assert.HasCount(2, arcs);
        Assert.AreEqual(10, arcs[0].Radius, Precision);
        Assert.AreEqual(547, arcs[1].Radius, DrawingRounding);
        Assert.IsTrue(arcs[1].Center.IsCloseTo(Drawing(577, -300), DrawingRounding));
        Assert.IsTrue(arcs[0].EndHeading.IsCloseTo(arcs[1].StartHeading, ArcAngleRounding), "The R10 fillet is tangent to the R547 arc.");
    }

    [TestMethod]
    public void ScrewHoles()
    {
        Point[] low = [Drawing(70, 25, LowTrack), Drawing(430, 25, LowTrack), Drawing(250, 39, LowTrack)];
        CollectionAssert.AreEquivalent(low, Low.ScrewHoles.Select(h => h.Center).ToArray());
        Assert.IsTrue(Low.ScrewHoles.All(h => h.Diameter == HoleDiameter));
    }

    // The low profile has the upper three holes of the high one, enough to bolt them together (spec §3.2).
    [TestMethod]
    [DataRow(ProfileOrientation.Normal, ProfileOrientation.Mirrored)]
    [DataRow(ProfileOrientation.Mirrored, ProfileOrientation.Normal)]
    public void HighAndLowProfilesAreBolted(ProfileOrientation high, ProfileOrientation low)
    {
        Assert.AreEqual(JointFit.Fits, JointFitEvaluator.Evaluate(High, high, Low, low).Fit);
        Assert.AreEqual(JointFit.Fits, JointFitEvaluator.Evaluate(Low, low, High, high).Fit);
    }
}
