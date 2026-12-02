using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Editors;

/// <summary>
/// Which editor panes the user has collapsed, to focus on the task at hand. Remembered in the workbench by the pane's name
/// (its help topic), so a pane stays collapsed when it is shown again, also in another editor and after a reload.
/// </summary>
public sealed class PaneStates(IWorkbench workbench)
{
    /// <summary>The workbench value with the names of the collapsed panes.</summary>
    public const string Key = "CollapsedPanes";

    private const char Separator = ',';

    private HashSet<string>? _collapsed;

    /// <summary>Whether the pane <paramref name="name"/> is collapsed; false until <see cref="LoadAsync"/> has read the workbench.</summary>
    public bool IsCollapsed(string name) => _collapsed?.Contains(name) == true;

    /// <summary>Reads the collapsed panes from the workbench, once.</summary>
    public async Task LoadAsync()
    {
        if (_collapsed is not null) return;
        _collapsed = Parse(await workbench.GetValueAsync(Key));
    }

    /// <summary>Collapses the pane <paramref name="name"/> if it is expanded, or expands it, and remembers it.</summary>
    public async Task ToggleAsync(string name)
    {
        await LoadAsync();
        if (!_collapsed!.Remove(name)) _collapsed.Add(name);
        await workbench.SetValueAsync(Key, Format(_collapsed));
    }

    /// <summary>The pane names in a stored value; none for no value.</summary>
    public static HashSet<string> Parse(string? value) =>
        [.. (value ?? string.Empty).Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    /// <summary>The value to store for <paramref name="names"/>, sorted so that it doesn't change with the order of toggling.</summary>
    public static string Format(IEnumerable<string> names) => string.Join(Separator, names.Order(StringComparer.Ordinal));
}
