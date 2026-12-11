using Tellurian.Trains.Models.Drawings.Geometry;
using StationTrack = Tellurian.Trains.Models.Layouts.StationTrack;
using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;

namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>
/// Changes to a drawn module's ends and shape: another end profile at an exit, an end plate turned the other side out,
/// or a curve turning the other way. A new end profile or curve direction redraws the module from the parameters it was
/// drawn from (<see cref="ModuleDrawing.AutoDraw"/>); what was done to it since, its identification and its section
/// joints, is kept. Joints keep their place relative to the main path, which runs along the centre of the end plates,
/// and are mirrored with a flipped curve. All of it works on the default drawing.
/// </summary>
public static class ModuleRedraw
{
    /// <summary>
    /// Whether the module can be redrawn: it was drawn from parameters, and its tracks and outline are all as drawn then. Once
    /// a track or a side of the outline has been drawn or changed by hand the module is an ordinary drawing (spec MD-6, MD-20,
    /// MD-22), since redrawing would replace them; undoing that change makes it redrawable again.
    /// </summary>
    public static bool CanRedraw(ModuleFileContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var drawing = content.Module.Drawing;
        return drawing.AutoDraw is not null && drawing.TrackElements.All(e => e.IsGenerated) && drawing.Sides.All(s => s.Mode == SideMode.Auto);
    }

    /// <summary>Whether the module curves, so that its curve can be flipped.</summary>
    public static bool HasCurve(ModuleFileContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.Module.Drawing.AutoDraw?.Parameters is { } p && (p.Angle is > 0 || p.Radius is > 0);
    }

    /// <summary>Whether the plate at an exit with <paramref name="profile"/> can be turned: the profile is asymmetric.</summary>
    public static bool CanFlip(EndProfile? profile) => profile is not null && !EndProfileAnalysis.Analyze(profile).IsSymmetric;

    /// <summary>
    /// Whether redrawing moves the bends of section joints relative to the tracks: some joint is bent, and one of the
    /// end profiles, now or after the change, has its tracks off the centre of the plate. With centred tracks the bends
    /// keep their place.
    /// </summary>
    /// <param name="content">The module file content with the module to redraw.</param>
    /// <param name="newProfile">An end profile the module is about to get, if any.</param>
    public static bool BendsWillChange(ModuleFileContent content, EndProfile? newProfile = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var drawing = content.Module.Drawing;
        if (!drawing.InternalJoints.Any(j => j.Bends is { Count: > 0 })) return false;
        var profiles = drawing.Exits.Select(e => e.EndProfileFrom(content.FindEndProfile)).Append(newProfile).OfType<EndProfile>();
        return profiles.Any(p => EndProfileAnalysis.AsymmetricElements(p).HasFlag(FitDifferences.TrackPositions));
    }

    /// <summary>
    /// The module with <paramref name="profile"/> at exit <paramref name="exitLabel"/>, redrawn; null if it can't be
    /// redrawn or doesn't have that exit. The exit's plate gets the orientation the drawing gives it; the others keep theirs.
    /// </summary>
    public static ModuleFileContent? WithEndProfile(ModuleFileContent content, string exitLabel, EndProfile profile, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(catalogue);
        // An exit on a drawn plate keeps the plate as it is; others are drawn on a plate as wide as the new profile.
        var parameters = ExitParameters(content, exitLabel) ?? content.Module.Drawing.AutoDraw?.Parameters;
        if (parameters is null || !parameters.Exits.Any(e => e.Label == exitLabel)) return null;
        var changed = parameters with
        {
            Exits = [.. parameters.Exits.Select(e => e.Label == exitLabel ? e with { EndProfile = profile.Designation, EndProfileId = profile.Id } : e)],
        };
        return Redraw(content, changed, catalogue.With(profile), mirrored: false, keepOrientation: label => label != exitLabel);
    }

