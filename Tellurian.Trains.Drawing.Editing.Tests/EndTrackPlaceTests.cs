using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// End profile tracks named for the reader: a 1000 mm station drawn without through tracks, with a double track end
/// (2E99S) at the west and a single track end (B96L) at the east.
/// </summary>
[TestClass]
public sealed class EndTrackPlaceTests
{
    private static readonly AutoDrawExit West = new() { Label = "A", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoDoubleTrack };
    private static readonly AutoDrawExit East = new() { Label = "B", Direction = ExitSide.Right, EndProfile = TestCatalogue.FremoSingleTrack };

    private static Catalogue Catalogue => TestCatalogue.Instance;

    private static ModuleDrawing Station() =>
        ModuleAutoDraw.Create(new() { Name = "Station", Standard = "FREMO/H0-RE", Straight = 1000, NumberOfThroughTracks = 0, Exits = [West, East] }, Catalogue).Module!.Drawing;

    private static Point[] TrackPositions(ModuleDrawing drawing, string label) =>
        [.. ModuleGeometry.TrackPositions(drawing.Exits.Single(e => e.Label == label), Catalogue.FindEndProfile(drawing.Exits.Single(e => e.Label == label).EndProfile!.Id)!).Select(p => p.Position)];

    [TestMethod]
    public void TheTracksOfAnEndAcrossTheModuleAreUpperAndLower()
    {
        var drawing = Station();
        var positions = TrackPositions(drawing, "A");
        Assert.HasCount(2, positions);
        var upper = positions.MaxBy(p => p.Y);
        var lower = positions.MinBy(p => p.Y);
        Assert.AreEqual(new EndTrackPlace("A", EndTrackPosition.Upper, 1), EndTrackPlace.Of(drawing, Catalogue.FindEndProfile, upper));
        Assert.AreEqual(new EndTrackPlace("A", EndTrackPosition.Lower, 2), EndTrackPlace.Of(drawing, Catalogue.FindEndProfile, lower));
    }

    [TestMethod]
    public void TheOnlyTrackOfAnEndIsNamedByTheEndAlone()
    {
        var drawing = Station();
        var only = TrackPositions(drawing, "B").Single();
        Assert.AreEqual(EndTrackPosition.Only, EndTrackPlace.Of(drawing, Catalogue.FindEndProfile, only)!.Position);
    }

    [TestMethod]
    public void APointThatIsNoEndProfileTrackHasNoPlace() =>
        Assert.IsNull(EndTrackPlace.Of(Station(), Catalogue.FindEndProfile, new Point(500, 0)));
}
