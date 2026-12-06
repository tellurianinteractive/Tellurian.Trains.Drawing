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
        Assert.IsTrue(drawing.TrackElements.Where(e => e is not BufferStop).All(ModuleTrackPlan.IsPolyline), "Tracks are polylines the editor can edit.");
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
    public void MunkerodIsAStraightStationOfTenSections()
    {
        var result = SampleDrawings.Import(SampleDrawings.Munkerod);
        var drawing = result.Module!.Drawing;

        Assert.HasCount(2, drawing.EndPlates);
        Assert.IsTrue(drawing.EndPlates.TrueForAll(p => Math.Abs(p.Width - 546) <= DrawingRounding));
        Assert.Contains(p => p.Pose.Position.IsCloseTo(Point.Origin, DrawingRounding), drawing.EndPlates);
        Assert.Contains(p => p.Pose.Position.IsCloseTo(new Point(9000, 0), DrawingRounding), drawing.EndPlates);
        Assert.HasCount(10, drawing.Sections);
        Assert.HasCount(1, drawing.OperatorSpaces, "The work area beside the module.");
        Assert.HasCount(1, drawing.TrackElements.OfType<BufferStop>(), "The track that ends 25 mm before the edge.");
        Assert.AreEqual(3, result.Findings.Single(f => f.Code == ImportFindingCode.EntitiesIgnored).Count, "The measures' texts.");
        Assert.Contains(f => f.Code == ImportFindingCode.ShapesRemoved, result.Findings, "The title.");
    }

    [TestMethod]
    public void TrangvikEndsTheLineAndMayHaveATurntable()
    {
        var result = SampleDrawings.Import(SampleDrawings.Trangvik);
        var drawing = result.Module!.Drawing;

        Assert.AreEqual(500, drawing.EndPlates.Single().Width, DrawingRounding);
        Assert.HasCount(1, drawing.Sides);
        Assert.HasCount(2, drawing.Sections);
        Assert.HasCount(1, drawing.OperatorSpaces);
        Assert.HasCount(8, drawing.TrackElements.OfType<BufferStop>(), "Every track but the one to the end plate ends inside the module.");
        Assert.IsNotNull(result.Findings.Single(f => f.Code == ImportFindingCode.PossibleTurntable).At);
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