    /// <summary>
    /// The module with <paramref name="profile"/> on the end plate with <paramref name="plateId"/>, or without an end profile
    /// there when it is null, redrawn; null if it can't be redrawn or doesn't have that plate. The plate keeps its width,
    /// so an end profile can be narrower or wider than it, and the end profile keeps its offset along the plate. The other
    /// plates keep their end profiles and orientations.
    /// </summary>
    public static ModuleFileContent? WithPlateEndProfile(ModuleFileContent content, int plateId, EndProfile? profile, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (PlateParameters(content, plateId) is not { } parameters || ModuleAutoDraw.ExitOnPlate(parameters, plateId) is not { } onPlate) return null;
        // Taking away the end profile of a plate that has others beside it takes away that exit: the first one beside it
        // takes its place, so the plate keeps an exit of its own.
        if (profile is null && ModuleAutoDraw.ExitsOnPlate(parameters, plateId) is [_, var next, ..])
            return Redraw(content, WithoutOwner(parameters, onPlate, next), catalogue, mirrored: false, keepOrientation: _ => true);
        var changed = parameters with
        {
            Exits = [.. parameters.Exits.Select(e => e == onPlate ? e with { EndProfile = profile?.Designation ?? string.Empty, EndProfileId = profile?.Id } : e)],
        };
        return Redraw(content, changed, profile is null ? catalogue : catalogue.With(profile), mirrored: false, keepOrientation: label => label != onPlate.Label);
    }

    /// <summary>
    /// The module with the end profile of exit <paramref name="exitLabel"/> moved along its end plate, its centre line
    /// <paramref name="offset"/> mm from the centre of the plate in end view X (positive towards the plate's right corner,
    /// as seen from outside), redrawn; null if it can't be redrawn or doesn't have that exit on a plate. The plates keep
    /// their widths.
    /// </summary>
    public static ModuleFileContent? WithExitOffset(ModuleFileContent content, string exitLabel, double offset, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (ExitParameters(content, exitLabel) is not { } parameters) return null;
        var changed = parameters with { Exits = [.. parameters.Exits.Select(e => e.Label == exitLabel ? e with { PlateOffset = offset } : e)] };
        return Redraw(content, changed, catalogue, mirrored: false, keepOrientation: _ => true);
    }

    /// <summary>
    /// The module with one more end profile, <paramref name="profile"/>, on the end plate with <paramref name="plateId"/>,
    /// beside those it has, its centre line <paramref name="offset"/> mm from the centre of the plate in end view X, as a new
    /// exit labelled <paramref name="exitLabel"/>, redrawn; null if it can't be redrawn, the plate has no exit of its own
    /// yet or the label is taken. The plates keep their widths.
    /// </summary>
    public static ModuleFileContent? WithAddedEndProfile(ModuleFileContent content, int plateId, EndProfile profile, double offset, string exitLabel, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (PlateParameters(content, plateId) is not { } parameters || ModuleAutoDraw.ExitOnPlate(parameters, plateId) is not { } owner) return null;
        if (owner.HasNoEndProfile || parameters.Exits.Any(e => e.Label == exitLabel)) return null;
        var added = new AutoDrawExit
        {
            Label = exitLabel,
            Direction = owner.Direction,
            EndProfile = profile.Designation,
            EndProfileId = profile.Id,
            PlateOffset = offset,
            OnPlateOf = owner.Label,
        };
        // After the last exit of the plate, so the exits keep their order and places (ExitPlace).
        var last = ModuleAutoDraw.ExitsOnPlate(parameters, plateId)[^1];
        var exits = parameters.Exits.ToList();
        exits.Insert(exits.IndexOf(last) + 1, added);
        return Redraw(content, parameters with { Exits = exits }, catalogue.With(profile), mirrored: false, keepOrientation: label => label != exitLabel);
    }

    /// <summary>
    /// The module without exit <paramref name="exitLabel"/> and its end profile, redrawn; null if it can't be redrawn or
    /// doesn't have that exit on a plate. When the exit has its plate of its own and others are beside it, the first of
    /// those takes its place; the only exit of a plate keeps the plate, without an end profile
    /// (<see cref="WithPlateEndProfile"/>).
    /// </summary>
    public static ModuleFileContent? WithoutExit(ModuleFileContent content, string exitLabel, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (ExitParameters(content, exitLabel) is not { } parameters || parameters.Exits.FirstOrDefault(e => e.Label == exitLabel) is not { } exit) return null;
        if (ModuleAutoDraw.SharesPlate(parameters, exit))
            return Redraw(content, parameters with { Exits = [.. parameters.Exits.Where(e => e != exit)] }, catalogue, mirrored: false, keepOrientation: _ => true);
        var plateId = ModuleAutoDraw.PlateId(ModuleAutoDraw.PlateExits(parameters).ToList().IndexOf(exit));
        return WithPlateEndProfile(content, plateId, null, catalogue);
    }

