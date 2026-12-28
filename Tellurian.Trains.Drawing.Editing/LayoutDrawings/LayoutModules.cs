using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The modules of a layout drawing as a collection (HP-2): taking in module files, updating a module when its drawing has
/// changed (HP-16), and getting a module out again as a module file for the module editor. A module that isn't in any line
/// is in the layout drawing but not placed in the locality yet.
/// </summary>
/// <remarks>
/// These change the layout drawing they are given, so an editor uses them on a copy (<c>plan.With(…)</c>).
/// Where a module comes from is on the <see cref="PlacedModule"/>: one downloaded from a meeting layout of the Module
/// Registry has the layout's id there in its external references (<see cref="LayoutIdKey"/>).
/// </remarks>
public static class LayoutModules
{
    /// <summary>In the Registry's entry of a placed module's external references: the Registry's id of the meeting layout it was downloaded from.</summary>
    public const string LayoutIdKey = "layoutId";

    extension(PlacedModule placed)
    {
        /// <summary>The Registry's id of the module; null when it isn't registered there, or that isn't known.</summary>
        public int? RegistryModuleId => placed.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId);

        /// <summary>The Registry's id of the meeting layout the module was downloaded from; null for one from a file.</summary>
        public int? RegistryLayoutId => placed.ExternalReferences.ModuleRegistryId(LayoutIdKey);

