namespace Tellurian.Trains.Drawing.App.Editors;

/// <summary>
/// The validation warnings of the drawing open in an editor, e.g. a module's station tracks without track elements, shown
/// by the problems indicator in the top bar (spec VA). The editor sets them each time the drawing changes, and clears them
/// when it closes.
/// </summary>
public sealed class DrawingProblems
{
    /// <summary>The warnings, as the texts shown.</summary>
    public IReadOnlyList<string> Warnings { get; private set; } = [];

    /// <summary>Raised when the warnings change.</summary>
    public event Action? Changed;

    /// <summary>Sets the warnings of the open drawing.</summary>
    public void Set(IEnumerable<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        IReadOnlyList<string> list = [.. warnings];
        if (list.SequenceEqual(Warnings)) return;
        Warnings = list;
        Changed?.Invoke();
    }

    /// <summary>No drawing is open, so there are no warnings.</summary>
    public void Clear() => Set([]);
}