    /// <summary>
    /// <paramref name="parameters"/> without <paramref name="owner"/>, the exit with a plate of its own: <paramref name="next"/>,
    /// the first exit beside it, takes its place in the list, and the others beside it are put beside <paramref name="next"/>.
    /// </summary>
    private static AutoDrawParameters WithoutOwner(AutoDrawParameters parameters, AutoDrawExit owner, AutoDrawExit next) => parameters with
    {
        Exits = [.. parameters.Exits
            .Where(e => e != next)
            .Select(e => e == owner ? next with { OnPlateOf = null }
                : e.OnPlateOf == owner.Label ? e with { OnPlateOf = next.Label }
                : e)],
    };

    /// <summary>
    /// The parameters the module was drawn from with the plate widths fixed (<see cref="PlateParameters"/>), when
    /// <paramref name="exitLabel"/> is one of its exits on a drawn plate; null otherwise.
    /// </summary>
    private static AutoDrawParameters? ExitParameters(ModuleFileContent content, string exitLabel) =>
        content.Module.Drawing.Exit(exitLabel) is { PlateId: { } plateId } ? PlateParameters(content, plateId) : null;

    /// <summary>
    /// The parameters the module was drawn from, with the width of its end plates fixed at what they are, so that they
    /// stay as they are when end profiles change; null if it can't be redrawn or doesn't have the plate.
    /// </summary>
    private static AutoDrawParameters? PlateParameters(ModuleFileContent content, int plateId)
    {
        var drawing = content.Module.Drawing;
        if (drawing.AutoDraw?.Parameters is not { } parameters || drawing.EndPlate(plateId) is not { } plate) return null;
        return parameters.PlateWidth is > 0 ? parameters : parameters with { PlateWidth = plate.Width };
    }

    /// <summary>
    /// Whether the module is drawn with through tracks between its end profiles: false for one drawn without them, e.g. an
    /// operation location whose tracks are drawn by hand (<see cref="ModuleTemplate.IsOperationLocation"/>).
    /// </summary>
    public static bool DrawsThroughTracks(ModuleFileContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.Module.Drawing.AutoDraw?.Parameters.NumberOfThroughTracks is not 0;
    }

    /// <summary>
    /// The module redrawn with through tracks between its end profiles, as many as they have, or without any, so that its
    /// tracks can be drawn by hand; null if it can't be redrawn. It stays so when its end profiles change. The list of
    /// tracks keeps what the user has entered.
    /// </summary>
    public static ModuleFileContent? WithThroughTracks(ModuleFileContent content, bool draw, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (content.Module.Drawing.AutoDraw?.Parameters is not { } parameters) return null;
        return Redraw(content, parameters with { NumberOfThroughTracks = draw ? null : 0 }, catalogue, mirrored: false, keepOrientation: _ => true);
    }

    /// <summary>The module with its curve turning the other way, redrawn; null if it can't be redrawn or has no curve.</summary>
    public static ModuleFileContent? WithCurveFlipped(ModuleFileContent content, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (!HasCurve(content) || content.Module.Drawing.AutoDraw?.Parameters is not { } parameters) return null;
        var flipped = parameters with { CurveDirection = parameters.CurveDirection == CurveDirection.Left ? CurveDirection.Right : CurveDirection.Left };
        return Redraw(content, flipped, catalogue, mirrored: true, keepOrientation: _ => true);
    }

    /// <summary>
    /// The module with the plate at exit <paramref name="exitLabel"/> turned the other side out, and whether it turns an
    /// asymmetric end profile over (<see cref="Module.IsEndProfileSwitcher"/>) following; null without that exit.
    /// </summary>
    public static ModuleFileContent? WithEndFlipped(ModuleFileContent content, string exitLabel)
    {
        ArgumentNullException.ThrowIfNull(content);
        var drawing = content.Module.Drawing;
        if (drawing.Exit(exitLabel) is null) return null;
        var exits = drawing.Exits.Select(e => e.Label == exitLabel ? e.With(edited => edited.Orientation = Flipped(e.Orientation)) : e).ToList();
        return WithDrawing(content, drawing.With(edited => edited.Exits = exits), content.EndProfiles);
    }

    /// <summary>
    /// Whether a module with these exits turns an asymmetric end profile over: it has two exits, both asymmetric, with
    /// their plates the same side out. A plate at the far end faces the other way, so the same orientation puts the
    /// asymmetric feature on the other side of the track.
    /// </summary>
    public static bool IsEndProfileSwitcher(IReadOnlyList<ModuleExit> exits, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(exits);
        ArgumentNullException.ThrowIfNull(endProfiles);
        return exits is [var first, var second]
            && CanFlip(first.EndProfileFrom(endProfiles)) && CanFlip(second.EndProfileFrom(endProfiles))
            && first.Orientation == second.Orientation;
    }

