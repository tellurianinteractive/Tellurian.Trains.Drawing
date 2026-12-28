using Tellurian.Trains.Drawing.App.Catalogues;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Settings;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.App.Layouts;

/// <summary>
/// Gets modules for a layout drawing (HP-2), from files or from a meeting layout of the Module Registry, and takes the
/// changes made to them in the module editor back to it (HP-16). A module from a file is changed in the layout drawing
/// directly. A module from the Registry is saved there, and the layout drawing gets it as it is read back, since the
/// Registry writes what it owns, such as the owners and the station's tracks, into the drawing.
/// </summary>
public sealed class LayoutModuleService(IWorkbench workbench, IFileService files, CatalogueService catalogues, ModuleRegistryClient registry, SettingsService settings, TimeProvider time)
{
    private static readonly DrawingFileKind[] ModuleKind = [DrawingFileKind.Module];

    /// <summary>Lets the user pick module files, a ZIP archive with them or a folder; null when cancelled.</summary>
    public async Task<CollectedModules?> PickAsync(ImportSourceKind source, CancellationToken cancellationToken = default)
    {
        DrawingImportResult? result;
        switch (source)
        {
            case ImportSourceKind.Files:
                var picked = await files.OpenAsync(FileTypes.Of(ModuleKind), multiple: true, cancellationToken);
                result = picked is null ? null : DrawingImport.FromFiles(picked.Select(f => ImportSource.FromText(f.Name, f.Text)), ModuleKind);
                break;
            case ImportSourceKind.Archive:
                await using (var archive = await files.OpenArchiveAsync(cancellationToken))
                {
                    result = archive is null ? null : DrawingImport.FromZip(archive, ModuleKind);
                }
                break;
            default:
                var folder = await files.OpenFolderAsync(FileTypes.Of(ModuleKind), cancellationToken);
                result = folder is null ? null : DrawingImport.FromFiles(folder.Files.Select(f => ImportSource.FromText(f.Name, f.Text)), ModuleKind);
                break;
        }
        return result is null ? null : Read(result.Files.Select(f => (f.Name, f.Json, (string?)null)), result.Problems, registryLayoutId: null);
    }

    /// <summary>Lets the user pick one module file, e.g. with the drawing of a module that has none; null when cancelled.</summary>
    public async Task<CollectedModules?> PickOneAsync(CancellationToken cancellationToken = default) =>
        await files.OpenAsync(FileTypes.Of(ModuleKind), multiple: false, cancellationToken) is [var file, ..]
            ? Read([(file.Name, file.Text, null)], [], registryLayoutId: null)
            : null;

    /// <summary>The meeting layouts in the Registry with registered modules of <paramref name="scale"/>; those at the locality <paramref name="localityId"/> first.</summary>
    /// <exception cref="ModuleRegistryException">There is no API key in the settings, or the Registry couldn't be reached or didn't accept the key.</exception>
    public async Task<IReadOnlyList<RegistryLayout>> RegistryLayoutsAsync(string? scale, Guid? localityId, CancellationToken cancellationToken = default) =>
        [.. (await registry.LayoutsAsync(scale, await ApiKeyAsync(cancellationToken), cancellationToken))
            .OrderByDescending(l => localityId is not null && l.VenueLocalityId == localityId).ThenBy(l => l.StartDate)];

    /// <summary>All modules registered for a meeting layout, also those without a drawing; null when the Registry doesn't give the layout any more.</summary>
    /// <exception cref="ModuleRegistryException">There is no API key in the settings, or the Registry couldn't be reached or didn't accept the key.</exception>
    public async Task<CollectedModules?> DownloadAsync(int registryLayoutId, CancellationToken cancellationToken = default) =>
        await registry.LayoutModulesAsync(registryLayoutId, await ApiKeyAsync(cancellationToken), cancellationToken) is { } answer
            ? Read(answer.Modules.Select(m => ($"{m.ModuleId}", m.File.GetRawText(), m.ResponsiblePerson)), [], registryLayoutId)
            : null;

