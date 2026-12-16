using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Drawing.Editing.LocalityDrawings;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>Printed tracks are as wide as the scale lets the tracks of a station be told apart on paper.</summary>
[TestClass]
public sealed class LayoutSheetTests
{
    private static LayoutDrawing InLocality(double length, double width)
    {
        var plan = TestPlan.Empty();
        plan.Locality.Outline = PathDrawing.Rectangle(length, width, Transform.Identity);
        return plan;
    }

    private static double PrintTrackWidth(LayoutDrawing plan) => LayoutSheet.PrintTrackWidth(plan, LocalityDrawingSheet.Create(plan.Locality));

    [TestMethod]
    public void TheSpacingIsTheNarrowestBetweenTracksOfAnEndProfile()
    {
        Assert.AreEqual(46, LayoutSheet.TrackSpacing(TestPlan.Empty()), TestTolerance.Precision);
    }

    [TestMethod]
    public void WithoutEndProfilesTheSpacingIsThatOfH0()
    {
        var plan = TestPlan.Empty();
        plan.Layout.EndProfiles = [];

        Assert.AreEqual(LayoutSheet.DefaultTrackSpacing, LayoutSheet.TrackSpacing(plan), TestTolerance.Precision);
    }

    [TestMethod]
    public void ALargerLocalityIsPrintedWithThinnerTracks()
    {
        var medium = PrintTrackWidth(InLocality(20000, 10000));
        var large = PrintTrackWidth(InLocality(40000, 20000));

        Assert.IsLessThan(LayoutSheet.MostPrintTrackWidth, medium);
        Assert.IsGreaterThan(LayoutSheet.LeastPrintTrackWidth, large);
        Assert.AreEqual(medium / 2, large, 0.05, "half the scale, half the width");
    }

    [TestMethod]
    public void TheWidthIsKeptBetweenWhatPrintsAndWhatIsOnScreen()
    {
        Assert.AreEqual(LayoutSheet.MostPrintTrackWidth, PrintTrackWidth(InLocality(3000, 2000)), TestTolerance.Precision);
        Assert.AreEqual(LayoutSheet.LeastPrintTrackWidth, PrintTrackWidth(InLocality(300000, 200000)), TestTolerance.Precision);
    }

    [TestMethod]
    public void TheStrokeIsTheWidthInTheDrawingsMillimetres()
    {
        var plan = InLocality(20000, 10000);
        var sheet = LocalityDrawingSheet.Create(plan.Locality);
        var paperPerWorld = Math.Min(Tellurian.Trains.Models.Drawings.Components.EndProfileSheet.PageWidth / sheet.Bounds.Width, Tellurian.Trains.Models.Drawings.Components.EndProfileSheet.PageHeight / sheet.Bounds.Height);

        Assert.AreEqual(LayoutSheet.PrintTrackWidth(plan, sheet) * LayoutSheet.MillimetresPerPixel, LayoutSheet.PrintTrackStroke(plan, sheet) * paperPerWorld, TestTolerance.Precision);
    }
}
