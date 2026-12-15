using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Documents;

/// <summary>
/// Opens drawing files as drafts in the workbench and saves drafts to files (UC-5, spec §6).
/// Files are the primary result: a saved draft has no unsaved changes; the draft is kept for resuming work.
/// </summary>
public sealed class DrawingDocuments(IFileService files, IWorkbench workbench, TimeProvider time, Settings.SettingsService settings)
{
    private bool _persistenceRequested;

    public bool CanSaveInPlace => files.CanSaveInPlace;
    public bool CanReopen => files.CanReopen;

    /// <summary>Lets the user pick drawing files and opens each as a draft; returns the opened drafts and the problems.</summary>
    public async Task<OpenResult> OpenAsync(CancellationToken cancellationToken = default)
    {
        var picked = await files.OpenAsync(FileTypes.Drawings, multiple: true, cancellationToken);
        if (picked is null) return OpenResult.Cancelled;
        var drafts = new List<Draft>();
        var problems = new List<ImportProblem>();
        foreach (var file in picked)
        {
            var draft = await OpenFileAsync(file, cancellationToken);
            if (draft.Problem is not null) problems.Add(draft.Problem);
            else drafts.Add(draft.Draft!);
        }
        return new(drafts, problems);
    }

    /// <summary>Re-opens a recent file from its stored handle; null if it can't be re-opened without picking it again.</summary>
    public async Task<OpenResult?> ReopenAsync(RecentFile recent, CancellationToken cancellationToken = default)
    {
        if (recent.HandleId is null) return null;
        var file = await files.ReopenAsync(recent.HandleId, cancellationToken);
        if (file is null) return null;
        var (draft, problem) = await OpenFileAsync(file, cancellationToken);
        return draft is null ? new([], [problem!]) : new([draft], []);
    }

    /// <summary>
    /// Opens <paramref name="file"/> as a draft. A draft with unsaved changes is kept rather than replaced,
    /// so opening a file never loses work.
    /// </summary>
    public async Task<(Draft? Draft, ImportProblem? Problem)> OpenFileAsync(OpenedFile file, CancellationToken cancellationToken = default)
    {
        DrawingIdentity identity;
        try
        {
            identity = DrawingIdentity.Read(file.Text);
            var header = DrawingFileSerializer.ReadHeader(file.Text);
            if (!header.IsSupported)
                return (null, new(file.Name, $"The file has {header.Kind} schema version {header.SchemaVersion}, which is newer than this version of the app reads. Update the app to open it."));
            if (DrawingFileSerializer.ProblemOf(file.Text) is { } problem)
                return (null, new(file.Name, problem));
        }
        catch (DrawingFileException ex)
        {
            return (null, new(file.Name, ex.Message));
        }
        if (identity.Id is not { } id) return (null, new(file.Name, "The file has no drawing id."));

        var existing = await workbench.GetDraftAsync(id, cancellationToken);
        var now = time.GetUtcNow();
        var draft = existing is { HasUnsavedChanges: true }
            ? existing
            : new Draft
            {
                Id = id,
                Kind = identity.Kind,
                Name = identity.Name,
                Json = file.Text,
                FileName = file.Name,
                SavedName = identity.Name,
                HandleId = file.HandleId,
                Revision = identity.Revision,
                Modified = now,
            };
        if (!ReferenceEquals(draft, existing)) await workbench.SaveDraftAsync(draft, cancellationToken);
        await workbench.AddRecentFileAsync(new() { Id = id, Kind = identity.Kind, Name = identity.Name, FileName = file.Name, HandleId = file.HandleId, Used = now }, cancellationToken);
        return (draft, null);
    }

    /// <summary>Starts a draft for a new drawing, given as a complete drawing file; it isn't saved to a file yet.</summary>
    public async Task<Draft> CreateAsync(string json, CancellationToken cancellationToken = default)
    {
        var identity = DrawingIdentity.Read(json);
        var draft = new Draft
        {
            Id = identity.Id ?? throw new ArgumentException("A new drawing must have an id.", nameof(json)),
            Kind = identity.Kind,
            Name = identity.Name,
            Json = json,
            HasUnsavedChanges = true,
            Revision = identity.Revision,
            Modified = time.GetUtcNow(),
        };
        await workbench.SaveDraftAsync(draft, cancellationToken);
        return draft;
    }