    /// <summary>
    /// Opens the module <paramref name="moduleId"/> of the layout drawing <paramref name="plan"/> as a draft for the module
    /// editor. A draft of the module that has changes the layout drawing lacks is continued rather than replaced, so no
    /// work is lost.
    /// </summary>
    public async Task<Draft> EditAsync(LayoutDrawing plan, int moduleId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var placed = plan.Layout.FindModule(moduleId) ?? throw new KeyNotFoundException($"The layout drawing has no module {moduleId}.");
        var file = plan.Layout.FileOf(placed);
        var existing = await ExistingDraftAsync(plan, placed, cancellationToken);
        if (existing is not null && HasChangesToContinue(existing, plan, placed, file))
        {
            var continued = existing with { Layout = Link(plan, placed, hasChanges: true) };
            await workbench.SaveDraftAsync(continued, cancellationToken);
            return continued;
        }
        return await OpenAsync(plan, placed, file, existing, isNewDrawing: false, cancellationToken);
    }

    /// <summary>
    /// Opens <paramref name="drawn"/> as a draft of the drawing of a module that had none, e.g. one just made from a
    /// template or read from a file, to be checked in the module editor before the layout drawing gets it.
    /// </summary>
    public async Task<Draft> DrawAsync(LayoutModuleTarget target, ModuleFileContent drawn, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        var existing = await ExistingDraftAsync(target.Plan, target.Placed, cancellationToken);
        return await OpenAsync(target.Plan, target.Placed, drawn.AsDrawingOf(target.Placed), existing, isNewDrawing: true, cancellationToken);
    }

    /// <summary>The module <paramref name="moduleId"/> of the layout drawing <paramref name="layoutDrawingId"/>; null when there is no such draft or module.</summary>
    public async Task<LayoutModuleTarget?> FindAsync(Guid layoutDrawingId, int moduleId, CancellationToken cancellationToken = default)
    {
        if (await workbench.GetDraftAsync(layoutDrawingId, cancellationToken) is not { Kind: DrawingFileKind.Layout } draft) return null;
        var plan = DrawingFileSerializer.DeserializeLayoutDrawing(draft.Json);
        return plan.Layout.FindModule(moduleId) is { } placed ? new(plan, placed) : null;
    }