    private static ProfileOrientation Flipped(ProfileOrientation orientation) =>
        orientation == ProfileOrientation.Normal ? ProfileOrientation.Mirrored : ProfileOrientation.Normal;

    private static ModuleFileContent? Redraw(ModuleFileContent content, AutoDrawParameters parameters, Catalogue catalogue, bool mirrored, Func<string, bool> keepOrientation)
    {
        var old = content.Module.Drawing;
        // The end profiles the module carries stand in for those the catalogue doesn't have, e.g. when they couldn't be
        // fetched from the Module Registry, so the module can still be redrawn with them.
        catalogue = content.EndProfiles.Where(p => catalogue.FindEndProfile(p.Id) is null).Aggregate(catalogue, (c, p) => c.With(p));
        // Likewise its standard, of which it carries the name and scale: what else a standard states then takes its default.
        if (content.Module.Standard is { } standard && catalogue.FindStandard(parameters.Standard.Trim()) is null && string.Equals(standard.ShortName, parameters.Standard.Trim(), StringComparison.OrdinalIgnoreCase))
            catalogue = catalogue.With(standard);
        if (ModuleAutoDraw.Create(parameters with { ModuleId = content.Module.Id }, catalogue).Module is not { } drawn) return null;
        EndProfile? Lookup(Guid id) => catalogue.FindEndProfile(id) ?? content.FindEndProfile(id);
        var redrawn = drawn.Drawing;
        var (elements, tracks) = TracksOf(drawn, content.Module);
        // An exit drawn again keeps what it is wired for, also when it says nothing (an older file, whose end profile tells).
        var exits = redrawn.Exits
            .Select(e => old.Exit(e.Label) is { } before
                ? e.With(edited =>
                {
                    if (keepOrientation(e.Label)) edited.Orientation = before.Orientation;
                    edited.RailSystems = before.RailSystems is null ? null : [.. before.RailSystems];
                })
                : e)
            .ToList();
        var drawing = old.With(edited => { edited.EndPlates = redrawn.EndPlates; edited.Exits = exits; edited.MainPath = redrawn.MainPath; edited.Sides = redrawn.Sides; edited.Sections = redrawn.Sections; edited.InternalJoints = redrawn.InternalJoints; edited.TrackElements = [.. elements]; edited.OperatorSpaces = redrawn.OperatorSpaces; edited.PublicSides = redrawn.PublicSides; edited.DuckUnderAreas = redrawn.DuckUnderAreas; edited.Labels = redrawn.Labels; edited.RegistryMeasures = redrawn.RegistryMeasures; edited.AutoDraw = redrawn.AutoDraw; });
        drawing = WithJointsFrom(old, drawing, mirrored, Lookup);
        var profiles = drawing.Exits.Select(e => e.EndProfile).OfType<CatalogueReference>().Select(r => r.Id).Distinct().Select(Lookup).OfType<EndProfile>().ToList();
        return WithDrawing(content, drawing, profiles, tracks);
    }

    /// <summary>
    /// The track elements of the <paramref name="redrawn"/> module and the list of tracks they belong to. The redrawn
    /// elements are generated in the same order, so each keeps the track of <paramref name="old"/>'s list that the
    /// element in its place was part of. A redrawn module can have more tracks than before, e.g. with a double-track
    /// end profile in place of a single-track one: each track of the further elements is added to the list, with the
    /// lowest id that no track has and the lowest number that no track is called. Tracks that have lost their elements
    /// are kept, with what the user has entered for them.
    /// </summary>
    private static (IReadOnlyList<TrackElement> Elements, IReadOnlyList<StationTrack> Tracks) TracksOf(Module redrawn, Module old)
    {
        var before = old.Drawing.TrackElements;
        var tracks = old.Tracks.ToList();
        var added = new Dictionary<int, int>();
        var elements = redrawn.Drawing.TrackElements.Select((element, index) =>
        {
            if (index < before.Count) return element.With(edited => edited.StationTrackId = before[index].StationTrackId);
            // Only an operation location has station tracks; the line of a plain module has none (decided 2026-11-21). Without
            // through tracks, the straight tracks from the end plates are pieces of tracks drawn by hand, not tracks of their own.
            if (old.OperationLocation is null || element is BufferStop || redrawn.Drawing.AutoDraw?.Parameters.NumberOfThroughTracks == 0)
                return element.With(edited => edited.StationTrackId = null);
            var key = element.StationTrackId ?? -(index + 1);
            if (!added.TryGetValue(key, out var newId))
            {
                newId = StationTrackList.FreeId(tracks);
                added.Add(key, newId);
                var designation = StationTrackList.FreeDesignation(tracks);
                var displayOrder = tracks.Select(t => t.DisplayOrder).DefaultIfEmpty().Max() + 1;
                var track = (element.StationTrackId is { } id ? redrawn.Tracks.FirstOrDefault(t => t.Id == id) : null) ?? GeneratedTrack(newId);
                tracks.Add(track.With(t =>
                {
                    t.Id = newId;
                    t.Designation = designation;
                    t.DisplayOrder = displayOrder;
                }));
            }
            return element.With(edited => edited.StationTrackId = newId);
        }).ToList();
        return (elements, tracks.Count == old.Tracks.Count ? [.. old.Tracks] : tracks);
    }

