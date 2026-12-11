using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that change a module's ends and shape (<see cref="ModuleRedraw"/>): another end profile at an exit,
/// an end plate turned the other side out, or the curve turning the other way. A module drawn from a template is redrawn;
/// one drawn by hand, or with tracks or outline drawn by hand, gets its exits changed as they are, its tracks and outline
/// staying as drawn. A change that can't be made leaves the module as it was.
/// </summary>
public static class ModuleEnds
{
    /// <summary>
    /// Gives exit <paramref name="exitLabel"/> the end profile <paramref name="profile"/>, redrawing the module. On a drawn
    /// plate the new end profile is placed where its tracks meet tracks drawn to the plate (<see cref="Fitted"/>), or else
    /// keeps the old one's distance from the module's upper edge (<see cref="FromUpperEdge"/>).
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetEndProfile(string exitLabel, EndProfile profile, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Change end profile", content =>
        {
            var before = content.Module.Drawing.Exit(exitLabel) is { } exit ? FromUpperEdge(content.Module.Drawing, exit, Profile(content, catalogue, exit)) : null;
            var changed = ModuleRedraw.CanRedraw(content)
                ? ModuleRedraw.WithEndProfile(content, exitLabel, profile, catalogue)
                : Direct(content, catalogue, drawing => WithExit(drawing, exitLabel, e => e.EndProfile = new(profile.Id, profile.Designation)));
            if (changed is null) return content;
            return Fitted(changed, exitLabel, catalogue)
                ?? (before is { } distance ? MovedTo(changed, exitLabel, distance, catalogue) ?? changed : changed);
        });

