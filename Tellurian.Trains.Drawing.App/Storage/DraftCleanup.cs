namespace Tellurian.Trains.Drawing.App.Storage;

/// <summary>
/// Throws away drafts, from the Recent menu or the Start page, and tells the pages that show them; and forgets recent files.
/// </summary>
public sealed class DraftCleanup(IWorkbench workbench)
{
    /// <summary>How many recent files are kept when they are cleared, unless the user says otherwise.</summary>
    public const int DefaultRecentFilesKept = 10;

    /// <summary>Drafts have been thrown away.</summary>
    public event Action? Discarded;

    /// <summary>Throws away every draft, saved or not; the caller asks first when some have unsaved changes.</summary>
    public Task DiscardAllAsync(CancellationToken cancellationToken = default) => RemoveDraftsAsync(includeUnsaved: true, cancellationToken);

    /// <summary>
    /// Throws away the drafts whose changes are saved in a file, and with <paramref name="includeUnsaved"/> also those with
    /// unsaved changes.
    /// </summary>
    /// <returns>The ids of the drafts thrown away.</returns>
    public async Task<IReadOnlyList<Guid>> RemoveDraftsAsync(bool includeUnsaved, CancellationToken cancellationToken = default)
    {
        var removed = (await workbench.GetDraftsAsync(cancellationToken)).Where(d => includeUnsaved || !d.HasUnsavedChanges).Select(d => d.Id).ToList();
        foreach (var id in removed) await workbench.DeleteDraftAsync(id, cancellationToken);
        if (removed.Count > 0) Discarded?.Invoke();
        return removed;
    }

    /// <summary>Forgets all files opened lately but the <paramref name="keep"/> most recent; the files themselves are not touched.</summary>
    public async Task ClearRecentFilesAsync(int keep = 0, CancellationToken cancellationToken = default)
    {
        foreach (var file in (await workbench.GetRecentFilesAsync(cancellationToken)).Skip(Math.Max(0, keep)))
            await workbench.RemoveRecentFileAsync(file.Id, cancellationToken);
    }
}
