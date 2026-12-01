using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.EndProfiles;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// Making an end profile symmetric from one side: a double-track profile drawn 45 mm off its centre line, its tracks at 22
/// and 68 and its plate from −103 to 193, with an upper edge that is a millimetre uneven (2 and 87 around the middle, 45).
/// </summary>
[TestClass]
public sealed class EndProfileSymmetryTests
{
    private static readonly PlateShape Shifted = new(
        [new(-103, -24), new(-54, -24), new(-49, -29), new(-44, -29), new(-13, -8), new(-2, -8), new(2, -4),
         new(87, -4), new(92, -8), new(103, -8), new(134, -29), new(139, -29), new(144, -24), new(193, -24)], -108);

    private static EndProfile Profile() => new()
    {
        Id = Guid.NewGuid(),
        Designation = "2E99S",
        Scale = "H0",
        Plate = Shifted,
        Outline = Shifted.Outline(),
        GroundLine = Shifted.GroundLine(),
        Tracks = [new() { Offset = 22, Gauges = [16.5], Label = "1" }, new() { Offset = 68, Gauges = [16.5], Label = "2" }],
        ScrewHoles = [new(new(22, -69), 8), new(new(68, -69), 8), new(new(-68, -83), 8), new(new(163, -83), 8)],
    };

    [TestMethod]
    public void ProfileIsMadeSymmetricAboutTheMiddleOfItsPlate()
    {
        var symmetric = EndProfileSymmetry.Symmetric(Profile(), ProfileSide.Left)!;
        var plate = PlateShape.From(symmetric)!;

        Assert.AreEqual(-148, plate.Left, Precision);
        Assert.AreEqual(148, plate.Right, Precision);
        Assert.AreEqual(296, EndProfileAnalysis.PlateWidth(symmetric), Precision);
        CollectionAssert.AreEqual(new[] { -23.0, 23.0 }, symmetric.Tracks.Select(t => Math.Round(t.Offset, 6)).ToArray());
        Assert.IsTrue(EndProfileAnalysis.Analyze(symmetric).IsSymmetric, EndProfileAnalysis.AsymmetricElements(symmetric).ToString());
    }

    [TestMethod]
    public void LeftSideIsMirroredToTheRight()
    {
        var plate = PlateShape.From(EndProfileSymmetry.Symmetric(Profile(), ProfileSide.Left)!)!;

        // The left side's step from 4 to 8 mm below rail top is 43 to 47 mm left of the middle; the right side's was 42 to 47.
        Assert.IsTrue(plate.UpperEdge.Any(p => p.IsCloseTo(new(43, -4), Precision)), string.Join(" ", plate.UpperEdge));
        Assert.IsFalse(plate.UpperEdge.Any(p => p.IsCloseTo(new(42, -4), Precision)));
    }

    [TestMethod]
    public void RightSideIsMirroredToTheLeft()
    {
        var symmetric = EndProfileSymmetry.Symmetric(Profile(), ProfileSide.Right)!;
        var plate = PlateShape.From(symmetric)!;

        Assert.IsTrue(plate.UpperEdge.Any(p => p.IsCloseTo(new(-42, -4), Precision)), string.Join(" ", plate.UpperEdge));
        CollectionAssert.AreEquivalent(new[] { -118.0, -23, 23, 118 }, symmetric.ScrewHoles.Select(h => Math.Round(h.Center.X, 6)).ToArray());
    }

    [TestMethod]
    public void MirroredTracksAndHolesComeFromTheKeptSide()
    {
        var symmetric = EndProfileSymmetry.Symmetric(Profile(), ProfileSide.Left)!;

        CollectionAssert.AreEquivalent(new[] { -113.0, -23, 23, 113 }, symmetric.ScrewHoles.Select(h => Math.Round(h.Center.X, 6)).ToArray());
        CollectionAssert.AreEqual(new[] { "1", null }, symmetric.Tracks.Select(t => t.Label).ToArray(), "The kept track keeps its label; its mirror image gets none.");
    }

    [TestMethod]
    public void TrackOnTheCentreLineIsKeptOnce()
    {
        var profile = Profile().With(edited => edited.Tracks = [new() { Offset = 45, Gauges = [16.5] }]);
        var symmetric = EndProfileSymmetry.Symmetric(profile, ProfileSide.Left)!;

        Assert.AreEqual(0, symmetric.Tracks.Single().Offset, Precision);
    }

    [TestMethod]
    public void MakingSymmetricIsOneUndoableChange()
    {
        var document = new EditorDocument<EndProfile>(Profile(), comparer: EndProfileContentComparer.Comparer);

        Assert.IsTrue(document.Apply(EndProfileCommands.MakeSymmetric(ProfileSide.Left)));
        Assert.IsTrue(EndProfileAnalysis.Analyze(document.Current).IsSymmetric);
        document.Undo();
        Assert.AreEqual(22, document.Current.Tracks[0].Offset, Precision);
    }

    [TestMethod]
    public void ProfileWithoutAPlateIsNotChanged() =>
        Assert.IsNull(EndProfileSymmetry.Symmetric(Profile().With(edited => { edited.Plate = null; edited.Outline = null; }), ProfileSide.Left));
}
