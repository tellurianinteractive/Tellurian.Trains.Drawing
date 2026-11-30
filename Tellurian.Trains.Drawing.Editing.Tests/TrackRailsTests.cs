using Tellurian.Trains.Drawing.Editing.EndProfiles;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>The rail system of a track as chosen in the editor, stored as its rail system and whether it is two-rail compatible.</summary>
[TestClass]
public sealed class TrackRailsTests
{
    private static readonly EndProfileTrack Track = new() { Offset = 0, Gauges = [16.5] };

    [TestMethod]
    [DataRow(TrackRails.TwoRail, RailSystem.TwoRail, false)]
    [DataRow(TrackRails.ThreeRail, RailSystem.ThreeRail, false)]
    [DataRow(TrackRails.TwoAndThreeRail, RailSystem.ThreeRail, true)]
    public void ChoiceIsStoredAndReadBack(TrackRails rails, RailSystem railSystem, bool isTwoRailCompatible)
    {
        var track = Track.WithRails(rails);
        Assert.AreEqual((railSystem, isTwoRailCompatible), (track.RailSystem, track.IsTwoRailCompatible));
        Assert.AreEqual(rails, track.Rails);
    }

    [TestMethod]
    public void ChoosingTwoRailClearsTheCompatibility() =>
        Assert.IsFalse(Track.WithRails(TrackRails.TwoAndThreeRail).WithRails(TrackRails.TwoRail).IsTwoRailCompatible);

    [TestMethod]
    public void TheTrackItselfIsntChanged()
    {
        _ = Track.WithRails(TrackRails.ThreeRail);
        Assert.AreEqual(RailSystem.TwoRail, Track.RailSystem);
    }
}