    /// <summary>
    /// <paramref name="drawing"/> with the joints of <paramref name="old"/> moved onto it: each point keeps its distance
    /// along the main path and its offset from it, mirrored when <paramref name="mirrored"/>, and the ends are put on
    /// the new outline. A joint that no longer cuts the module is drawn straight across the track where it crossed it,
    /// or left out if even that doesn't fit.
    /// </summary>
    private static ModuleDrawing WithJointsFrom(ModuleDrawing old, ModuleDrawing drawing, bool mirrored, Func<Guid, EndProfile?> endProfiles)
    {
        if (old.InternalJoints.Count == 0 || old.MainPath?.ToPath() is not { } oldMain || drawing.MainPath?.ToPath() is not { } newMain) return drawing;
        SegmentPath? outline;
        try
        {
            outline = ModuleGeometry.Outline(drawing, endProfiles);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            outline = null;
        }
        if (outline is null) return drawing;
        var accepted = new List<InternalJoint>();
        var result = ModuleSections.WithJoints(drawing, outline, []) ?? drawing;
        foreach (var joint in old.InternalJoints)
        {
            var points = joint.Points.Select(p => Moved(p, oldMain, newMain, mirrored)).ToList();
            points[0] = ModuleSections.OnEdge(outline, points[0]);
            points[^1] = ModuleSections.OnEdge(outline, points[^1]);
            var moved = joint.With(edited => { edited.Start = points[0]; edited.End = points[^1]; edited.Bends = points.Count > 2 ? [.. points.Skip(1).Take(points.Count - 2)] : null; });
            InternalJoint? straight = ModuleSections.AcrossAt(outline, drawing.MainPath!, ModuleSections.DistanceAlongTrack(joint, old.MainPath!));
            foreach (var candidate in new[] { moved, straight }.OfType<InternalJoint>())
            {
                if (ModuleSections.WithJoints(drawing, outline, [.. accepted, candidate]) is not { } cut) continue;
                accepted.Add(candidate);
                result = cut;
                break;
            }
        }
        return result;
    }

    private static Point Moved(Point point, SegmentPath oldMain, SegmentPath newMain, bool mirrored)
    {
        var projection = oldMain.Project(point);
        var offset = (point - projection.Pose.Position).Dot(projection.Pose.Left);
        var pose = newMain.PoseAt(Math.Clamp(projection.Distance, 0, newMain.Length));
        return pose.Position + pose.Left * (mirrored ? -offset : offset);
    }

    private static ModuleFileContent WithDrawing(ModuleFileContent content, ModuleDrawing drawing, IReadOnlyList<EndProfile> profiles, IReadOnlyList<StationTrack>? tracks = null)
    {
        EndProfile? Lookup(Guid id) => profiles.FirstOrDefault(p => p.Id == id) ?? content.FindEndProfile(id);
        var isSwitcher = IsEndProfileSwitcher(drawing.Exits, Lookup);
        if (drawing.AutoDraw is { } record) drawing = drawing.With(edited => edited.AutoDraw = record with { Parameters = record.Parameters with { IsEndProfileSwitcher = isSwitcher } });
        var module = content.Module.With(m =>
        {
            m.IsEndProfileSwitcher = isSwitcher;
            if (tracks is not null) m.Tracks = [.. tracks];
            m.Drawing = drawing;
        });
        try
        {
            return ModuleFileContent.Create(module, Lookup);
        }
        catch (KeyNotFoundException)
        {
            return content with { Module = module };
        }
    }

    // A station track as made for a generated track: a main track that trains are planned on, called by its number,
    // as the shared model makes one (StationTrackList.WithGeneratedTrackList).
    private static StationTrack GeneratedTrack(int number) =>
        new(number, number.ToString(System.Globalization.CultureInfo.InvariantCulture), isMain: true, isScheduled: true) { DisplayOrder = number };
}
