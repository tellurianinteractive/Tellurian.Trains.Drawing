namespace Tellurian.Trains.Drawing.Components.Layout;

/// <summary>
/// The width of an editor's panes as the divider between them and the drawing sets it (<see cref="EditorSplitter"/>), in
/// pixels: counted from the window's right edge, never narrower than <see cref="MinimumSide"/>, and leaving the drawing at
/// least <see cref="MinimumDrawing"/>.
/// </summary>
public static class PaneWidth
{
    /// <summary>The narrowest the panes are, px.</summary>
    public const double MinimumSide = 240;

    /// <summary>The narrowest the drawing is, px.</summary>
    public const double MinimumDrawing = 320;

    /// <summary>How far an arrow key moves the divider, px.</summary>
    public const double Step = 16;

    /// <summary>
    /// <paramref name="width"/> within its limits in an editor layout <paramref name="layoutWidth"/> wide with a divider
    /// <paramref name="splitterWidth"/> wide; the panes' minimum when the layout is too narrow for both minimums.
    /// </summary>
    public static double Clamp(double width, double layoutWidth, double splitterWidth) =>
        Math.Max(MinimumSide, Math.Min(width, layoutWidth - splitterWidth - MinimumDrawing));

    /// <summary>
    /// The panes' width when the divider, grabbed at <paramref name="startX"/> with the panes <paramref name="startWidth"/>
    /// wide, is dragged to <paramref name="x"/>: dragging to the left widens them.
    /// </summary>
    public static double Dragged(double startWidth, double startX, double x) => startWidth + startX - x;

    /// <summary>
    /// What <paramref name="key"/> on the divider does to panes <paramref name="width"/> wide: the arrow keys move it a
    /// <see cref="Step"/>, the left one widening the panes, and Home goes back to the standard width (<c>Reset</c>); other
    /// keys do nothing (<c>Handled</c> false).
    /// </summary>
    public static (bool Handled, bool Reset, double Width) ForKey(string key, double width) => key switch
    {
        "ArrowLeft" => (true, false, width + Step),
        "ArrowRight" => (true, false, width - Step),
        "Home" => (true, true, width),
        _ => (false, false, width),
    };
}
