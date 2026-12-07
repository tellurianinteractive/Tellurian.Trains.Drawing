namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

/// <summary>
/// Lokstationen, a turntable with 31 tracks at fixed angles 10° apart, from <c>TestData/Lokstationen.skp</c>: the section
/// divider goes through the turntable, which is lifted out when the sections are apart, leaving half of it in each.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LokstationenTests
{
    private static readonly double[] TrackAngles =
        [0, 10, 50, 60, 70, 80, 100, 110, 120, 130, 140, 150, 160, 170, 180, 190, 200, 210, 220, 230, 240, 250, 260, 280, 290, 300, 310, 320, 330, 340, 350];

    [TestMethod]
    public void LokstationenHasATurntableWithTracksEveryTenDegreesAndADividerThroughIt()
    {
        var result = TestSketchUp.Session.Import(Path.Combine(AppContext.BaseDirectory, "TestData", "Lokstationen.skp"), "Lokstationen");

        Assert.IsTrue(result.Import.IsImported, string.Join("; ", result.Import.Findings));
        var drawing = result.Import.Module!.Drawing;
        var turntable = drawing.TrackElements.OfType<Turntable>().Single();
        Assert.AreEqual(319, turntable.Diameter, 2, "A pit 319 mm across: 27.6 m in H0.");
        CollectionAssert.AreEqual(TrackAngles, turntable.TrackAngles!.ToArray(), "Every 10°, but at the divider, 90° and 270°, and three places unused, 20° to 40°.");
        Assert.HasCount(2, drawing.Sections, "The divider goes through the turntable.");
        Assert.HasCount(1, drawing.EndPlates, "The tracks to the right end; the divider reaches the top alone.");
        Assert.DoesNotContain(ImportFindingCode.DividerIgnored, result.Import.Findings.Select(f => f.Code));
        Assert.DoesNotContain(b => turntable.IsOnRim(b.Pose.Position, ImportTolerances.EdgeDistance), drawing.TrackElements.OfType<BufferStop>(), "No buffer stops on the rim.");
    }
}
