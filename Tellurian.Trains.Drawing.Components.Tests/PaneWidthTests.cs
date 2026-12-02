using Bunit;
using Tellurian.Trains.Drawing.Components.Layout;

namespace Tellurian.Trains.Drawing.Components.Tests;

/// <summary>The panes' width as the divider sets it, in an editor layout 1400 px wide with an 8 px divider.</summary>
[TestClass]
public sealed class PaneWidthTests
{
    private const double Layout = 1400;
    private const double Splitter = 8;

    [TestMethod]
    public void DraggingLeftWidensThePanes() => Assert.AreEqual(400, PaneWidth.Dragged(300, 900, 800), Precision);

    [TestMethod]
    public void WidthWithinItsLimitsIsKept() => Assert.AreEqual(500, PaneWidth.Clamp(500, Layout, Splitter), Precision);

    [TestMethod]
    public void PanesAreNeverNarrowerThanTheirMinimum() => Assert.AreEqual(PaneWidth.MinimumSide, PaneWidth.Clamp(100, Layout, Splitter), Precision);

    [TestMethod]
    public void DrawingKeepsItsMinimum() =>
        Assert.AreEqual(Layout - Splitter - PaneWidth.MinimumDrawing, PaneWidth.Clamp(5000, Layout, Splitter), Precision);

    [TestMethod]
    public void TooNarrowALayoutKeepsThePanesMinimum() => Assert.AreEqual(PaneWidth.MinimumSide, PaneWidth.Clamp(400, 300, Splitter), Precision);

    [TestMethod]
    public void ArrowKeysMoveTheDividerAStep()
    {
        Assert.AreEqual((true, false, 316.0), PaneWidth.ForKey("ArrowLeft", 300));
        Assert.AreEqual((true, false, 284.0), PaneWidth.ForKey("ArrowRight", 300));
    }

    [TestMethod]
    public void HomeGoesBackToTheStandardWidth() => Assert.IsTrue(PaneWidth.ForKey("Home", 300).Reset);

    [TestMethod]
    public void OtherKeysDoNothing() => Assert.IsFalse(PaneWidth.ForKey("Enter", 300).Handled);

    [TestMethod]
    public void DividerIsASeparatorThatCanTakeFocus()
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        var splitter = context.Render<EditorSplitter>(p => p.Add(s => s.Label, "Divider")).Find(".editor-splitter");

        Assert.AreEqual("separator", splitter.GetAttribute("role"));
        Assert.AreEqual("0", splitter.GetAttribute("tabindex"));
        Assert.AreEqual("Divider", splitter.GetAttribute("aria-label"));
    }
}
