using System.Text;
using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Models.Drawings.Json;

namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>
/// Module drawings imported from the DXF files in <c>TestData/</c>, exported from SketchUp as 2D drawings: their outlines,
/// end plates, sections, work areas and tracks.
/// </summary>
[TestClass]
public sealed class ModuleImporterTests
{
    private const double MmmDoubleTrackSpacing = 57;
    private static readonly string[] MmmDoubleTrack337 = ["2F337", "2S337"];

    [TestMethod]
    [DataRow(SampleDrawings.Munkerod)]
    [DataRow(SampleDrawings.Trangvik)]
    [DataRow(SampleDrawings.Rotebro)]
    [DataRow(SampleDrawings.RotebroKombiterminal)]
    [DataRow(SampleDrawings.Kristineberg)]
    [DataRow(SampleDrawings.KristinebergVastra)]
    public void ImportedModuleHasAClosedOutlineCutIntoSectionsAndPlatesWithoutEndProfiles(string name)
    {
        var drawing = SampleDrawings.Module(name).Drawing;

        var outline = ModuleGeometry.Outline(drawing, _ => null);

        Assert.IsNotNull(outline);
        var area = Math.Abs(outline.Tessellate().SignedArea);
        var sections = drawing.Sections.Sum(s => Math.Abs(s.Outline.Tessellate().SignedArea));
        Assert.AreEqual(area, sections, area * Precision, "The sections cover the outline.");
        Assert.HasCount(drawing.EndPlates.Count, drawing.Sides);
        Assert.IsEmpty(drawing.Exits, "End profiles are given after the import.");
        Assert.IsNotEmpty(drawing.TrackElements.OfType<FlexTrack>());
        Assert.IsTrue(drawing.TrackElements.Where(e => e is not (BufferStop or Turntable)).All(ModuleTrackPlan.IsPolyline), "Tracks are polylines the editor can edit.");
    }

    [TestMethod]
    [DataRow(SampleDrawings.Munkerod)]
    [DataRow(SampleDrawings.Trangvik)]
    [DataRow(SampleDrawings.Rotebro)]
    [DataRow(SampleDrawings.RotebroKombiterminal)]
    [DataRow(SampleDrawings.Kristineberg)]
    [DataRow(SampleDrawings.KristinebergVastra)]
    public void TracksMeetAsTurnoutsAndCrossTheWayTheEditorDrawsThem(string name)
    {
        var problems = TrackPlanCheck.Problems(SampleDrawings.Module(name).Drawing, _ => null, FitTolerances.Default.Joint);

        Assert.IsEmpty(problems.Where(p => p.Code is TrackPlanProblemCode.TooManyTracksMeet or TrackPlanProblemCode.NotATurnout).Select(p => $"{p.Code} at {p.At}"));
    }

    [TestMethod]
    public void MunkerodsCrossingsCanBeSelectedAndItsTracksHaveOnlyTheirCorners()
    {
        var drawing = SampleDrawings.Module(SampleDrawings.Munkerod).Drawing;

        // The diagonals of its crossovers cross other tracks, and each other between the double crossovers.
        Assert.IsGreaterThanOrEqualTo(9, TrackCrossings.Of(drawing).Count);
        // A straight track through the station is one line from end to end, not cut where others cross it.
        Assert.Contains(t => ModuleTrackPlan.Points(t).Count == 2 && Math.Abs(t.TrackLength - 9000) <= DrawingRounding, drawing.TrackElements);
    }

    [TestMethod]
    public void AStraightAndACurveGetAMainPathThatTheTrackFollows()
    {
        var main = new PathBuilder(Pose.Origin).Straight(400).Curve(2000, 30).Build();
        List<Point> right = [.. main.Offset(-250).Tessellate(0.1).Points], left = [.. main.Offset(250).Tessellate(0.1).Points];
        List<Point> outline = [.. right, .. Enumerable.Reverse(left), right[0]];
        var drawing = new CadDrawing { Lines = [.. LinesOf(outline), .. LinesOf([.. main.Tessellate(0.1).Points])] };

        var module = ModuleImporter.Import(drawing, "Curve").Module!;

        var dimensions = ModuleRegistryDimensions.From(module.Drawing, _ => null);
        Assert.AreEqual(ModuleShape.Regular, dimensions.Shape);
        Assert.AreEqual(400, dimensions.Straight!.Value, 5);
        Assert.AreEqual(2000, dimensions.Radius!.Value, 20);
        Assert.AreEqual(30, dimensions.Angle!.Value, 0.1);
        Assert.IsNotNull(module.Drawing.MainPath);

        static IEnumerable<CadLine> LinesOf(List<Point> points) => points.Zip(points.Skip(1), (from, to) => new CadLine(from, to, "0"));
    }