    /// <summary>Stores a changed drawing in its draft and marks it as having unsaved changes (autosave).</summary>
    public Task<Draft> UpdateAsync(Draft draft, string json, CancellationToken cancellationToken = default) =>
        UpdateAsync(draft.Id, json, cancellationToken);

    /// <summary>
    /// Stores a changed drawing in the stored draft with <paramref name="draftId"/>, keeping its file name, handle and
    /// revision log (EX-10), so an editor never overwrites what a save to a file has recorded meanwhile.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The draft doesn't exist any more.</exception>
    public async Task<Draft> UpdateAsync(Guid draftId, string json, CancellationToken cancellationToken = default)
    {
        var draft = await workbench.GetDraftAsync(draftId, cancellationToken) ?? throw new KeyNotFoundException($"There is no draft {draftId}.");
        var identity = DrawingIdentity.Read(json);
        json = DrawingRevisionLog.KeepLog(json, draft.Json);
        var updated = draft with { Json = json, Name = identity.Name, HasUnsavedChanges = true, Modified = time.GetUtcNow(), Layout = draft.Layout is { } layout ? layout with { HasChanges = true } : null };
        await workbench.SaveDraftAsync(updated, cancellationToken);
        return updated;
    }

    /// <summary>
    /// Opens a drawing that isn't in a file, e.g. a profile from the user's catalogue, for editing: its existing draft
    /// if there is one, otherwise a new draft without unsaved changes.
    /// </summary>
    public async Task<Draft> EditAsync(string json, CancellationToken cancellationToken = default)
    {
        var identity = DrawingIdentity.Read(json);
        var id = identity.Id ?? throw new ArgumentException("A drawing to edit must have an id.", nameof(json));
        if (await workbench.GetDraftAsync(id, cancellationToken) is { } existing) return existing;
        var draft = await CreateAsync(json, cancellationToken) with { HasUnsavedChanges = false, SavedName = identity.Name };
        await workbench.SaveDraftAsync(draft, cancellationToken);
        return draft;
    }

    /// <summary>
    /// Saves a draft to a file, with the user name from the settings and today's date in the drawing's revision log;
    /// null if the user cancelled. An end profile or a locality drawing, the kinds the Module Registry stores by their id,
    /// saved as a new file with another name than it was opened with becomes a new drawing (<see cref="AsNewDrawing"/>):
    /// the returned draft has a new id, the original's draft is removed and its file and recent file are left as they were.
    /// </summary>
    public async Task<Draft?> SaveAsync(Guid draftId, bool saveAs, CancellationToken cancellationToken = default)
    {
        var draft = await workbench.GetDraftAsync(draftId, cancellationToken) ?? throw new KeyNotFoundException($"There is no draft {draftId}.");
        var original = draft;
        if (saveAs && await IsRenamedRegistryDrawingAsync(draft, cancellationToken)) draft = AsNewDrawing(draft);
        var now = time.GetUtcNow();
        var userName = (await settings.GetAsync(cancellationToken)).UserName;
        // A file opened at an earlier schema version and not edited is written at the current one too.
        var current = ModuleDrawFiles.AtCurrentVersion(draft.Json);
        var json = userName is null ? current : DrawingRevisionLog.Record(current, userName, DateOnly.FromDateTime(now.ToLocalTime().DateTime));
        // A file named for another kind of drawing, e.g. a locality drawing picked when a layout drawing was first saved, is never
        // written again: the user is asked where to save, with a name of the drawing's own kind.
        var isOtherKind = IsNamedForOtherKind(draft);
        var saved = await files.SaveAsync(json, SuggestedFileName(draft), isOtherKind ? null : draft.HandleId, saveAs || isOtherKind, cancellationToken);
        if (saved is null) return null;
        var updated = draft with { Json = json, FileName = saved.Name, SavedName = draft.Name, HandleId = saved.HandleId ?? (files.CanSaveInPlace && !isOtherKind ? draft.HandleId : null), HasUnsavedChanges = false, Modified = now };
        await workbench.SaveDraftAsync(updated, cancellationToken);
        if (updated.Id != original.Id) await workbench.DeleteDraftAsync(original.Id, cancellationToken);
        await workbench.AddRecentFileAsync(new() { Id = draft.Id, Kind = draft.Kind, Name = draft.Name, FileName = saved.Name, HandleId = updated.HandleId, Used = now }, cancellationToken);
        if (!_persistenceRequested)
        {
            _persistenceRequested = true;
            await workbench.RequestPersistenceAsync(cancellationToken);
        }
        return updated;
    }