    /// <summary>
    /// The measures and exits the Registry has of a module without a drawing, to start drawing it from; null when it isn't
    /// the Registry's, or they can't be had, e.g. since the user may not edit the module: it can be drawn anyway.
    /// </summary>
    public async Task<AutoDrawParameters?> AutoDrawParametersAsync(PlacedModule placed, CancellationToken cancellationToken = default)
    {
        if (!placed.IsFromRegistry || await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return null;
        try
        {
            return await registry.AutoDrawParametersAsync(placed.RegistryModuleId!.Value, apiKey, cancellationToken);
        }
        catch (ModuleRegistryException)
        {
            return null;
        }
    }

    /// <summary>The modules of the layout drawing <paramref name="layoutDrawingId"/> that have a draft with changes it lacks, by their id there.</summary>
    public async Task<IReadOnlySet<int>> ModulesWithChangesAsync(Guid layoutDrawingId, CancellationToken cancellationToken = default) =>
        (await workbench.GetDraftsAsync(cancellationToken)).Select(d => d.Layout).OfType<LayoutLink>()
            .Where(l => l.LayoutDrawingId == layoutDrawingId && l.HasChanges).Select(l => l.ModuleId).ToHashSet();

    /// <summary>
    /// Takes the changes of the module draft <paramref name="draftId"/> back to the layout drawing it was opened from. A
    /// module from the Registry is saved there first, as a new revision, and the layout drawing gets what is read back;
    /// when the Registry doesn't save it, the layout drawing isn't changed. Without a valid API key it is changed directly.
    /// </summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, so the drawing wasn't saved there.</exception>
    public async Task<LayoutModuleSaved> SaveAsync(Guid draftId, CancellationToken cancellationToken = default)
    {
        var draft = await workbench.GetDraftAsync(draftId, cancellationToken) ?? throw new KeyNotFoundException($"There is no draft {draftId}.");
        if (draft.Layout is not { } link || await FindAsync(link.LayoutDrawingId, link.ModuleId, cancellationToken) is not { } target || !IsDraftOf(draft, target.Placed))
            return new(LayoutModuleSaveStatus.NoLayoutDrawing);
        var file = DrawingFileSerializer.DeserializeModule(draft.Json);
        // Without a valid API key the user exchanges files with the Registry by hand, so the module is changed here as one from a file is.
        if (target.Placed.IsFromRegistry && await settings.ApiKeyAsync(cancellationToken) is not null) return await SaveInRegistryAsync(draft, target, file, cancellationToken);
        await UpdateLayoutDrawingAsync(target, file, cancellationToken);
        await workbench.SaveDraftAsync(draft with { Layout = link with { HasChanges = false } }, cancellationToken);
        return new(LayoutModuleSaveStatus.Saved);
    }

    private async Task<LayoutModuleSaved> SaveInRegistryAsync(Draft draft, LayoutModuleTarget target, ModuleFileContent file, CancellationToken cancellationToken)
    {
        if (await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return new(LayoutModuleSaveStatus.NotUploaded, new(DrawingUploadStatus.NoApiKey));
        var (moduleId, layoutId) = (target.Placed.RegistryModuleId!.Value, target.Placed.RegistryLayoutId!.Value);
        file.Module.Revision = Math.Max(file.Module.Revision, target.Placed.Module.Revision) + 1;
        file.Module.ExternalReferences = ExternalReferences.WithModuleRegistryId(file.Module.ExternalReferences, ExternalReferences.ModuleId, moduleId);
        var json = ModuleDrawFiles.Serialize(file);
        var result = await registry.UploadModuleDrawingAsync(moduleId, json, apiKey, cancellationToken);
        if (result.Status != DrawingUploadStatus.Saved) return new(LayoutModuleSaveStatus.NotUploaded, result);

        // Kept at once with its new revision, so that a new try isn't refused as older when it can't be read back now.
        draft = draft with { Json = json, Revision = file.Module.Revision, HasUnsavedChanges = false, Modified = time.GetUtcNow(), Layout = Link(target.Plan, target.Placed, hasChanges: true) };
        await workbench.SaveDraftAsync(draft, cancellationToken);
        try
        {
            var answer = await registry.LayoutModulesAsync(layoutId, apiKey, cancellationToken);
            if (answer?.Modules.FirstOrDefault(m => m.ModuleId == moduleId) is not { } module) return new(LayoutModuleSaveStatus.NotReadBack);
            var readBack = DrawingFileSerializer.DeserializeModule(module.File.GetRawText());
            await UpdateLayoutDrawingAsync(target, readBack, cancellationToken);
            // The draft goes on from what the Registry has, under the id that the workbench knows it by.
            readBack.Module.Id = draft.Id;
            json = ModuleDrawFiles.Serialize(readBack);
            var name = DrawingIdentity.Read(json).Name;
            await workbench.SaveDraftAsync(draft with { Json = json, Name = name, SavedName = name, Revision = readBack.Module.Revision, Layout = Link(target.Plan, target.Placed, hasChanges: false) }, cancellationToken);
            return new(LayoutModuleSaveStatus.Saved);
        }
        catch (Exception ex) when (ex is ModuleRegistryException or DrawingFileException)
        {
            return new(LayoutModuleSaveStatus.NotReadBack);
        }
    }

    private async Task UpdateLayoutDrawingAsync(LayoutModuleTarget target, ModuleFileContent file, CancellationToken cancellationToken)
    {
        var catalogue = await catalogues.GetAsync(cancellationToken);
        target.Plan.Layout.Update(target.Placed, file, catalogue.FindStandard);
        if (await workbench.GetDraftAsync(target.Plan.Id, cancellationToken) is not { } draft) return;
        await workbench.SaveDraftAsync(draft with { Json = ModuleDrawFiles.Serialize(target.Plan), HasUnsavedChanges = true, Modified = time.GetUtcNow() }, cancellationToken);
    }

    /// <summary>The module's draft, if any: the one opened from this layout drawing, or else one opened otherwise.</summary>
    private async Task<Draft?> ExistingDraftAsync(LayoutDrawing plan, PlacedModule placed, CancellationToken cancellationToken)
    {
        var linked = (await workbench.GetDraftsAsync(cancellationToken)).FirstOrDefault(d => IsLinkedTo(d, plan, placed) && IsDraftOf(d, placed));
        if (linked is not null || placed.Module.Id is not { } id) return linked;
        return await workbench.GetDraftAsync(id, cancellationToken) is { } draft && IsDraftOf(draft, placed) ? draft : null;
    }

    private static bool IsLinkedTo(Draft draft, LayoutDrawing plan, PlacedModule placed) =>
        draft.Layout is { } link && link.LayoutDrawingId == plan.Id && link.ModuleId == placed.Id;

    /// <summary>
    /// Whether the draft is of this module. One registered module's drawing can have been started from another's, and then
    /// has its id, so registered modules are told apart by their ids in the Registry.
    /// </summary>
    private static bool IsDraftOf(Draft draft, PlacedModule placed)
    {
        if (draft.Kind != DrawingFileKind.Module) return false;
        if (placed.RegistryModuleId is not int registryId) return draft.Id == placed.Module.Id;
        try
        {
            return DrawingFileSerializer.DeserializeModule(draft.Json).Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId) is int own ? own == registryId : draft.Id == placed.Module.Id;
        }
        catch (DrawingFileException)
        {
            return false;
        }
    }

    private static bool HasChangesToContinue(Draft draft, LayoutDrawing plan, PlacedModule placed, ModuleFileContent inLayout) =>
        IsLinkedTo(draft, plan, placed)
            ? draft.Layout!.HasChanges
            : (draft.HasUnsavedChanges || draft.Layout is { HasChanges: true })
                && ModuleDrawFiles.Serialize(DrawingFileSerializer.DeserializeModule(draft.Json)) != ModuleDrawFiles.Serialize(inLayout);

    private async Task<Draft> OpenAsync(LayoutDrawing plan, PlacedModule placed, ModuleFileContent file, Draft? existing, bool isNewDrawing, CancellationToken cancellationToken)
    {
        if (existing is not null) file.Module.Id = existing.Id;
        else if (file.Module.Id is not { } given || await workbench.GetDraftAsync(given, cancellationToken) is not null) file.Module.Id = Guid.NewGuid(); // none, or another module's draft has it
        var json = ModuleDrawFiles.Serialize(file);
        var identity = DrawingIdentity.Read(json);
        var draft = new Draft
        {
            Id = file.Module.Id.Value,
            Kind = DrawingFileKind.Module,
            Name = identity.Name,
            Json = json,
            FileName = existing?.FileName,
            HandleId = existing?.HandleId,
            SavedName = existing?.SavedName ?? identity.Name,
            HasUnsavedChanges = isNewDrawing || existing is { HasUnsavedChanges: true },
            Revision = identity.Revision,
            Modified = time.GetUtcNow(),
            Layout = Link(plan, placed, isNewDrawing),
        };
        await workbench.SaveDraftAsync(draft, cancellationToken);
        return draft;
    }

    private static LayoutLink Link(LayoutDrawing plan, PlacedModule placed, bool hasChanges) => new(plan.Id, plan.Name, placed.Id, placed.IsFromRegistry, hasChanges);

    private static CollectedModules Read(IEnumerable<(string Name, string Json, string? ResponsiblePerson)> texts, IEnumerable<ImportProblem> problems, int? registryLayoutId)
    {
        var modules = new List<CollectedModule>();
        var unread = problems.ToList();
        foreach (var (name, json, responsiblePerson) in texts)
        {
            try
            {
                modules.Add(new(name, DrawingFileSerializer.DeserializeModule(json), responsiblePerson));
            }
            catch (DrawingFileException ex)
            {
                unread.Add(new(name, ex.Message));
            }
        }
        return new(modules, unread, registryLayoutId);
    }

    private async Task<string> ApiKeyAsync(CancellationToken cancellationToken) =>
        await settings.ApiKeyAsync(cancellationToken) ?? throw new ModuleRegistryException(ModuleRegistryFailure.NoApiKey, "No API key.");
}
