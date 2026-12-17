using System.Text.Json;
using Tellurian.Trains.Drawing.App.Settings;
using Tellurian.Trains.Drawing.App.Storage;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>Something registered in the Module Registry that a drawing can be given to: an end profile, a module or a meeting venue.</summary>
/// <param name="Id">Its id in the Registry.</param>
/// <param name="Name">What it is called.</param>
/// <param name="HasDrawing">It has a drawing, which is replaced.</param>
/// <param name="ConfigurationLabel">For a module that can be set up in several ways: which of them this is.</param>
public sealed record RegistryChoice(int Id, string Name, bool HasDrawing, string? ConfigurationLabel = null)
{
    /// <summary>The name with the configuration, or the id for a module registered without a name.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Title => $"{(string.IsNullOrWhiteSpace(Name) ? $"#{Id}" : Name)} {ConfigurationLabel}".Trim();
}

/// <summary>
/// Saves a drawing in the Module Registry as that of something registered there, adding or replacing its drawing (EX-11),
/// without going through a file: a module that is the Registry's, and any drawing that doesn't say what it is of, which the
/// user then chooses.
/// </summary>
public sealed class RegistryDrawingService(IWorkbench workbench, CatalogueService catalogues, ModuleRegistryClient registry, SettingsService settings, TimeProvider time)
{
    /// <summary>The fewest characters the Registry searches for among owners.</summary>
    public const int MinimumQueryLength = 3;

    /// <summary>The workbench value with what is remembered of the Registry's modules.</summary>
    public const string MemoryKey = "registry-modules";

    private readonly Dictionary<(string ApiKey, string? Scale), IReadOnlyList<RegistryModuleOwner>> _owners = [];
    private RegistryModuleMemory? _memory;