    [TestMethod]
    public void MunkerodIsAStraightStationOfTenSections()
    {
        var result = SampleDrawings.Import(SampleDrawings.Munkerod);
        var drawing = result.Module!.Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.IsTrue(drawing.EndPlates.TrueForAll(p => Math.Abs(p.Width - 546) <= DrawingRounding));
        Assert.Contains(p => p.Pose.Position.IsCloseTo(Point.Origin, DrawingRounding), drawing.EndPlates);
        Assert.Contains(p => p.Pose.Position.IsCloseTo(new Point(9000, 0), DrawingRounding), drawing.EndPlates);
        Assert.HasCount(10, drawing.Sections);
        Assert.AreEqual(9000, drawing.MainPath!.ToPath().Length, DrawingRounding, "A straight main path from plate to plate.");
        Assert.HasCount(1, drawing.OperatorSpaces, "The work area beside the module.");
        Assert.HasCount(1, drawing.TrackElements.OfType<BufferStop>(), "The track that ends 25 mm before the edge.");
        Assert.AreEqual(3, result.Findings.Single(f => f.Code == ImportFindingCode.EntitiesIgnored).Count, "The measures' texts.");
        Assert.Contains(f => f.Code == ImportFindingCode.ShapesRemoved, result.Findings, "The title.");
    }

    [TestMethod]
    public void TrangvikEndsTheLineWithATurntable()
    {
        var result = SampleDrawings.Import(SampleDrawings.Trangvik);
        var drawing = result.Module!.Drawing;

        Assert.AreEqual(500, drawing.EndPlates.Single().Width, DrawingRounding);
        Assert.HasCount(1, drawing.Sides);
        Assert.HasCount(2, drawing.Sections);
        Assert.HasCount(1, drawing.OperatorSpaces);
        // A turntable for locomotives up to 16.7 m in H0, with a track through it: the track ends on its rim on both sides.
        var turntable = drawing.TrackElements.OfType<Turntable>().Single();
        Assert.AreEqual(192, turntable.Diameter, TurntableRounding);
        Assert.IsNotNull(result.Findings.Single(f => f.Code == ImportFindingCode.TurntableDrawn).At);
        Assert.DoesNotContain(ImportFindingCode.PossibleTurntable, result.Findings.Select(f => f.Code));
        var onRim = drawing.TrackElements.OfType<FlexTrack>().SelectMany(t => ModuleTrackPlan.Points(t)).Count(p => turntable.IsOnRim(p, ImportTolerances.EdgeDistance));
        Assert.AreEqual(2, onRim, "The track through the turntable ends on its rim on each side.");
        Assert.DoesNotContain(b => turntable.IsOnRim(b.Pose.Position, ImportTolerances.EdgeDistance), drawing.TrackElements.OfType<BufferStop>(), "No buffer stops on the rim.");
        Assert.HasCount(8, drawing.TrackElements.OfType<BufferStop>(), "Every other track end inside the module, but on the rim, has a buffer stop.");
    }

    [TestMethod]
    public void RotebroCurvesWithItsWorkAreaInside()
    {
        var drawing = SampleDrawings.Module(SampleDrawings.Rotebro).Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.IsTrue(drawing.EndPlates.TrueForAll(p => Math.Abs(p.Width - 480) <= DrawingRounding));
        Assert.HasCount(4, drawing.Sections);
        Assert.HasCount(1, drawing.OperatorSpaces, "Not the space between the edges of the module and of its work area, drawn as two lines.");
        // The left end: a double track 57 mm apart, and the single track to the terminal 133 mm from it.
        var left = TrackEnds(drawing, Point.Origin);
        Assert.HasCount(3, left);
        Assert.AreEqual(-90, left[0], DrawingRounding);
        Assert.AreEqual(43, left[1], DrawingRounding);
        Assert.AreEqual(100, left[2], DrawingRounding);
        var right = EndProfileFitting.TrackEnds(drawing, drawing.EndPlates.Single(p => !p.Pose.Position.IsCloseTo(Point.Origin, DrawingRounding)));
        Assert.HasCount(2, right);
        Assert.AreEqual(MmmDoubleTrackSpacing, right[1] - right[0], DrawingRounding);
    }