    /// <summary>
    /// Gives the end plate with <paramref name="plateId"/> the end profile <paramref name="profile"/>, or takes its end profile
    /// away when it is null, redrawing the module. The plate keeps its width. The end profile is placed where its tracks meet
    /// tracks drawn to the plate (<see cref="Fitted"/>); else a plate's first end profile is placed at the module's upper
    /// edge, and another end profile in its place keeps its distance from the upper edge.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetPlateEndProfile(int plateId, EndProfile? profile, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>(profile is null ? "Remove end profile" : "Change end profile", content =>
        {
            var drawing = content.Module.Drawing;
            var first = drawing.ExitsOn(plateId).FirstOrDefault();
            var before = first is null ? 0 : FromUpperEdge(drawing, first, Profile(content, catalogue, first)) ?? 0;
            var changed = ModuleRedraw.CanRedraw(content) ? ModuleRedraw.WithPlateEndProfile(content, plateId, profile, catalogue)
                : profile is null ? (first is null ? null : Direct(content, catalogue, d => d.With(edited => edited.Exits = [.. d.Exits.Where(e => e.Label != first.Label)])))
                : first is not null ? Direct(content, catalogue, d => WithExit(d, first.Label, e => e.EndProfile = new(profile.Id, profile.Designation)))
                : Direct(content, catalogue, d => WithNewExit(d, plateId, profile, FreeLabel(d)));
            if (changed is null) return content;
            if (profile is null || changed.Module.Drawing.ExitsOn(plateId).FirstOrDefault() is not { } placed) return changed;
            return Fitted(changed, placed.Label, catalogue) ?? MovedTo(changed, placed.Label, before, catalogue) ?? changed;
        });

    /// <summary>
    /// Marks the end plate with <paramref name="plateId"/> as internal, joining a particular other module without a standard
    /// end profile (<see cref="ModuleEndPlate.IsInternal"/>), or not. A plate marked internal without an exit gets one
    /// without an end profile, centred on it, so it can be joined in a layout drawing; unmarked, the exits without an end
    /// profile on it are taken away. The tracks stay as drawn.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetInternalPlate(int plateId, bool isInternal, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>(isInternal ? "Mark internal end plate" : "Unmark internal end plate", content =>
        {
            if (content.Module.Drawing.EndPlate(plateId) is not { } plate || plate.IsInternal == isInternal) return content;
            return Direct(content, catalogue, d =>
            {
                var marked = d.With(edited => edited.EndPlates = [.. edited.EndPlates.Select(p => p.Id == plateId ? p.With(changed => changed.IsInternal = isInternal) : p)]);
                if (!isInternal) return marked.With(edited => edited.Exits = [.. edited.Exits.Where(e => e.PlateId != plateId || e.EndProfile is not null)]);
                return marked.ExitsOn(plateId).Count == 0 ? WithNewExit(marked, plateId, null, FreeLabel(marked)) : marked;
            }) ?? content;
        });

    /// <summary>
    /// Moves the end profile of exit <paramref name="exitLabel"/> along its end plate, so that its upper edge is
    /// <paramref name="fromUpperEdge"/> mm from the module's upper edge (<see cref="FromUpperEdge"/>), redrawing the module.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetFromUpperEdge(string exitLabel, double fromUpperEdge, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Move end profile", content => MovedTo(content, exitLabel, fromUpperEdge, catalogue) ?? content);

    /// <summary>
    /// Adds <paramref name="profile"/> to the end plate with <paramref name="plateId"/>, beside the end profiles it has: as a
    /// new exit, with the first label no exit has, where its tracks meet tracks drawn to the plate that the others don't
    /// (<see cref="Fitted"/>), or else with its upper edge where the lowest of them ends, redrawing the module. Nothing
    /// changes when the plate has no end profile yet.
    /// </summary>
    public static IEditCommand<ModuleFileContent> AddEndProfile(int plateId, EndProfile profile, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Add end profile", content =>
        {
            var drawing = content.Module.Drawing;
            if (drawing.EndPlate(plateId) is null) return content;
            var onPlate = drawing.ExitsOn(plateId);
            var below = onPlate
                .Select(e => FromUpperEdge(drawing, e, Profile(content, catalogue, e)) + Width(Profile(content, catalogue, e)))
                .OfType<double>()
                .DefaultIfEmpty()
                .Max();
            var label = FreeLabel(drawing);
            // Its orientation, and so where its edges are, is the drawing's to give: placed first, then moved to its place.
            var added = ModuleRedraw.CanRedraw(content)
                ? ModuleRedraw.WithAddedEndProfile(content, plateId, profile, 0, label, catalogue)
                : onPlate.Count == 0 ? null : Direct(content, catalogue, d => WithNewExit(d, plateId, profile, label));
            return added is null ? content : Fitted(added, label, catalogue) ?? MovedTo(added, label, below, catalogue) ?? added;
        });

    /// <summary>
    /// Adds the end profile of <paramref name="fit"/> to the end plate with <paramref name="plateId"/>, where and which way
    /// round it fits the tracks drawn there (<see cref="EndProfileFitting"/>), as a new exit with the first label no exit
    /// has. The tracks stay as drawn. Nothing changes for a module drawn from a template, whose tracks follow its end
    /// profiles, or without such a plate.
    /// </summary>
    public static IEditCommand<ModuleFileContent> AddFittedEndProfile(int plateId, EndProfileFit fit, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Add end profile", content =>
        {
            ArgumentNullException.ThrowIfNull(fit);
            if (ModuleRedraw.CanRedraw(content) || content.Module.Drawing.EndPlate(plateId) is not { } plate) return content;
            var label = FreeLabel(content.Module.Drawing);
            return Direct(content, catalogue, d => WithNewExit(d, plateId, fit.Profile, label) is { } added
                ? WithExit(added, label, e =>
                {
                    e.Orientation = fit.Orientation;
                    e.PlateOffset = fit.PlateOffset;
                    e.Pose = plate.ExitPose(fit.PlateOffset);
                })
                : null) ?? content;
        });

    /// <summary>
    /// Takes away exit <paramref name="exitLabel"/> and its end profile, redrawing the module. On a plate with other end
    /// profiles they stay; the only end profile of a plate leaves the plate without one.
    /// </summary>
    public static IEditCommand<ModuleFileContent> RemoveEndProfile(string exitLabel, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Remove end profile", content =>
            (ModuleRedraw.CanRedraw(content)
                ? ModuleRedraw.WithoutExit(content, exitLabel, catalogue)
                : Direct(content, catalogue, d => d.Exit(exitLabel) is null ? null : d.With(edited => edited.Exits = [.. d.Exits.Where(e => e.Label != exitLabel)])))
            ?? content);

    /// <summary>
    /// How far the upper edge of <paramref name="exit"/>'s end profile is from the module's upper edge, along its drawn end
    /// plate, mm; null when it isn't on a drawn plate. The upper edge is the same side of the module at every end: the side
    /// on the left going along the main path from its start, which is the top edge when the module is drawn with its first
    /// end to the left. The end profile's edge is that of its plate as built at the exit; a profile without a plate is
    /// measured to its centre line.
    /// </summary>
    public static double? FromUpperEdge(ModuleDrawing drawing, ModuleExit exit, EndProfile? profile)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(exit);
        if (exit.PlateId is not { } id || drawing.EndPlate(id) is not { } plate) return null;
        var (left, right) = Edges(exit, profile);
        return IsUpperCornerLeft(drawing, plate) ? exit.PlateOffset + left + plate.Width / 2 : plate.Width / 2 - exit.PlateOffset - right;
    }

    /// <summary>
    /// The offset from the centre of its plate (<see cref="ModuleExit.PlateOffset"/>) that puts the upper edge of
    /// <paramref name="exit"/>'s end profile <paramref name="fromUpperEdge"/> mm from the module's upper edge; null when the
    /// exit isn't on a drawn plate.
    /// </summary>
    public static double? PlateOffset(ModuleDrawing drawing, ModuleExit exit, EndProfile? profile, double fromUpperEdge)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(exit);
        if (exit.PlateId is not { } id || drawing.EndPlate(id) is not { } plate) return null;
        var (left, right) = Edges(exit, profile);
        return IsUpperCornerLeft(drawing, plate) ? fromUpperEdge - left - plate.Width / 2 : plate.Width / 2 - right - fromUpperEdge;
    }

    /// <summary>
    /// Whether the module's upper edge is at the corner of <paramref name="plate"/> on the left as seen from outside: the
    /// corner on the left of the main path where the plate is. Without a main path it is taken to be.
    /// </summary>
    public static bool IsUpperCornerLeft(ModuleDrawing drawing, ModuleEndPlate plate)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(plate);
        if (drawing.MainPath?.ToPath() is not { } main) return true;
        var across = main.Project(plate.Pose.Position).Pose.Left;
        return (plate.LeftCorner - plate.RightCorner).Dot(across) >= 0;
    }

    /// <summary>
    /// The first exit label that no exit of <paramref name="drawing"/> has, also among the exits it was drawn from, which
    /// include plates without an end profile yet: A, B, … Z, then A1, B1, ….
    /// </summary>
    public static string FreeLabel(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var taken = drawing.Exits.Select(e => e.Label)
            .Concat(drawing.AutoDraw?.Parameters.Exits.Select(e => e.Label) ?? [])
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var round = 0; ; round++)
        {
            foreach (var letter in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            {
                var label = round == 0 ? letter.ToString() : $"{letter}{round}";
                if (!taken.Contains(label)) return label;
            }
        }
    }

    /// <summary>
    /// The content with exit <paramref name="exitLabel"/> placed, along its drawn end plate and which way round, where all
    /// the tracks of its end profile meet tracks drawn to the plate that the plate's other end profiles don't meet
    /// (<see cref="EndProfileFitting"/>), preferring a place within the plate; null when there is no such place, or for a
    /// module drawn from a template, whose tracks follow its end profiles. The tracks stay as drawn.
    /// </summary>
    private static ModuleFileContent? Fitted(ModuleFileContent content, string exitLabel, Catalogue catalogue)
    {
        if (ModuleRedraw.CanRedraw(content)) return null;
        var drawing = content.Module.Drawing;
        if (drawing.Exit(exitLabel) is not { PlateId: { } plateId } exit || drawing.EndPlate(plateId) is not { } plate
            || Profile(content, catalogue, exit) is not { } profile) return null;
        var others = drawing.With(d => d.Exits = [.. d.Exits.Where(e => e.Label != exitLabel)]);
        if (EndProfileFitting.Fits(others, plateId, [profile], id => Profile(content, catalogue, id)).FirstOrDefault() is not { } fit) return null;
        return Direct(content, catalogue, d => WithExit(d, exitLabel, e =>
        {
            e.Orientation = fit.Orientation;
            e.PlateOffset = fit.PlateOffset;
            e.Pose = plate.ExitPose(fit.PlateOffset);
        }));
    }

    private static ModuleFileContent? MovedTo(ModuleFileContent content, string exitLabel, double fromUpperEdge, Catalogue catalogue)
    {
        var drawing = content.Module.Drawing;
        if (drawing.Exit(exitLabel) is not { } exit || PlateOffset(drawing, exit, Profile(content, catalogue, exit), fromUpperEdge) is not { } offset) return null;
        if (ModuleRedraw.CanRedraw(content)) return ModuleRedraw.WithExitOffset(content, exitLabel, offset, catalogue);
        return Direct(content, catalogue, d => d.EndPlate(exit.PlateId!.Value) is { } plate
            ? WithExit(d, exitLabel, e => { e.PlateOffset = offset; e.Pose = plate.ExitPose(offset); })
            : null);
    }

    /// <summary>
    /// The content with the drawing changed as it is, without redrawing, for a module that can't be redrawn; its exits'
    /// sides worked out again and its end profiles carried; null when <paramref name="change"/> gives nothing.
    /// </summary>
    private static ModuleFileContent? Direct(ModuleFileContent content, Catalogue catalogue, Func<ModuleDrawing, ModuleDrawing?> change)
    {
        if (change(content.Module.Drawing) is not { } drawing) return null;
        EndProfile? lookup(Guid id) => Profile(content, catalogue, id);
        drawing = WithEndTracksFollowing(content.Module.Drawing, drawing, lookup);
        drawing = WithEndTracks(drawing, lookup);
        var module = content.Module.With(m => m.Drawing = drawing.WithInferredExitDirections());
        try
        {
            return ModuleFileContent.Create(module, id => Profile(content, catalogue, id));
        }
        catch (KeyNotFoundException)
        {
            return content with { Module = module };
        }
    }

    /// <summary><paramref name="drawing"/> with exit <paramref name="label"/> changed; null without such an exit.</summary>
    private static ModuleDrawing? WithExit(ModuleDrawing drawing, string label, Action<ModuleExit> change) =>
        drawing.Exit(label) is null ? null : drawing.With(d => d.Exits = [.. d.Exits.Select(e => e.Label == label ? e.With(change) : e)]);

    /// <summary>
    /// <paramref name="drawing"/> with a new exit labelled <paramref name="label"/> on the end plate <paramref name="plateId"/>,
    /// with <paramref name="profile"/>, or none, centred on the plate: on the side of the plate's other exits, or else the first side
    /// no exit is on, left then right; it is placed where it should be afterwards.
    /// </summary>
    private static ModuleDrawing? WithNewExit(ModuleDrawing drawing, int plateId, EndProfile? profile, string label)
    {
        if (drawing.EndPlate(plateId) is not { } plate) return null;
        var direction = drawing.ExitsOn(plateId).FirstOrDefault()?.Direction
            ?? (drawing.Exits.All(e => e.Direction != ExitSide.Left) ? ExitSide.Left
            : drawing.Exits.All(e => e.Direction != ExitSide.Right) ? ExitSide.Right
            : ExitSide.Undefined);
        var exit = new ModuleExit
        {
            Label = label,
            Direction = direction,
            EndProfile = profile is null ? null : new(profile.Id, profile.Designation),
            PlateId = plateId,
            PlateOffset = 0,
            Pose = plate.ExitPose(0),
            // Wired as the module's first exit that says, else two-rail.
            RailSystems = [.. drawing.Exits.FirstOrDefault(e => e.RailSystems is { Count: > 0 })?.RailSystems ?? [RailSystem.TwoRail]],
        };
        return drawing.With(d => d.Exits = [.. d.Exits, exit]);
    }

    /// <summary>
    /// The left and right edges of the end profile as built at the exit, in its end view X: those of its outline, which is
    /// what is drawn on the module and what its width is taken from, and not those of a stored plate shape, which may
    /// differ from it in a profile edited elsewhere. Its centre line without an outline.
    /// </summary>
    private static (double Left, double Right) Edges(ModuleExit exit, EndProfile? profile) =>
        profile?.Oriented(exit.Orientation).Outline?.ToPath().Bounds is { IsEmpty: false } bounds ? (bounds.Min.X, bounds.Max.X) : (0, 0);

    /// <summary>
    /// The end profile with <paramref name="id"/> as the module is redrawn with it: the catalogue's, or else the one the
    /// module carries (<see cref="ModuleRedraw"/>), and as the editor shows it.
    /// </summary>
    private static EndProfile? Profile(ModuleFileContent content, Catalogue catalogue, Guid id) =>
        catalogue.FindEndProfile(id) ?? content.FindEndProfile(id);

    /// <summary>The end profile of <paramref name="exit"/> (<see cref="Profile(ModuleFileContent, Catalogue, Guid)"/>); null when it has none.</summary>
    private static EndProfile? Profile(ModuleFileContent content, Catalogue catalogue, ModuleExit exit) =>
        exit.EndProfileFrom(id => Profile(content, catalogue, id));

    private static double Width(EndProfile? profile) => profile is null ? 0 : EndProfileAnalysis.PlateWidth(profile);

    /// <summary>
    /// Draws the module with through tracks between its end profiles, or without them, so that its tracks can be drawn by
    /// hand, as for a station (<see cref="ModuleRedraw.WithThroughTracks"/>).
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetDrawThroughTracks(bool draw, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>(draw ? "Draw through tracks" : "Remove through tracks", content => ModuleRedraw.WithThroughTracks(content, draw, catalogue) ?? content);

    /// <summary>
    /// For a module drawn without through tracks, how long the straight track from each end plate into the module is
    /// (<see cref="ModuleAutoDraw.EndTrackLength"/>), mm.
    /// </summary>
    public static double EndTrackLength(ModuleDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing.AutoDraw?.Parameters is { } parameters ? ModuleAutoDraw.EndTrackLength(parameters) : ModuleAutoDraw.DefaultEndTrackLength;
    }

    /// <summary>
    /// Makes the straight track from each end plate <paramref name="length"/> mm long, for a module drawn without through
    /// tracks. Its inner end is a track joint, which moves along the track (<see cref="TrackJoints.Moved"/>), so tracks drawn
    /// from it follow. Nothing changes for a module with through tracks or for a length that isn't positive.
    /// </summary>
    /// <remarks>
    /// The straight tracks are found where they are drawn: a track of one straight line, as long as the length set before,
    /// from within the joint tolerance of an end profile track position into the module. So they are found also when the
    /// end profile in the catalogue differs a little from the module's own copy, or an end plate was moved by hand.
    /// </remarks>
    public static IEditCommand<ModuleFileContent> SetEndTrackLength(double length, Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Change straight track from the ends", content =>
        {
            var drawing = content.Module.Drawing;
            if (drawing.AutoDraw is not { } record || record.Parameters.NumberOfThroughTracks != 0 || length <= 0) return content;
            var old = ModuleAutoDraw.EndTrackLength(record.Parameters);
            if (Math.Abs(length - old) <= Tolerance.Length) return content;
            var tolerance = FitTolerances.Default.Joint;
            foreach (var exit in drawing.Exits)
            {
                if (Profile(content, catalogue, exit) is not { } profile) continue;
                foreach (var position in ModuleGeometry.TrackPositions(exit, profile))
                {
                    if (EndTrack(drawing, position, old, tolerance) is not var (outer, inner)) continue;
                    var direction = inner - outer;
                    drawing = TrackJoints.Moved(drawing, inner, outer + direction * (length / direction.Length));
                }
            }
            drawing = drawing.With(edited => edited.AutoDraw = record with { Parameters = record.Parameters with { EndTrackLength = length } });
            drawing = WithEndTracks(drawing, id => Profile(content, catalogue, id));
            return content with { Module = content.Module.With(m => m.Drawing = drawing) };
        });

    /// <summary>
    /// <paramref name="content"/> with a straight track from each end profile track that has none, for a module drawn without
    /// through tracks: so that every end profile track has its track to join the module's tracks to, also in a module whose
    /// end profiles were changed before the straight tracks followed them. Unchanged for a module with through tracks.
    /// </summary>
    public static ModuleFileContent WithEndTracks(ModuleFileContent content, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(content);
        var drawing = WithEndTracks(content.Module.Drawing, endProfiles);
        return ReferenceEquals(drawing, content.Module.Drawing) ? content : content with { Module = content.Module.With(m => m.Drawing = drawing) };
    }

    /// <summary><paramref name="drawing"/> with a straight track from each end profile track that has none (<see cref="WithEndTracks(ModuleFileContent, Func{Guid, EndProfile?})"/>).</summary>
    private static ModuleDrawing WithEndTracks(ModuleDrawing drawing, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(endProfiles);
        if (drawing.AutoDraw is not { } record || record.Parameters.NumberOfThroughTracks != 0) return drawing;
        var length = ModuleAutoDraw.EndTrackLength(record.Parameters);
        var open = ModuleGeometry.OpenTrackPositions(drawing, endProfiles);
        if (open.Count == 0) return drawing;
        IEnumerable<TrackElement> added = [.. open.Select(position => new FlexTrack
        {
            Path = PathDrawing.Polyline([position.Position, position.Position - position.Forward * length]),
            IsGenerated = true,
        })];
        return drawing.With(d => d.TrackElements = [.. d.TrackElements, .. added]);
    }

    /// <summary>
    /// <paramref name="after"/>, where exits were changed directly from <paramref name="before"/>, with each straight track from
    /// an end profile track moved to where that track is now, its end profile moved along the plate or changed; tracks joined
    /// at its inner end follow (<see cref="TrackJoints.Moved"/>).
    /// </summary>
    private static ModuleDrawing WithEndTracksFollowing(ModuleDrawing before, ModuleDrawing after, Func<Guid, EndProfile?> endProfiles)
    {
        if (after.AutoDraw is not { } record || record.Parameters.NumberOfThroughTracks != 0) return after;
        var length = ModuleAutoDraw.EndTrackLength(record.Parameters);
        var tolerance = FitTolerances.Default.Joint;
        foreach (var exit in after.Exits)
        {
            if (before.Exit(exit.Label) is not { } old || old.EndProfileFrom(endProfiles) is not { } oldProfile || exit.EndProfileFrom(endProfiles) is not { } profile) continue;
            var from = ModuleGeometry.TrackPositions(old, oldProfile);
            var to = ModuleGeometry.TrackPositions(exit, profile);
            for (var i = 0; i < Math.Min(from.Count, to.Count); i++)
            {
                if (EndTrack(after, from[i], length, tolerance) is not var (outer, inner)) continue;
                var newOuter = to[i].Position;
                var newInner = newOuter - to[i].Forward * length;
                if (outer.IsCloseTo(newOuter) && inner.IsCloseTo(newInner)) continue;
                after = TrackJoints.Moved(after, inner, newInner);
                after = TrackJoints.Moved(after, outer, newOuter);
            }
        }
        return after;
    }

    /// <summary>
    /// The ends of the straight track from the end profile track at <paramref name="position"/>, <paramref name="length"/> mm
    /// long into the module, both within <paramref name="tolerance"/>; null when there is none.
    /// </summary>
    private static (Point Outer, Point Inner)? EndTrack(ModuleDrawing drawing, Pose position, double length, double tolerance)
    {
        foreach (var track in drawing.TrackElements.OfType<FlexTrack>())
        {
            var segments = track.Path.ToPath().Segments;
            if (segments is not [LineSegment line]) continue;
            foreach (var (outer, inner) in new[] { (line.Start, line.End), (line.End, line.Start) })
            {
                if (!outer.IsCloseTo(position.Position, tolerance) || Math.Abs(outer.DistanceTo(inner) - length) > tolerance) continue;
                if ((inner - outer).Dot(-position.Forward) <= 0) continue;
                return (outer, inner);
            }
        }
        return null;
    }

    /// <summary>Turns the end plate at exit <paramref name="exitLabel"/> the other side out.</summary>
    public static IEditCommand<ModuleFileContent> FlipEnd(string exitLabel) =>
        new EditCommand<ModuleFileContent>("Flip end profile", content => ModuleRedraw.WithEndFlipped(content, exitLabel) ?? content);

    /// <summary>
    /// Wires exit <paramref name="exitLabel"/> for <paramref name="railSystem"/>, or not, beside what else it is wired for
    /// (<see cref="ModuleExit.EffectiveRailSystems"/>, which for an exit of an older file are its end profile's). Nothing else
    /// changes: the rail system is only data for joining modules. An end is wired for at least one rail system, so taking
    /// away its last changes nothing.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetRailSystem(string exitLabel, RailSystem railSystem, bool isWired) =>
        new EditCommand<ModuleFileContent>("Set rail system", content =>
        {
            if (content.Module.Drawing.Exit(exitLabel) is not { } exit) return content;
            var current = exit.EffectiveRailSystems(exit.EndProfileFrom(content.FindEndProfile));
            List<RailSystem> changed = [.. (isWired ? current.Append(railSystem) : current.Where(r => r != railSystem)).Distinct().Order()];
            if (changed.Count == 0 || (exit.RailSystems is not null && changed.SequenceEqual(exit.RailSystems))) return content;
            return content with { Module = content.Module.With(m => m.Drawing = WithExit(m.Drawing, exitLabel, e => e.RailSystems = changed)!) };
        });

    /// <summary>Makes the curve turn the other way, redrawing the module.</summary>
    public static IEditCommand<ModuleFileContent> FlipCurve(Catalogue catalogue) =>
        new EditCommand<ModuleFileContent>("Flip curve", content => ModuleRedraw.WithCurveFlipped(content, catalogue) ?? content);
}
