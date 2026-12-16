namespace Tellurian.Trains.Drawing.App.Storage;

/// <summary>
/// Throws away all the drafts at once, from the Recent menu or the Start page, and tells the pages that show them; and
/// forgets the recent files.
/// </summary>
public sealed class DraftCleanup(IWorkbench workbench)
{
    /// <summary>All the drafts have been thrown away.</summary>
    public event Action? Discarded;

    /// <summary>Throws away every draft, saved or not; the caller asks first when some have unsaved changes.</summary>
    public async Task DiscardAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var draft in await workbench.GetDraftsAsync(cancellationToken))
            await workbench.DeleteDraftAsync(draft.Id, cancellationToken);
        Discarded?.Invoke();
    }

    /// <summary>Forgets the files opened lately; the files themselves are not touched.</summary>
    public async Task ClearRecentFilesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var file in await workbench.GetRecentFilesAsync(cancellationToken))
            await workbench.RemoveRecentFileAsync(file.Id, cancellationToken);
    }
}