    [TestMethod]
    public void RotebroKombiterminalHasStubTracksAndTextOverItsTracks()
    {
        var result = SampleDrawings.Import(SampleDrawings.RotebroKombiterminal);
        var drawing = result.Module!.Drawing;

        Assert.IsTrue(drawing.EndPlates.TrueForAll(p => Math.Abs(p.Width - 600) <= DrawingRounding));
        Assert.HasCount(3, drawing.Sections);
        Assert.HasCount(1, drawing.OperatorSpaces);
        var stops = drawing.TrackElements.OfType<BufferStop>().ToList();
        Assert.HasCount(4, stops, "The four stub tracks end before the left end.");
        Assert.IsTrue(stops.TrueForAll(s => s.Pose.Position.X > ImportTolerances.EdgeDistance));
        Assert.Contains(f => f.Code == ImportFindingCode.TracksJoinedAcrossText, result.Findings, "The title hides the tracks behind it.");
        // The right end meets Rotebro's left end: the double track and the single track 133 mm from it.
        var right = TrackEnds(drawing, new Point(4800, 0));
        Assert.HasCount(3, right);
        Assert.AreEqual(MmmDoubleTrackSpacing, right[1] - right[0], DrawingRounding);
        Assert.AreEqual(133, right[2] - right[1], DrawingRounding);
    }

    [TestMethod]
    public void KristinebergVastraHasARectangleAndAStripAndATwoPartWorkArea()
    {
        var drawing = SampleDrawings.Module(SampleDrawings.KristinebergVastra).Drawing;

        Assert.HasCount(3, drawing.EndPlates);
        Assert.HasCount(4, drawing.Sections);
        Assert.HasCount(2, drawing.OperatorSpaces, "A line divides the work area in two.");
    }

    [TestMethod]
    public void KristinebergAndItsExtensionAreOneModuleWithAJointBetween()
    {
        var drawing = SampleDrawings.Module(SampleDrawings.Kristineberg).Drawing;

        // Kristineberg is on a branch line; the main line passes beside the station, through the box on its outer side,
        // and leaves the module at the box's edge: four end plates, the station's edge across the box being a section joint.
        Assert.HasCount(4, drawing.EndPlates);
        Assert.HasCount(4, drawing.Sections);
        Assert.HasCount(1, drawing.OperatorSpaces);
    }

    [TestMethod]
    public void RotebroGetsItsMmmEndProfilesAndTheSingleTrackStaysWithout()
    {
        // Imported anew, since the end profiles are added to it.
        using var dxf = SampleDrawings.Open(SampleDrawings.Rotebro);
        var content = new ModuleFileContent { Module = ModuleImporter.Import(dxf, "Rotebro").Module! };
        var catalogue = RegistryCatalogue.Instance;
        var candidates = catalogue.EndProfiles.Where(p => string.Equals(p.Scale, "H0", StringComparison.Ordinal)).ToList();
        var mmm337 = RegistryCatalogue.H0("2F337");

        foreach (var plate in content.Module.Drawing.EndPlates)
        {
            var fits = EndProfileFitting.Fits(content.Module.Drawing, plate.Id, candidates, content.FindEndProfile);
            CollectionAssert.IsSubsetOf(MmmDoubleTrack337, fits.Where(f => f.Tracks.Count == 2 && f.IsWithinPlate).Select(f => f.Profile.Designation).ToArray());
            content = ModuleEnds.AddFittedEndProfile(plate.Id, fits.First(f => f.Profile.Id == mmm337.Id), catalogue).Apply(content);
        }

        var drawing = content.Module.Drawing;
        Assert.HasCount(2, drawing.Exits);
        var left = drawing.EndPlates.Single(p => p.Pose.Position.IsCloseTo(Point.Origin, DrawingRounding));
        Assert.AreEqual(-90, EndProfileFitting.FreeTrackEnds(drawing, left.Id, content.FindEndProfile).Single(), DrawingRounding);
        Assert.IsEmpty(EndProfileFitting.FreeTrackEnds(drawing, drawing.EndPlates.Single(p => p.Id != left.Id).Id, content.FindEndProfile));
    }