    /// <summary>
    /// True when <paramref name="draft"/> is an end profile or a locality drawing whose name (an end profile's designation)
    /// differs from the one in the file or catalogue it was opened from. Modules keep their id. Drafts stored before
    /// <see cref="Draft.SavedName"/> existed use the name in the recent files.
    /// </summary>
    private async Task<bool> IsRenamedRegistryDrawingAsync(Draft draft, CancellationToken cancellationToken)
    {
        if (draft.Kind is not (DrawingFileKind.EndProfile or DrawingFileKind.Locality)) return false;
        var savedName = draft.SavedName
            ?? (await workbench.GetRecentFilesAsync(cancellationToken)).FirstOrDefault(f => f.Id == draft.Id)?.Name;
        return savedName is not null && !string.Equals(savedName.Trim(), draft.Name.Trim(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The draft's end profile or locality drawing as a new one (<see cref="EndProfile.Copy(string)"/>,
    /// <see cref="LocalityDrawing.Copy(string)"/>): a new id, no external references (so it doesn't point to what the
    /// original is registered as in the Module Registry), revision 0 and no file.
    /// </summary>
    private static Draft AsNewDrawing(Draft draft)
    {
        var json = draft.Kind switch
        {
            DrawingFileKind.EndProfile => ModuleDrawFiles.Serialize(DrawingFileSerializer.DeserializeEndProfile(draft.Json).Copy(draft.Name)),
            DrawingFileKind.Locality => ModuleDrawFiles.Serialize(DrawingFileSerializer.DeserializeLocalityDrawing(draft.Json).Copy(draft.Name)),
            _ => throw new ArgumentException($"A {draft.Kind} isn't saved as a new drawing.", nameof(draft)),
        };
        var id = DrawingIdentity.Read(json).Id ?? throw new InvalidOperationException("The new drawing has no id.");
        return draft with { Id = id, Json = json, FileName = null, HandleId = null, SavedName = null, Revision = 0 };
    }

    /// <summary>
    /// Characters not allowed in file names on Windows, the strictest of the common systems. A fixed list, as
    /// <see cref="Path.GetInvalidFileNameChars"/> in the browser is the Unix one, which allows most of them.
    /// </summary>
    private const string InvalidFileNameCharacters = "<>:\"/\\|?*";

    /// <summary>
    /// The previous file name, so the browser can offer to replace the old file, or one made from the drawing's name,
    /// e.g. <c>Club hall.locality.json</c>. A legacy or former extension in the previous name becomes the current one. A
    /// previous name of another kind of drawing (<see cref="IsNamedForOtherKind"/>) isn't used.
    /// </summary>
    public static string SuggestedFileName(Draft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (!string.IsNullOrWhiteSpace(draft.FileName) && !IsNamedForOtherKind(draft)) return DrawingFileFormat.WithCurrentExtension(draft.FileName, draft.Kind);
        var name = new string([.. draft.Name.Trim().Select(c => char.IsControl(c) || InvalidFileNameCharacters.Contains(c) ? '-' : c)]);
        return $"{(name.Length == 0 ? draft.Kind.ToString() : name)}{DrawingFileFormat.Extension(draft.Kind)}";
    }

    /// <summary>Whether the draft's file is named for another kind of drawing, e.g. a layout drawing in a <c>.locality.json</c> file.</summary>
    public static bool IsNamedForOtherKind(Draft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        return draft.FileName is { } name && DrawingFileFormat.KindOf(name) is { } kind && kind != draft.Kind;
    }
}
