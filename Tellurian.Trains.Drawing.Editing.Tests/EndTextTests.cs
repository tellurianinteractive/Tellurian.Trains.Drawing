using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using static Tellurian.Trains.Drawing.Editing.LayoutDrawings.LayoutPlanCommands;
using static Tellurian.Trains.Drawing.Editing.Tests.TestPlan;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>The letters and end profile names written at the ends of the placed modules.</summary>
[TestClass]
public sealed class EndTextTests
{
    private static IReadOnlyList<EndText> Texts(double heading, bool showsEndProfiles = true)
    {
        var plan = Empty();
        var id = plan.Straight();
        plan = plan.Do(Place(id, new Pose(new(5000, 3000), new Angle(heading))));
        var scene = LayoutScene.Of(plan);
        return [.. EndText.Of(scene.Find(id)!, plan.Layout.FindEndProfile, showsEndProfiles)];
    }

    [TestMethod]
    public void TheLetterIsNearestTheEndPlateAndTheEndProfileFurtherIn()
    {
        var right = Texts(0).Single(t => t.Letter == "R");
        var plate = new Point(5000 + ModuleLength, 3000);

        Assert.AreEqual("Single", right.Profile);
        Assert.AreEqual(EndText.LetterDepth, plate.DistanceTo(right.LetterAt), Precision);
        Assert.AreEqual(EndText.ProfileDepth, plate.DistanceTo(right.ProfileAt), Precision);
        Assert.IsGreaterThan(EndText.LetterDepth + EndText.LetterSize / 2, EndText.ProfileDepth, "past the letter");
    }

    [TestMethod]
    [DataRow(0, "R", false, "L", true, DisplayName = "Along the X axis")]
    [DataRow(180, "R", true, "L", false, DisplayName = "Turned half a turn")]
    public void TheNameReadsInwardWhereThatIsUprightAndElseEndsAtTheLetter(double heading, string first, bool firstInward, string second, bool secondInward)
    {
        var texts = Texts(heading);

        Assert.AreEqual(firstInward, texts.Single(t => t.Letter == first).ProfileReadsInward);
        Assert.AreEqual(secondInward, texts.Single(t => t.Letter == second).ProfileReadsInward);
    }

    [TestMethod]
    public void TheEndProfilesCanBeLeftOut()
    {
        var texts = Texts(0, showsEndProfiles: false);

        Assert.HasCount(2, texts);
        Assert.IsTrue(texts.All(t => t.Profile is null));
    }
}