    [TestMethod]
    public void ABinaryDxfFileIsntRead()
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes("AutoCAD Binary DXF\r\n\u001a\0"));

        var result = ModuleImporter.Import(stream, "Binary");

        Assert.IsNull(result.Module);
        Assert.AreEqual(ImportFindingCode.UnreadableFile, result.Findings.Single().Code);
    }

    [TestMethod]
    public void ADrawingWithoutAClosedOutlineGivesNoModule()
    {
        var result = ModuleImporter.Import(DxfReader.Parse(TestDxf.Entities(TestDxf.Line(0, 0, 1000, 0))), "Line");

        Assert.IsNull(result.Module);
        Assert.Contains(f => f.Code == ImportFindingCode.NoOutline, result.Findings);
    }

    [TestMethod]
    public void ADrawingWhereNoTrackReachesTheEdgeGivesNoModule()
    {
        // A box with a track that ends inside it at both ends.
        var dxf = TestDxf.Entities(
            TestDxf.Line(0, 0, 1000, 0), TestDxf.Line(1000, 0, 1000, 500), TestDxf.Line(1000, 500, 0, 500), TestDxf.Line(0, 500, 0, 0),
            TestDxf.Line(100, 250, 900, 250));

        var result = ModuleImporter.Import(DxfReader.Parse(dxf), "Box");

        Assert.IsNull(result.Module);
        Assert.Contains(f => f.Code == ImportFindingCode.NoTrackAtEdge, result.Findings);
    }

    [TestMethod]
    public void APlainLineModuleHasItsTrackFromEndToEnd()
    {
        // A box with one straight track from end to end: no turnouts or buffer stops tell that it is a track.
        var dxf = TestDxf.Entities(
            TestDxf.Line(0, 0, 1000, 0), TestDxf.Line(1000, 0, 1000, 500), TestDxf.Line(1000, 500, 0, 500), TestDxf.Line(0, 500, 0, 0),
            TestDxf.Line(0, 250, 1000, 250));

        var drawing = ModuleImporter.Import(DxfReader.Parse(dxf), "Line").Module!.Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.AreEqual(1000, drawing.TrackElements.OfType<FlexTrack>().Single().TrackLength, Precision);
        Assert.IsEmpty(drawing.OperatorSpaces);
        var measures = ModuleMeasurement.Derive(drawing, _ => null);
        Assert.AreEqual(1000, measures.Straight!.Value, Precision, "Measured along the main path from plate to plate.");
        Assert.AreEqual(500, measures.Width!.Value, Precision);
        Assert.IsNull(measures.Radius);
    }

    [TestMethod]
    public void ACurvedTrackBendingWhereADividerCrossesItIsStillATrack()
    {
        // A box cut in two sections by a divider, with a track that bends 2° where the divider crosses it, as a curve drawn
        // with straight segments that SketchUp splits where the divider meets it (TP Kurva 1, Margarin, Kurvan).
        var rise = 500 * Math.Tan(2 * Math.PI / 180);
        var dxf = TestDxf.Entities(
            TestDxf.Line(0, 0, 1000, 0), TestDxf.Line(1000, 0, 1000, 500), TestDxf.Line(1000, 500, 0, 500), TestDxf.Line(0, 500, 0, 0),
            TestDxf.Line(0, 250, 500, 250), TestDxf.Line(500, 250, 1000, 250 + rise),
            TestDxf.Line(500, 0, 500, 500));

        var result = ModuleImporter.Import(DxfReader.Parse(dxf), "Curve");

        Assert.IsTrue(result.IsImported, string.Join("; ", result.Findings));
        var drawing = result.Module!.Drawing;
        Assert.HasCount(2, drawing.EndPlates);
        Assert.HasCount(2, drawing.Sections);
        Assert.AreEqual(500 + Math.Sqrt((500 * 500) + (rise * rise)), drawing.TrackElements.OfType<FlexTrack>().Single().TrackLength, DrawingRounding);
    }

    /// <summary>
    /// A box 1000 by 500 with a circle of <paramref name="diameter"/> drawn with 24 straight corners, as SketchUp draws
    /// circles, round (400, 250), and tracks from both ends to the circle when <paramref name="isMet"/>; else the circle
    /// stands alone, as a letter O, and two tracks pass it.
    /// </summary>
    private static string TurntableDrawing(double diameter, bool isMet = true)
    {
        const int Corners = 24;
        var (cx, cy, r) = (400.0, 250.0, diameter / 2);
        var circle = Enumerable.Range(0, Corners).Select(i => (X: cx + (r * Math.Cos(2 * Math.PI * i / Corners)), Y: cy + (r * Math.Sin(2 * Math.PI * i / Corners)), Bulge: 0.0)).ToArray();
        return TestDxf.Entities(
            TestDxf.Line(0, 0, 1000, 0), TestDxf.Line(1000, 0, 1000, 500), TestDxf.Line(1000, 500, 0, 500), TestDxf.Line(0, 500, 0, 0),
            TestDxf.Polyline(isClosed: true, circle),
            isMet ? TestDxf.Line(cx + r, cy, 1000, cy) : TestDxf.Line(0, 100, 1000, 100),
            isMet ? TestDxf.Line(0, cy, cx - r, cy) : TestDxf.Line(0, 400, 1000, 400));
    }

    [TestMethod]
    public void ACircleOfATurntablesSizeThatTracksMeetIsATurntable()
    {
        // 200 mm across: a 17 m turntable in H0.
        var result = ModuleImporter.Import(DxfReader.Parse(TurntableDrawing(200)), "Turntable");

        var drawing = result.Module!.Drawing;
        var turntable = drawing.TrackElements.OfType<Turntable>().Single();
        Assert.AreEqual(200, turntable.Diameter, TurntableRounding);
        Assert.AreEqual(400, turntable.Center.X, DrawingRounding, "The centre, with the origin at the left end plate.");
        Assert.AreEqual(0, turntable.Center.Y, DrawingRounding);
        Assert.HasCount(2, drawing.TrackElements.OfType<FlexTrack>(), "Both tracks end on the rim.");
        Assert.IsEmpty(drawing.TrackElements.OfType<BufferStop>(), "Tracks on the rim have no buffer stops.");
        Assert.HasCount(2, drawing.EndPlates);
    }

    [TestMethod]
    public void ATrackMeetingTheRimAtASlantIsTurnedToMeetItAtRightAngles()
    {
        // The track from the right end reaches the rim 30° round from where it would point at the centre.
        const double R = 100;
        var at = (X: 400 + (R * Math.Cos(Math.PI / 6)), Y: 250 + (R * Math.Sin(Math.PI / 6)));
        var straight = TurntableDrawing(2 * R);
        Assert.Contains(TestDxf.Line(400 + R, 250, 1000, 250), straight);
        var dxf = straight.Replace(TestDxf.Line(400 + R, 250, 1000, 250), TestDxf.Line(at.X, at.Y, 1000, 250), StringComparison.Ordinal);

        var drawing = ModuleImporter.Import(DxfReader.Parse(dxf), "Slant").Module!.Drawing;

        var turntable = drawing.TrackElements.OfType<Turntable>().Single();
        foreach (var track in drawing.TrackElements.OfType<FlexTrack>())
        {
            var points = ModuleTrackPlan.Points(track);
            var (end, next) = turntable.IsOnRim(points[0], ImportTolerances.EdgeDistance) ? (points[0], points[1]) : (points[^1], points[^2]);
            Assert.IsTrue(turntable.IsOnRim(end, Precision), "The end stays on the rim.");
            var toCentre = (turntable.Center - end).Direction.Normalized.Degrees;
            var along = (next - end).Direction.Normalized.Degrees;
            Assert.AreEqual(180, Math.Abs(toCentre - along), TurntableTrackAngleRounding, "The track's last stretch points at the centre, to a whole degree.");
        }
    }

    /// <summary>
    /// A box 1600 by 1400 with a turntable 300 mm across in its middle, (800, 700), and a track from its rim at each of
    /// <paramref name="angles"/> to <paramref name="reach"/> mm from the centre, or to the box's edge when null.
    /// </summary>
    private static string RadialDrawing(double[] angles, Func<double, double?> reach)
    {
        const int Corners = 36;
        var (cx, cy, r) = (800.0, 700.0, 150.0);
        var circle = Enumerable.Range(0, Corners).Select(i => (X: cx + (r * Math.Cos(2 * Math.PI * i / Corners)), Y: cy + (r * Math.Sin(2 * Math.PI * i / Corners)), Bulge: 0.0)).ToArray();
        string Track(double degrees)
        {
            var (cos, sin) = (Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180));
            // To the edge: as far as the box reaches in that direction.
            var length = reach(degrees) ?? Math.Min(Math.Abs(cos) > 1e-9 ? (cos > 0 ? 1600 - cx : cx) / Math.Abs(cos) : double.MaxValue, Math.Abs(sin) > 1e-9 ? (sin > 0 ? 1400 - cy : cy) / Math.Abs(sin) : double.MaxValue);
            return TestDxf.Line(cx + (r * cos), cy + (r * sin), cx + (length * cos), cy + (length * sin));
        }
        return TestDxf.Entities([
            TestDxf.Line(0, 0, 1600, 0), TestDxf.Line(1600, 0, 1600, 1400), TestDxf.Line(1600, 1400, 0, 1400), TestDxf.Line(0, 1400, 0, 0),
            TestDxf.Polyline(isClosed: true, circle), .. angles.Select(Track)]);
    }

    [TestMethod]
    public void ALineFromTheTurntableToASideNoOtherTrackReachesIsADivider()
    {
        // Tracks every 10° round the left half, two of them to the right end; and at 90° a line to the top, alone there.
        var angles = new[] { 90.0, 120, 130, 140, 150, 160, 170, 180, 190, 200, 210, 220, 230, 240, 0, 10 };
        var dxf = RadialDrawing(angles, a => a is 90 or 0 or 10 ? null : 500);

        var result = ModuleImporter.Import(DxfReader.Parse(dxf), "Divider");

        var drawing = result.Module!.Drawing;
        var turntable = drawing.TrackElements.OfType<Turntable>().Single();
        Assert.DoesNotContain(90.0, turntable.TrackAngles!, "No track at the divider.");
        Assert.HasCount(angles.Length - 1, turntable.TrackAngles!);
        Assert.HasCount(1, drawing.EndPlates, "Only the right end, where two tracks reach it.");
        Assert.DoesNotContain(ImportFindingCode.DividerIgnored, result.Findings.Select(f => f.Code));
        Assert.HasCount(2, drawing.Sections, "The divider goes on through the turntable to the bottom: half the turntable in each section.");
    }

    [TestMethod]
    public void ADividerThroughATurntableGoesOnAlongTheLineOppositeIt()
    {
        // As Lokstationen: the line at 90° to the top, alone there, and the one opposite, at 270°, stopping 58 mm short of
        // the bottom edge, are a divider through the turntable; the tracks every 10° beside them leave a 20° gap at each.
        var angles = new[] { 0.0, 10, 80, 90, 100, 170, 180, 190, 260, 270, 280 };
        var dxf = RadialDrawing(angles, a => a switch { 0 or 10 or 90 => null, 270 => 700 - 58, _ => 400 });

        var result = ModuleImporter.Import(DxfReader.Parse(dxf), "Lokstationen");

        var drawing = result.Module!.Drawing;
        CollectionAssert.AreEqual(new List<double> { 0, 10, 80, 100, 170, 180, 190, 260, 280 }, drawing.TrackElements.OfType<Turntable>().Single().TrackAngles);
        Assert.HasCount(2, drawing.Sections);
        Assert.HasCount(1, drawing.InternalJoints);
        Assert.DoesNotContain(ImportFindingCode.DividerIgnored, result.Findings.Select(f => f.Code));
    }

    [TestMethod]
    public void ADividerDrawnThroughATurntableFromEdgeToEdgeIsOneDivider()
    {
        // The divider at 90° and 270° reaches both the top and the bottom edge.
        var angles = new[] { 0.0, 10, 80, 90, 100, 170, 180, 190, 260, 270, 280 };
        var dxf = RadialDrawing(angles, a => a is 0 or 10 or 90 or 270 ? null : 400);

        var result = ModuleImporter.Import(DxfReader.Parse(dxf), "Edge to edge");

        var drawing = result.Module!.Drawing;
        Assert.HasCount(1, drawing.InternalJoints);
        Assert.HasCount(2, drawing.Sections);
        Assert.DoesNotContain(ImportFindingCode.DividerIgnored, result.Findings.Select(f => f.Code));
    }

    [TestMethod]
    public void ATurntableModuleWithASingleTrackToEachEndKeepsThem()
    {
        var result = ModuleImporter.Import(DxfReader.Parse(RadialDrawing([0, 180], _ => null)), "Turntable module");

        var drawing = result.Module!.Drawing;
        Assert.HasCount(2, drawing.EndPlates, "Each single track to an end is a track, not a divider: the module needs its ends.");
        Assert.HasCount(2, drawing.TrackElements.OfType<FlexTrack>());
    }

    [TestMethod]
    public void TrackAnglesFollowTheTurntablesSpacing()
    {
        // Every 10°, with the track at 50° drawn at 50.6°.
        var angles = new[] { 0.0, 10, 20, 30, 40, 50.6, 60 };
        var result = ModuleImporter.Import(DxfReader.Parse(RadialDrawing(angles, a => a is 0 ? null : 500)), "Spacing");

        var turntable = result.Module!.Drawing.TrackElements.OfType<Turntable>().Single();
        CollectionAssert.AreEqual(new List<double> { 0, 10, 20, 30, 40, 50, 60 }, turntable.TrackAngles);
    }

    [TestMethod]
    public void TheSameCircleInNIsTooLargeForATurntable()
    {
        // 200 mm in N, 1:160, is a 32 m pit: larger than any turntable for locomotives up to 25 m.
        var result = ModuleImporter.Import(DxfReader.Parse(TurntableDrawing(200)), "Circle", new ImportOptions { Scale = 160 });

        Assert.IsEmpty((result.Module?.Drawing.TrackElements ?? []).OfType<Turntable>());
        Assert.DoesNotContain(ImportFindingCode.TurntableDrawn, result.Findings.Select(f => f.Code));
    }

    [TestMethod]
    public void ACircleThatNoTrackMeetsIsNoTurntable()
    {
        // A circle standing alone, as the letter O; the track goes past it.
        var result = ModuleImporter.Import(DxfReader.Parse(TurntableDrawing(120, isMet: false)), "Letter");

        Assert.IsEmpty((result.Module?.Drawing.TrackElements ?? []).OfType<Turntable>());
    }

    [TestMethod]
    public void TwoLinesWithTracksOnBothSidesAreTracksAndCutNoSlotIntoTheModule()
    {
        // Two lines 30 mm apart from the right end to a divider, with a track from end to end on either side: drawn as
        // lines that a divider ends, they could be taken for the edges of a strip that isn't part of the module, a slot
        // that modules never have (Lokstationen's two tracks to its turntable).
        var dxf = TestDxf.Entities(
            TestDxf.Line(0, 0, 1000, 0), TestDxf.Line(1000, 0, 1000, 500), TestDxf.Line(1000, 500, 0, 500), TestDxf.Line(0, 500, 0, 0),
            TestDxf.Line(0, 400, 1000, 400), TestDxf.Line(0, 40, 1000, 40),
            TestDxf.Line(300, 0, 300, 500),
            TestDxf.Line(300, 200, 1000, 200), TestDxf.Line(300, 230, 1000, 230));

        var result = ModuleImporter.Import(DxfReader.Parse(dxf), "Slot");

        Assert.IsTrue(result.IsImported, string.Join("; ", result.Findings));
        var drawing = result.Module!.Drawing;
        var outline = ModuleGeometry.Outline(drawing, _ => null)!;
        Assert.AreEqual(1000 * 500, Math.Abs(outline.Tessellate().SignedArea), DrawingRounding * 1000, "The whole box is the module.");
        Assert.HasCount(4, drawing.TrackElements.OfType<FlexTrack>());
    }

    [TestMethod]
    public void ATrackEndingWithinThreeMillimetresOfTheEdgeReachesIt()
    {
        // A box with a track from 2 mm inside its left end to 10 mm inside its right end.
        var dxf = TestDxf.Entities(
            TestDxf.Line(0, 0, 1000, 0), TestDxf.Line(1000, 0, 1000, 500), TestDxf.Line(1000, 500, 0, 500), TestDxf.Line(0, 500, 0, 0),
            TestDxf.Line(2, 250, 990, 250));

        var drawing = ModuleImporter.Import(DxfReader.Parse(dxf), "Box").Module!.Drawing;

        Assert.AreEqual(500, drawing.EndPlates.Single().Width, Precision);
        var stop = drawing.TrackElements.OfType<BufferStop>().Single();
        Assert.AreEqual(990, stop.Pose.Position.X, Precision, "The origin is at the plate at the left end, which the track reaches.");
    }

    /// <summary>The track ends on the end plate whose middle is at <paramref name="middle"/>, in end view X from it.</summary>
    private static IReadOnlyList<double> TrackEnds(ModuleDrawing drawing, Point middle) =>
        EndProfileFitting.TrackEnds(drawing, drawing.EndPlates.Single(p => p.Pose.Position.IsCloseTo(middle, DrawingRounding)));
}
