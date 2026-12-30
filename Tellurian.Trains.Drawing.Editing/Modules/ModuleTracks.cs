using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;
using Tellurian.Trains.Drawing.Editing.Commands;
using StationTrack = Tellurian.Trains.Models.Layouts.StationTrack;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that change a module's list of tracks (MD-8) and which track each track element is part of. After each change the lengths and stub marks that follow the drawing are worked out again,
/// with the fouling distance of the module's standard.
/// </summary>
/// <param name="standard">The module's standard; without it a track's length is the whole of it.</param>
/// <param name="catalogue">Finds the standard's end profiles that the module doesn't embed.</param>
public sealed class ModuleTracks(ModuleStandard? standard, Func<Guid, EndProfile?>? catalogue = null)
{
    /// <summary>How much shorter than marked a part may be measured before its length is entered, metres: rounding to the millimetre.</summary>
    private const double LengthTolerance = 0.0015;

    /// <summary>
    /// Adds a track with <paramref name="designation"/> last in the list, with <paramref name="id"/> or else the lowest
    /// id that no track has. Trains are planned to use it until the user says otherwise.
    /// </summary>
    public IEditCommand<ModuleFileContent> Add(string designation, int? id = null) =>
        Change("Add track", module => module.With(c => c.Tracks = [
                .. module.Tracks,
                new()
                {
                    Id = id ?? StationTrackList.FreeId(module.Tracks),
                    Designation = designation.Trim(),
                    DisplayOrder = module.Tracks.Select(t => t.DisplayOrder).DefaultIfEmpty().Max() + 1,
                    IsScheduled = true,
                },
            ]));

    /// <summary>Removes a track from the list; its track elements stay in the drawing, part of no track.</summary>
    public IEditCommand<ModuleFileContent> Remove(int trackId) =>
        Change("Remove track", module => module.With(copy =>
        {
            copy.Tracks = [.. module.Tracks.Where(t => t.Id != trackId)];
            foreach (var element in copy.Drawing.TrackElements.Where(e => e.StationTrackId == trackId)) element.StationTrackId = null;
        }));

    /// <summary>Changes the properties of a track that don't follow the drawing.</summary>
    public IEditCommand<ModuleFileContent> Set(int trackId, Func<StationTrack, StationTrack> change) =>
        Change("Change track", module => WithTrack(module, trackId, change));

    /// <summary>Sets the length of a track, in metres; null lets it follow the drawing again.</summary>
    public IEditCommand<ModuleFileContent> SetLength(int trackId, double? metres) =>
        Change("Change track length", module => WithTrack(module, trackId, t => t.With(c =>
        {
            if (metres is { } length) c.Length = length;
            c.IsLengthEntered = metres is not null;
        })));

    /// <summary>Says whether a track is a stub; null lets it follow the drawing again.</summary>
    public IEditCommand<ModuleFileContent> SetStub(int trackId, bool? isStub) =>
        Change("Change track", module => WithTrack(module, trackId, t => t.With(c =>
        {
            if (isStub is { } stub) c.IsStub = stub;
            c.IsStubEntered = isStub is not null;
        })));

    /// <summary>Makes a track element part of a track of the list, or of none.</summary>
    public IEditCommand<ModuleFileContent> Assign(int elementId, int? trackId) =>
        Change("Change track of element", module =>
            trackId is { } id && module.Tracks.All(t => t.Id != id)
                ? module
                : module.With(copy =>
                {
                    foreach (var element in copy.Drawing.TrackElements.Where(e => e.Id == elementId)) element.StationTrackId = trackId;
                }));

    /// <summary>
    /// Makes <paramref name="part"/> of a track a track element of its own, joined to what is left on either side, and part of
    /// track <paramref name="trackId"/>, which is added to the list when it isn't there; null for no track, which only divides
    /// it. The user has marked how far trains can stand, so a track that is only this part is as long as marked: where the
    /// standard's fouling distance would make it shorter, the length is entered instead of following the drawing.
    /// </summary>
    public IEditCommand<ModuleFileContent> MakePart(TrackPart part, int? trackId) =>
        new EditCommand<ModuleFileContent>("Divide track", content =>
        {
            if (TrackParts.Divided(content.Module.Drawing, part, trackId) is not { } drawing) return content;
            if (trackId is not { } id) return Measured(content with { Module = content.Module.With(m => m.Drawing = drawing) });
            if (content.Module.Tracks.All(t => t.Id != id)) content = Add(StationTrackList.FreeDesignation(content.Module.Tracks), id).Apply(content);
            var isWhole = drawing.TrackElements.Count(e => e.StationTrackId == id) == 1;
            var module = content.Module.With(m => m.Drawing = drawing);
            if (isWhole) module = WithTrack(module, id, t => t.With(c => c.IsLengthEntered = false));
            var measured = Measured(content with { Module = module });
            var marked = StationTrackMeasurement.Metres(TrackParts.PathOf(drawing, part.TrackId)!.Length);
            return isWhole && measured.Module.Tracks.First(t => t.Id == id).Length < marked - LengthTolerance
                ? SetLength(id, marked).Apply(measured)
                : measured;
        });

    /// <summary>The module with its tracks measured again, e.g. after its shape was changed.</summary>
    public ModuleFileContent Measured(ModuleFileContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.WithMeasuredTracks(standard, catalogue);
    }

    private static Module WithTrack(Module module, int trackId, Func<StationTrack, StationTrack> change) =>
        module.With(copy => copy.Tracks = [.. module.Tracks.Select(t => t.Id == trackId ? change(t).With(c => c.Id = trackId) : t)]);

    private EditCommand<ModuleFileContent> Change(string description, Func<Module, Module> change) =>
        new(description, content =>
        {
            var changed = change(content.Module);
            return ReferenceEquals(changed, content.Module) ? content : Measured(content with { Module = changed });
        });
}
