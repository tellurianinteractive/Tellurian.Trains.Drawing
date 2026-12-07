using Tellurian.Trains.Drawing.Import.Recognition;

namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>Where tracks meet a turntable's rim, as the turntable is built.</summary>
[TestClass]
public sealed class TurntableAnglesTests
{
    private static (double, double)[] Radial(params double[] angles) => [.. angles.Select(a => (a, a))];

    [TestMethod]
    public void AnglesNearTheRegularSpacingAreMovedOntoIt()
    {
        var snapped = TurntableAngles.Snapped(Radial(0, 10, 20, 30.8, 39.4, 52.5));

        CollectionAssert.AreEqual(new[] { 0.0, 10, 20, 30, 40, 53 }, snapped.ToArray(), "52.5° is 2.5° off: rounded to a whole degree.");
    }

    [TestMethod]
    public void ATrackIsOnTheSpacingWhenWhereItWouldMeetTheRimAtRightAnglesIs()
    {
        // Drawn to meet the rim at 311.3°, but its last stretch points at 309.6°.
        var snapped = TurntableAngles.Snapped([(290, 290), (300, 300), (311.3, 309.6), (320, 320)]);

        Assert.AreEqual(310, snapped[2]);
    }

    [TestMethod]
    public void WithoutARegularSpacingAnglesAreRoundedToWholeDegrees()
    {
        var snapped = TurntableAngles.Snapped([(10.2, 12.4), (97, 96.6), (230.5, 231.5)]);

        CollectionAssert.AreEqual(new[] { 12.0, 97, 232 }, snapped.ToArray(), "Where they meet the rim at right angles.");
    }

    [TestMethod]
    public void AGapAFewDegreesShortDoesntMakeTheSpacingSmaller()
    {
        // Every 10°, but one track drawn at 52.5°, 7.5° from the next: still a spacing of 10°, not 9°.
        var snapped = TurntableAngles.Snapped(Radial(10, 20, 30, 40, 52.5, 60, 70, 79.4, 90, 100.6, 110));

        CollectionAssert.AreEqual(new[] { 10.0, 20, 30, 40, 53, 60, 70, 80, 90, 100, 110 }, snapped.ToArray());
    }

    [TestMethod]
    public void TheSpacingCanBeAcrossZero()
    {
        var snapped = TurntableAngles.Snapped(Radial(340, 350, 359.4, 10.6, 20));

        CollectionAssert.AreEqual(new[] { 340.0, 350, 0, 10, 20 }, snapped.ToArray());
    }
}