    /// <summary>The Registry's id of what the draft is a drawing of; null when it doesn't say.</summary>
    public static int? RegistryIdOf(Draft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        return draft.Kind switch
        {
            DrawingFileKind.EndProfile => CatalogueService.ModuleRegistryId(DrawingFileSerializer.DeserializeEndProfile(draft.Json)),
            DrawingFileKind.Locality => CatalogueService.ModuleRegistryId(DrawingFileSerializer.DeserializeLocalityDrawing(draft.Json).ExternalReferences),
            DrawingFileKind.Module => DrawingFileSerializer.DeserializeModule(draft.Json).Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId),
            _ => null,
        };
    }

    /// <summary>The Registry's end profiles of the draft's scale, or its meeting venues, as last fetched to the catalogue.</summary>
    public async Task<IReadOnlyList<RegistryChoice>> CatalogueChoicesAsync(Draft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var catalogue = await catalogues.GetAsync(cancellationToken);
        IEnumerable<RegistryChoice> choices;
        if (draft.Kind == DrawingFileKind.EndProfile)
        {
            var scale = DrawingFileSerializer.DeserializeEndProfile(draft.Json).Scale;
            var drawn = catalogue.EndProfiles.WithOutline().Select(p => p.Id).ToHashSet();
            choices = catalogue.EndProfiles.Where(p => string.Equals(p.Scale, scale, StringComparison.OrdinalIgnoreCase) && CatalogueService.ModuleRegistryId(p) is not null)
                .Select(p => new RegistryChoice(CatalogueService.ModuleRegistryId(p)!.Value, p.Designation, drawn.Contains(p.Id)));
        }
        else
        {
            choices = catalogue.Localities.Where(l => CatalogueService.ModuleRegistryId(l.ExternalReferences) is not null)
                .Select(l => new RegistryChoice(CatalogueService.ModuleRegistryId(l.ExternalReferences)!.Value, l.Name, l.HasDrawing));
        }
        return [.. choices.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Whose modules the user may edit: the user first, then those the Registry gives the user; administrators find others by <paramref name="query"/>.</summary>
    /// <remarks>Without a query, the answer is kept while the app runs: who the user may work for seldom changes.</remarks>
    /// <exception cref="ModuleRegistryException">There is no valid API key, or the Registry couldn't be reached.</exception>
    public async Task<IReadOnlyList<RegistryModuleOwner>> OwnersAsync(string? query, string? scale, CancellationToken cancellationToken = default)
    {
        var apiKey = await ApiKeyAsync(cancellationToken);
        var isOwn = string.IsNullOrWhiteSpace(query);
        var key = (apiKey, scale?.ToUpperInvariant());
        if (isOwn && _owners.TryGetValue(key, out var own)) return own;
        var owners = await registry.ModuleOwnersAsync(query, scale, apiKey, cancellationToken);
        if (isOwn) _owners[key] = owners;
        return owners;
    }

    /// <summary>The owner whose modules the user last chose to work with; null when none has been chosen with the current API key.</summary>
    public async Task<RegistryModuleOwner?> ChosenOwnerAsync(CancellationToken cancellationToken = default) =>
        (await MemoryAsync(cancellationToken))?.Owner;

    /// <summary>Remembers <paramref name="owner"/> as the one whose modules the user works with, also after the app is closed.</summary>
    public Task ChooseOwnerAsync(RegistryModuleOwner owner, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return RememberAsync(m => m.WithOwner(owner), cancellationToken);
    }

    /// <summary>The modules of <paramref name="owner"/> in <paramref name="scale"/> as last fetched, to show while they are fetched again; null when they never have been.</summary>
    public async Task<IReadOnlyList<RegistryChoice>?> RememberedModulesAsync(RegistryModuleOwner owner, string? scale, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return (await MemoryAsync(cancellationToken))?.ModulesOf(owner, scale);
    }

    /// <summary>The modules of <paramref name="owner"/> that the user may edit, in <paramref name="scale"/> when given; remembered for the next time.</summary>
    /// <exception cref="ModuleRegistryException">There is no valid API key, or the Registry couldn't be reached.</exception>
    public async Task<IReadOnlyList<RegistryChoice>> ModulesAsync(RegistryModuleOwner owner, string? scale, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        IReadOnlyList<RegistryChoice> modules = [.. (await registry.ModulesAsync(owner, scale, await ApiKeyAsync(cancellationToken), cancellationToken))
            .Where(m => scale is null || string.Equals(m.Scale, scale, StringComparison.OrdinalIgnoreCase))
            .Select(m => new RegistryChoice(m.Id, m.Name ?? string.Empty, m.HasDrawing, m.ConfigurationLabel))
            .OrderBy(c => c.Title, StringComparer.CurrentCultureIgnoreCase)];
        await RememberAsync(m => m.WithModules(owner, scale, modules), cancellationToken);
        return modules;
    }

    /// <summary>The memory of the Registry's modules for the current API key; null without a valid key or when nothing is remembered with it.</summary>
    private async Task<RegistryModuleMemory?> MemoryAsync(CancellationToken cancellationToken)
    {
        if (await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return null;
        if (_memory is null)
        {
            var json = await workbench.GetValueAsync(MemoryKey, cancellationToken);
            try
            {
                _memory = json is null ? null : JsonSerializer.Deserialize(json, RegistryJsonContext.Default.RegistryModuleMemory);
            }
            catch (JsonException)
            {
                _memory = null; // Only a memory: it is fetched again.
            }
        }
        return _memory?.IsFor(apiKey) == true ? _memory : null;
    }

    private async Task RememberAsync(Func<RegistryModuleMemory, RegistryModuleMemory> change, CancellationToken cancellationToken)
    {
        if (await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return;
        _memory = change(await MemoryAsync(cancellationToken) ?? RegistryModuleMemory.For(apiKey));
        await workbench.SetValueAsync(MemoryKey, JsonSerializer.Serialize(_memory, RegistryJsonContext.Default.RegistryModuleMemory), cancellationToken);
    }

    /// <summary>The scale of the module in a draft; null when it isn't stated.</summary>
    public static string? ScaleOf(Draft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        return DrawingFileSerializer.DeserializeModule(draft.Json).Module.Standard?.Scale?.ShortName;
    }

    /// <summary>
    /// Opens the Registry's drawing of <paramref name="module"/> as a draft, to change it and save it there again; null when it has
    /// none. A draft of the module with unsaved changes is continued rather than replaced, so no work is lost.
    /// </summary>
    /// <exception cref="ModuleRegistryException">There is no valid API key, or the Registry couldn't be reached.</exception>
    /// <exception cref="DrawingFileException">The drawing can't be read by this version of the app.</exception>
    public async Task<Draft?> OpenModuleAsync(RegistryChoice module, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(module);
        var drafts = await workbench.GetDraftsAsync(cancellationToken);
        var existing = drafts.FirstOrDefault(d => IsDraftOf(d, module.Id));
        if (existing is { HasUnsavedChanges: true } or { Layout.HasChanges: true }) return existing;
        if (await registry.ModuleDrawingAsync(module.Id, await ApiKeyAsync(cancellationToken), cancellationToken) is not { } file) return null;
        // One module's drawing can have been started from another's, whose draft then has its id.
        if (existing is not null) file.Module.Id = existing.Id;
        else if (file.Module.Id is not { } id || drafts.Any(d => d.Id == id)) file.Module.Id = Guid.NewGuid();
        var json = ModuleDrawFiles.Serialize(file);
        var identity = DrawingIdentity.Read(json);
        var draft = new Draft { Id = file.Module.Id.Value, Kind = DrawingFileKind.Module, Name = identity.Name, SavedName = identity.Name, Json = json, Revision = identity.Revision, Modified = time.GetUtcNow(), Layout = existing?.Layout };
        await workbench.SaveDraftAsync(draft, cancellationToken);
        return draft;
    }

    private static bool IsDraftOf(Draft draft, int registryModuleId)
    {
        if (draft.Kind != DrawingFileKind.Module) return false;
        try
        {
            return RegistryIdOf(draft) == registryModuleId;
        }
        catch (DrawingFileException)
        {
            return false;
        }
    }

    /// <summary>The measures the Registry has of a module without a drawing, to start drawing it from; null when they can't be had: it can be drawn anyway.</summary>
    public async Task<AutoDrawParameters?> AutoDrawParametersAsync(int moduleId, CancellationToken cancellationToken = default)
    {
        if (await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return null;
        try
        {
            return await registry.AutoDrawParametersAsync(moduleId, apiKey, cancellationToken);
        }
        catch (ModuleRegistryException)
        {
            return null;
        }
    }

    /// <summary>
    /// The revision of the Registry's drawing of the module in the draft, for replacing one that is newer than the draft; null
    /// when the Registry has none or doesn't tell.
    /// </summary>
    public async Task<int?> StoredModuleRevisionAsync(Draft draft, RegistryChoice? choice, CancellationToken cancellationToken = default)
    {
        if ((choice?.Id ?? RegistryIdOf(draft)) is not int id || await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return null;
        try
        {
            return (await registry.ModuleDrawingAsync(id, apiKey, cancellationToken))?.Module.Revision;
        }
        catch (Exception ex) when (ex is ModuleRegistryException or DrawingFileException)
        {
            return null;
        }
    }

    /// <summary>
    /// The id of the draft that the drawing has when it is that of <paramref name="choice"/>: an end profile and a locality
    /// take the id of the catalogue's entry, which can have a draft of its own already; a module keeps its own.
    /// </summary>
    public async Task<Guid> DraftIdAsync(Draft draft, RegistryChoice choice, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(choice);
        var catalogue = await catalogues.GetAsync(cancellationToken);
        return draft.Kind switch
        {
            DrawingFileKind.EndProfile => EndProfileOf(catalogue, choice).Id,
            DrawingFileKind.Locality => LocalityOf(catalogue, choice).Id,
            _ => draft.Id,
        };
    }

    /// <summary>
    /// Saves the drawing in the draft <paramref name="draftId"/> in the Registry as a new revision: as that of what it says it is
    /// of, or of <paramref name="choice"/>, whose name and identity it then takes. The draft is only changed when the Registry
    /// has saved it.
    /// </summary>
    /// <param name="draftId">The draft.</param>
    /// <param name="choice">What it is a drawing of; null when it says so itself.</param>
    /// <param name="replacedRevision">For a module: the revision of the Registry's drawing, when the user has chosen to replace it though it may be newer.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How it went, and the draft as it is then, which has another id when the drawing took the identity of an end profile or locality.</returns>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached.</exception>
    public async Task<(DrawingUploadResult Result, Draft Draft)> SaveAsync(Guid draftId, RegistryChoice? choice = null, int? replacedRevision = null, CancellationToken cancellationToken = default)
    {
        var draft = await workbench.GetDraftAsync(draftId, cancellationToken) ?? throw new KeyNotFoundException($"There is no draft {draftId}.");
        var catalogue = await catalogues.GetAsync(cancellationToken);
        DrawingUploadResult result;
        string? json = null;
        switch (draft.Kind)
        {
            case DrawingFileKind.EndProfile:
                var profile = DrawingFileSerializer.DeserializeEndProfile(draft.Json);
                if (choice is not null) profile = DrawingOf(profile, EndProfileOf(catalogue, choice));
                (result, var uploadedProfile) = await catalogues.UploadToModuleRegistryAsync(profile, cancellationToken);
                if (uploadedProfile is not null) json = ModuleDrawFiles.Serialize(uploadedProfile);
                break;
            case DrawingFileKind.Locality:
                var locality = DrawingFileSerializer.DeserializeLocalityDrawing(draft.Json);
                if (choice is not null) locality = DrawingOf(locality, LocalityOf(catalogue, choice));
                (result, var uploadedLocality) = await catalogues.UploadToModuleRegistryAsync(locality, cancellationToken);
                if (uploadedLocality is not null) json = ModuleDrawFiles.Serialize(uploadedLocality);
                break;
            case DrawingFileKind.Module:
                (result, json) = await UploadModuleAsync(DrawingFileSerializer.DeserializeModule(draft.Json), choice, replacedRevision, cancellationToken);
                break;
            default:
                throw new ArgumentException($"A {draft.Kind} isn't saved in the Registry.", nameof(draftId));
        }
        if (json is null) return (result, draft);

        var identity = DrawingIdentity.Read(json);
        var saved = draft with
        {
            Id = identity.Id ?? draft.Id,
            Name = identity.Name,
            SavedName = choice is null ? draft.SavedName : identity.Name,
            Json = json,
            Revision = identity.Revision,
            // Saved in the Registry counts as saved, also when a file of it lacks the changes (decided 2026-12-16).
            HasUnsavedChanges = false,
            Modified = time.GetUtcNow(),
        };
        await workbench.SaveDraftAsync(saved, cancellationToken);
        if (saved.Id != draft.Id) await workbench.DeleteDraftAsync(draft.Id, cancellationToken);
        return (result, saved);
    }

    private async Task<(DrawingUploadResult Result, string? Json)> UploadModuleAsync(ModuleFileContent file, RegistryChoice? choice, int? replacedRevision, CancellationToken cancellationToken)
    {
        var module = file.Module;
        if ((choice?.Id ?? module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId)) is not int registryId) return (new(DrawingUploadStatus.NotInRegistry), null);
        if (await settings.ApiKeyAsync(cancellationToken) is not { } apiKey) return (new(DrawingUploadStatus.NoApiKey), null);
        if (choice is not null)
        {
            if (!string.IsNullOrWhiteSpace(choice.Name)) module.Name = choice.Name;
            module.ConfigurationLabel = choice.ConfigurationLabel;
            module.ExternalReferences = ExternalReferences.WithModuleRegistryId(module.ExternalReferences, ExternalReferences.ModuleId, registryId);
        }
        module.Revision = Math.Max(module.Revision, replacedRevision ?? 0) + 1;
        var json = ModuleDrawFiles.Serialize(file);
        var result = await registry.UploadModuleDrawingAsync(registryId, json, apiKey, cancellationToken);
        if (result.Status == DrawingUploadStatus.Saved && await MemoryAsync(cancellationToken) is not null) await RememberAsync(m => m.WithDrawingOf(registryId), cancellationToken);
        return (result, result.Status == DrawingUploadStatus.Saved ? json : null);
    }

    private static EndProfile EndProfileOf(Catalogue catalogue, RegistryChoice choice) =>
        catalogue.EndProfiles.FirstOrDefault(p => CatalogueService.ModuleRegistryId(p) == choice.Id) ?? throw new KeyNotFoundException($"The catalogue has no end profile {choice.Id} of the Registry's.");

    private static CatalogueLocality LocalityOf(Catalogue catalogue, RegistryChoice choice) =>
        catalogue.Localities.FirstOrDefault(l => CatalogueService.ModuleRegistryId(l.ExternalReferences) == choice.Id) ?? throw new KeyNotFoundException($"The catalogue has no locality {choice.Id} of the Registry's.");

    /// <summary>The shape of <paramref name="drawing"/> as the end profile <paramref name="entry"/>, which keeps its identity, designation and standards.</summary>
    private static EndProfile DrawingOf(EndProfile drawing, EndProfile entry) => drawing.With(p =>
    {
        p.Id = entry.Id;
        p.Designation = entry.Designation;
        p.Standards = [.. entry.Standards];
        p.IsDefault = entry.IsDefault;
        p.ExternalReferences = entry.ExternalReferences is null ? null : new(entry.ExternalReferences);
    });

    private static LocalityDrawing DrawingOf(LocalityDrawing drawing, CatalogueLocality entry) => entry.WithDrawing(drawing).Drawing!.With(l =>
    {
        l.Name = entry.Name;
        l.Address = entry.Address;
    });

    private async Task<string> ApiKeyAsync(CancellationToken cancellationToken) =>
        await settings.ApiKeyAsync(cancellationToken) ?? throw new ModuleRegistryException(ModuleRegistryFailure.NoApiKey, "No API key.");
}
