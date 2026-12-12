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

    /// <summary>What the user should know of the drawing though nothing is wrong with it, with the address of the page where something can be done about it, if any.</summary>
    public IReadOnlyList<DrawingInformation> Information { get; private set; } = [];

    /// <summary>Raised when the warnings or the information change.</summary>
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

    /// <summary>Sets the information about the open drawing.</summary>
    public void SetInformation(params IEnumerable<DrawingInformation> information)
    {
        ArgumentNullException.ThrowIfNull(information);
        IReadOnlyList<DrawingInformation> list = [.. information];
        if (list.SequenceEqual(Information)) return;
        Information = list;
        Changed?.Invoke();
    }

    /// <summary>No drawing is open, so there are no warnings and no information.</summary>
    public void Clear()
    {
        Set([]);
        SetInformation([]);
    }
}

/// <summary>Something the user should know of the open drawing: the text shown, and the address it leads to, if any.</summary>
public sealed record DrawingInformation(string Text, string? Href = null);