        /// <summary>
        /// The module was downloaded from a meeting layout of the Registry, so changes to it are saved there and read back;
        /// changes to any other module are made in the layout drawing directly.
        /// </summary>
        public bool IsFromRegistry => placed.RegistryLayoutId is not null && placed.RegistryModuleId is not null;
    }

    extension(LayoutDrawingContent layout)
    {
        /// <summary>
        /// The same module as <paramref name="module"/>, if the layout has it: the one with the same Registry id when both
        /// have one, since one module's drawing can have been made from another's; else the one with the same drawing id.
        /// </summary>
        public PlacedModule? FindSame(Module module)
        {
            ArgumentNullException.ThrowIfNull(module);
            var registryId = module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId);
            return layout.Modules.FirstOrDefault(m => registryId is not null && m.RegistryModuleId == registryId)
                ?? layout.Modules.FirstOrDefault(m => (registryId is null || m.RegistryModuleId is null) && module.Id is { } id && m.Module.Id == id);
        }

        /// <summary>
        /// Takes in the module of <paramref name="file"/> with the end profiles and standard it needs: adds it, or updates
        /// it when the layout has it already, since a module is one physical object (HP-7).
        /// </summary>
        /// <param name="file">The module file.</param>
        /// <param name="registryLayoutId">The Registry's id of the meeting layout it was downloaded from; null for a file.</param>
        /// <param name="findStandard">Finds the complete standard, as the module may name its standard only.</param>
        /// <param name="isRegistryUsed">
        /// Whether the user's app talks to the Registry. Then a file doesn't replace a module from there; without it, the user
        /// exchanges files with the Registry by hand, so a corrected file must update the module.
        /// </param>
        /// <param name="responsiblePerson">
        /// Who brings the module to the meeting, as registered there (HP-26); null when not known, and then the one given before stays.
        /// </param>
        /// <returns>What was done, and the module in the layout, if any.</returns>
        public (LayoutModuleChange Change, PlacedModule? Placed) Take(ModuleFileContent file, int? registryLayoutId = null, Func<Guid, ModuleStandard?>? findStandard = null, bool isRegistryUsed = true, string? responsiblePerson = null)
        {
            ArgumentNullException.ThrowIfNull(file);
            if (layout.Scale is { } scale && file.Module.Standard?.Scale is { } own && !string.Equals(scale.ShortName, own.ShortName, StringComparison.OrdinalIgnoreCase))
                return (LayoutModuleChange.OtherScale, null);
            if (layout.FindSame(file.Module) is { } existing)
            {
                if (registryLayoutId is null && isRegistryUsed && existing.IsFromRegistry) return (LayoutModuleChange.IsFromRegistry, existing);
                if (registryLayoutId is int id) existing.ExternalReferences = FromLayout(existing, id);
                if (!string.IsNullOrWhiteSpace(responsiblePerson)) existing.ResponsiblePerson = responsiblePerson.Trim();
                layout.Update(existing, file, findStandard);
                return (LayoutModuleChange.Updated, existing);
            }
            var placed = layout.Place(file.Module.Copy());
            placed.Module.CompleteEnds();
            if (registryLayoutId is int layoutId) placed.ExternalReferences = FromLayout(placed, layoutId);
            if (!string.IsNullOrWhiteSpace(responsiblePerson)) placed.ResponsiblePerson = responsiblePerson.Trim();
            layout.IncludeNeedsOf(file, findStandard);
            return (LayoutModuleChange.Added, placed);
        }

        /// <summary>
        /// Makes the placed module what <paramref name="file"/> says, e.g. after its drawing was corrected (HP-16). It keeps
        /// its id in the layout, the id of its operation location and those of its tracks with the same designation, or
        /// else the same id in the drawing, so whatever refers to them still does.
        /// </summary>
        public void Update(PlacedModule placed, ModuleFileContent file, Func<Guid, ModuleStandard?>? findStandard = null)
        {
            ArgumentNullException.ThrowIfNull(placed);
            ArgumentNullException.ThrowIfNull(file);
            var before = placed.Module;
            var fresh = layout.Place(file.Module.Copy());
            layout.Modules = [.. layout.Modules.Where(m => !ReferenceEquals(m, fresh))];
            KeepTrackIds(before, fresh.Module);
            if (before.OperationLocation is { } former)
            {
                var location = fresh.Module.OperationLocation;
                // By reference: two locations are equal when they have the same signature, also when both have none.
                layout.Layout.OperationLocations = [.. layout.Layout.OperationLocations.Where(l => !ReferenceEquals(l, former))];
                if (location is null) layout.RemoveStretchesOf(former.Id);
                else
                {
                    location.Id = former.Id;
                    foreach (var track in location.Tracks) track.StationId = location.Id;
                }
            }
            placed.Module = fresh.Module;
            placed.Module.CompleteEnds();
            layout.IncludeNeedsOf(file, findStandard);
            layout.RemoveUnusedEndProfiles();
        }

        /// <summary>
        /// Takes the module <paramref name="id"/> out of the layout, with its operation location and the end profiles only
        /// it used. A module that is in a line stays, as the line needs it; false then, or when there is no such module.
        /// </summary>
        public bool Remove(int id)
        {
            if (layout.FindModule(id) is not { } placed || layout.FindEntry(id) is not null) return false;
            layout.Modules = [.. layout.Modules.Where(m => m.Id != id)];
            if (placed.Module.OperationLocation is { } location)
            {
                layout.Layout.OperationLocations = [.. layout.Layout.OperationLocations.Where(l => !ReferenceEquals(l, location))];
                layout.RemoveStretchesOf(location.Id);
            }
            layout.RemoveUnusedEndProfiles();
            return true;
        }

        /// <summary>
        /// The module as a module file, with its tracks numbered as in its own drawing and the end profiles it uses, for the
        /// module editor. The layout isn't changed.
        /// </summary>
        public ModuleFileContent FileOf(PlacedModule placed)
        {
            ArgumentNullException.ThrowIfNull(placed);
            var module = placed.Module.Copy();
            module.RemoveAddedEnds();
            var ids = new Dictionary<int, int>();
            // Those that have an id in the drawing first, so that the others get ids that are free there.
            foreach (var track in module.Tracks.OrderBy(t => t.SourceId is null))
            {
                var id = track.SourceId is int own && !ids.ContainsValue(own) ? own : ids.Values.DefaultIfEmpty(0).Max() + 1;
                ids[track.Id] = id;
            }
            foreach (var track in module.Tracks)
            {
                track.Id = ids[track.Id];
                track.SourceId = null;
            }
            Renumber(module.Drawing, ids);
            if (module.OperationLocation is { } location)
            {
                location.Id = 0;
                location.LayoutId = 0;
                location.Layout = null!;
            }
            return FileOf(module, layout.FindEndProfile);
        }

        /// <summary>Adds the end profiles and the standard of <paramref name="file"/>; an end profile the layout has is replaced by a later revision.</summary>
        private void IncludeNeedsOf(ModuleFileContent file, Func<Guid, ModuleStandard?>? findStandard)
        {
            foreach (var profile in file.EndProfiles)
            {
                if (layout.FindEndProfile(profile.Id) is { } existing && existing.Revision < profile.Revision)
                    layout.EndProfiles = [.. layout.EndProfiles.Select(p => ReferenceEquals(p, existing) ? profile : p)];
                else layout.Include(profile);
            }
            if (file.Module.Standard is { } standard) layout.Include((standard.Id is { } id ? findStandard?.Invoke(id) : null) ?? standard);
        }

        private void RemoveUnusedEndProfiles()
        {
            var used = layout.Modules.SelectMany(m => EndProfileIds(m.Module)).ToHashSet();
            layout.EndProfiles = [.. layout.EndProfiles.Where(p => used.Contains(p.Id))];
        }

        private void RemoveStretchesOf(int locationId) =>
            layout.Layout.TrackStretches = [.. layout.Layout.TrackStretches.Where(s => s.Start.Id != locationId && s.End.Id != locationId)];
    }

    /// <summary>
    /// The drawing <paramref name="drawn"/> as that of the module <paramref name="target"/> of a layout drawing, which had
    /// none: the module stays what it is called, who owns it, what it is registered as and which station it is, and takes
    /// everything else, such as the geometry and end profiles, from the drawing. Of a station, the tracks are the
    /// station's: what is drawn as a track keeps being so when the station has one with the same designation.
    /// </summary>
    public static ModuleFileContent AsDrawingOf(this ModuleFileContent drawn, PlacedModule target)
    {
        ArgumentNullException.ThrowIfNull(drawn);
        ArgumentNullException.ThrowIfNull(target);
        var from = target.Module;
        var module = drawn.Module.With(m =>
        {
            // Never the id of the drawing: it may be another module's, that this one's drawing is started from.
            m.Id = from.Id ?? Guid.NewGuid();
            m.Name = from.Name;
            m.Prefix = from.Prefix;
            m.Number = from.Number;
            m.HasFremoDesignation = from.HasFremoDesignation;
            m.ConfigurationLabel = from.ConfigurationLabel;
            m.PackageLabel = from.PackageLabel;
            m.ModuleOwners = from.ModuleOwners;
            m.Standard = from.Standard ?? m.Standard;
            m.Revision = from.Revision;
            m.ExternalReferences = from.ExternalReferences is null ? null : new(from.ExternalReferences);
        });
        if (from.OperationLocation is not null)
        {
            var station = from.Copy();
            var ids = new Dictionary<int, int>();
            var nextId = 1;
            foreach (var track in station.Tracks)
            {
                track.Id = nextId++;
                track.SourceId = null;
                if (module.Tracks.FirstOrDefault(t => SameDesignation(t, track)) is { } same) ids.TryAdd(same.Id, track.Id);
            }
            Renumber(module.Drawing, ids);
            module.OperationLocation = null;
            module.Tracks = [];
            var location = station.OperationLocation!;
            location.Id = 0;
            location.LayoutId = 0;
            location.Layout = null!;
            module.OperationLocation = location;
        }
        return FileOf(module, drawn.FindEndProfile);
    }

    /// <summary>The module file of <paramref name="module"/>; also when an end profile it names isn't known, which the editor then shows as missing.</summary>
    private static ModuleFileContent FileOf(Module module, Func<Guid, EndProfile?> findEndProfile)
    {
        var profiles = EndProfileIds(module).Distinct().Select(findEndProfile).OfType<EndProfile>().ToList();
        return profiles.Count == EndProfileIds(module).Distinct().Count()
            ? ModuleFileContent.Create(module, findEndProfile)
            : new() { Module = module, EndProfiles = profiles };
    }

    private static IEnumerable<Guid> EndProfileIds(Module module) =>
        module.Drawing.Exits.Select(e => e.EndProfile).Concat(module.Drawing.InternalJoints.Select(j => j.EndProfile)).OfType<CatalogueReference>().Select(r => r.Id);

    private static Dictionary<string, System.Text.Json.JsonElement> FromLayout(PlacedModule placed, int registryLayoutId) =>
        ExternalReferences.WithModuleRegistryId(placed.ExternalReferences, LayoutIdKey, registryLayoutId);

    /// <summary>Gives the tracks of <paramref name="after"/>, newly placed, the ids that the same tracks had in <paramref name="before"/>.</summary>
    private static void KeepTrackIds(Module before, Module after)
    {
        var left = before.Tracks.ToList();
        var ids = new Dictionary<int, int>();
        void Match(Func<StationTrack, StationTrack, bool> isSame)
        {
            foreach (var track in after.Tracks.Where(t => !ids.ContainsKey(t.Id)))
            {
                if (left.FirstOrDefault(t => isSame(t, track)) is not { } former) continue;
                ids[track.Id] = former.Id;
                left.RemoveAll(t => ReferenceEquals(t, former));
            }
        }
        Match(SameDesignation);
        Match((a, b) => a.SourceId is int id && b.SourceId == id);
        foreach (var track in after.Tracks)
            if (ids.TryGetValue(track.Id, out var id)) track.Id = id;
        foreach (var element in after.Drawing.TrackElements)
            if (element.StationTrackId is int trackId && ids.TryGetValue(trackId, out var id)) element.StationTrackId = id;
    }

    /// <summary>Makes the track elements refer to the tracks by their new ids; those of a track that isn't in <paramref name="ids"/> to none.</summary>
    private static void Renumber(ModuleDrawing drawing, Dictionary<int, int> ids)
    {
        foreach (var element in drawing.TrackElements)
            if (element.StationTrackId is int id) element.StationTrackId = ids.TryGetValue(id, out var own) ? own : null;
    }

    private static bool SameDesignation(StationTrack a, StationTrack b) =>
        string.Equals(a.Designation.Trim(), b.Designation.Trim(), StringComparison.OrdinalIgnoreCase);
}
