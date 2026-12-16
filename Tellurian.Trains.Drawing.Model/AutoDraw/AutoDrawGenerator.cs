using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>One run of <see cref="ModuleAutoDraw.Create"/>.</summary>
internal sealed class AutoDrawGenerator(AutoDrawParameters parameters, Catalogue catalogue)
{
    private const string SummerAddOn = "MMM-Summer";
    private const double MinimumTaperAngle = 1;
    private const double MaximumTaperAngle = 89;
    private const double LoopAngle = 180;
    private const double FullTurn = 360;

    private readonly AutoDrawParameters _p = parameters;
    private readonly List<AutoDrawNote> _notes = [];
    private readonly Dictionary<Guid, EndProfile> _profiles = [];
    private readonly List<ResolvedExit> _shared = [];
    private AutoDrawStatus _status = AutoDrawStatus.Complete;
    // What a drawn exit is wired for: its standard's rail system, else two-rail (decision 22 of the Models' CrossAppReview.md).
    private RailSystem _railSystem = RailSystem.TwoRail;

    public AutoDrawResult Run()
    {
        var (standard, addOns) = ResolveStandard();
        if (standard is null) return Fail(AutoDrawNoteCode.UnknownStandard, $"The standard {_p.Standard} isn't in the catalogue.");
        _railSystem = standard.RailSystem ?? RailSystem.TwoRail;

        var (exits, internalJoints) = ResolveExits(standard);
        if (exits is null) return Result(null);

        var main = MainPath(standard);
        if (main is null) return Result(null);

        try
        {
            var drawing = exits.Count == 1
                ? EndOfLine(standard, main, exits[0], internalJoints)
                : PassThroughOrJunction(standard, main, exits, internalJoints);
            return Result(Module(standard, addOns, drawing));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return Fail(AutoDrawNoteCode.InvalidGeometry, $"The module can't be drawn from these parameters: {exception.Message}");
        }
    }

    private (ModuleStandard? Standard, IReadOnlyList<CatalogueReference> AddOns) ResolveStandard()
    {
        var name = _p.Standard.Trim();
        var standard = ModuleAutoDraw.DrawnStandard(name, catalogue);
        if (!ModuleAutoDraw.IsMappedSummerStandard(name, catalogue) || standard is null) return (standard, []);
        var addOn = catalogue.FindAddOn(standard.Id ?? Guid.Empty, SummerAddOn);
        Note(AutoDrawNoteCode.StandardMapped, $"{name} is drawn as {ModuleAutoDraw.SummerBaseStandard} with the add-on {SummerAddOn}.");
        return (standard, addOn is null ? [] : [new(addOn.Id, addOn.ShortName)]);
    }

    private (IReadOnlyList<ResolvedExit>? Exits, int InternalJoints) ResolveExits(ModuleStandard standard)
    {
        var exits = new List<ResolvedExit>();
        var internalJoints = _p.Exits.Count(ModuleAutoDraw.IsInternal);
        var plateExits = ModuleAutoDraw.PlateExits(_p);
        for (var i = 0; i < plateExits.Count; i++)
        {
            var exit = plateExits[i];
            var plateId = ModuleAutoDraw.PlateId(i);
            if (exit.HasNoEndProfile && _p.PlateWidth is > 0)
            {
                exits.Add(new(exit.Label, exit.Direction, null, plateId, _p.PlateWidth.Value, exit.PlateOffset));
                continue;
            }
            var profile = (exit.EndProfileId is { } id ? catalogue.FindEndProfile(id) : null) ?? catalogue.FindEndProfile(exit.EndProfile, standard.ScaleName);
            if (profile is null)
            {
                profile = DefaultEndProfile(standard);
                if (profile is null) return (null, 0);
                Note(AutoDrawNoteCode.EndProfileNotFound, $"The end profile {exit.EndProfile} of exit {exit.Label} isn't in the catalogue; {profile.Designation} is used.");
            }
            exits.Add(Resolved(exit.Label, exit.Direction, profile, plateId, exit.PlateOffset));
        }
        // Exits beside another exit's end profile, on its plate: as wide as that plate, and only with an end profile.
        _shared.Clear();
        foreach (var exit in _p.Exits.Where(e => ModuleAutoDraw.SharesPlate(_p, e)))
        {
            var owner = exits[plateExits.ToList().FindIndex(e => e.Label == exit.OnPlateOf)];
            var profile = (exit.EndProfileId is { } id ? catalogue.FindEndProfile(id) : null) ?? catalogue.FindEndProfile(exit.EndProfile, standard.ScaleName);
            if (profile is null)
            {
                Note(AutoDrawNoteCode.EndProfileNotFound, $"The end profile {exit.EndProfile} of exit {exit.Label} isn't in the catalogue; the exit isn't drawn.");
                continue;
            }
            _profiles[profile.Id] = profile;
            _shared.Add(new(exit.Label, owner.Direction, profile, owner.PlateId, owner.PlateWidth, exit.PlateOffset));
        }

        if (internalJoints > 0)
            Note(AutoDrawNoteCode.InternalExitsBecameJoints, $"{internalJoints} exit(s) with the {ModuleAutoDraw.InternalEndProfile} end profile are drawn as joints between sections.");

        if (exits.Count == 0)
        {
            var profile = DefaultEndProfile(standard);
            if (profile is null) return (null, 0);
            exits.AddRange(_p.IsEndOfLine
                ? [Resolved("A", ExitSide.Undefined, profile, ModuleAutoDraw.PlateId(0))]
                : [Resolved("W", ExitSide.Left, profile, ModuleAutoDraw.PlateId(0)), Resolved("E", ExitSide.Right, profile, ModuleAutoDraw.PlateId(1))]);
            Note(AutoDrawNoteCode.ExitsInferred, $"Exits inferred: {exits.Count} × {profile.Designation}.");
        }
        else if (exits.Count >= 2 && exits.All(e => e.Direction == ExitSide.Undefined))
        {
            Note(AutoDrawNoteCode.ExitDirectionsUndefined, $"Exit directions are undefined; exit {exits[0].Label} is drawn as the first exit.");
        }

        if (_p.IsEndOfLine && exits.Count > 1)
            Note(AutoDrawNoteCode.EndOfLineFlagMismatch, $"The module is flagged as end of line but has {exits.Count} exits.");
        else if (!_p.IsEndOfLine && exits.Count == 1)
            Note(AutoDrawNoteCode.EndOfLineFlagMismatch, "The module has one exit but isn't flagged as end of line.");

        foreach (var exit in exits)
        {
            if (exit.PlateWidth < Tolerance.Length)
            {
                Note(AutoDrawNoteCode.EndProfileWithoutOutline, $"The end profile {exit.Profile?.Designation} has no end-plate outline, so its width is unknown.", AutoDrawStatus.NeedsManualDrawing);
                return (null, 0);
            }
            if (exit.Profile is { } profile) _profiles[profile.Id] = profile;
        }
        return (exits, internalJoints);
    }

    /// <summary>An exit with <paramref name="profile"/>, on a plate as wide as the parameters say, or else as wide as the profile.</summary>
    private ResolvedExit Resolved(string label, ExitSide direction, EndProfile profile, int plateId, double plateOffset = 0) =>
        new(label, direction, profile, plateId, _p.PlateWidth is > 0 ? _p.PlateWidth.Value : EndProfileAnalysis.PlateWidth(profile), plateOffset);

    private EndProfile? DefaultEndProfile(ModuleStandard standard)
    {
        var doubleTrack = (_p.NumberOfThroughTracks ?? 1) >= 2;
        var id = doubleTrack ? standard.DefaultDoubleTrackEndProfileId : standard.DefaultSingleTrackEndProfileId;
        var profile = id is { } value ? catalogue.FindEndProfile(value) : null;
        if (profile is null)
            Note(AutoDrawNoteCode.MissingDefaultEndProfile, $"The standard {standard.ShortName} has no default {(doubleTrack ? "double" : "single")}-track end profile in the catalogue.", AutoDrawStatus.NeedsManualDrawing);
        return profile;
    }

    private SegmentPath? MainPath(ModuleStandard standard)
    {
        var straight = Math.Max(0, _p.Straight ?? 0);
        var angle = Math.Abs(_p.Angle ?? 0);
        var radius = _p.Radius is > 0 ? _p.Radius.Value : (double?)null;
        if (angle >= Tolerance.Angle && radius is null)
        {
            radius = standard.DefaultCurveRadius;
            if (radius is null)
            {
                Note(AutoDrawNoteCode.NoGeometry, $"The module has an angle but no radius, and {standard.ShortName} has no default radius.", AutoDrawStatus.NeedsManualDrawing);
                return null;
            }
            Note(AutoDrawNoteCode.DefaultRadiusUsed, $"The module has an angle but no radius; the default radius {radius:0} mm of {standard.ShortName} is used.");
        }
        if (straight < Tolerance.Length && angle < Tolerance.Angle)
        {
            Note(AutoDrawNoteCode.NoGeometry, "The module has no straight length and no curve.", AutoDrawStatus.NeedsManualDrawing);
            return null;
        }
        if (angle >= FullTurn - Tolerance.Angle || _p.IsTurntable)
            Note(AutoDrawNoteCode.CheckAngleOrTurntable, _p.IsTurntable ? "Turntable module: drawn as far as possible." : $"An angle of {angle:0.#}° is drawn as far as possible.", AutoDrawStatus.Check);

        var turn = _p.CurveDirection == CurveDirection.Left ? angle : -angle;
        var builder = new PathBuilder(Pose.Origin);
        return (_p.StraightPosition switch
        {
            StraightPosition.After => builder.Curve(radius ?? 0, turn).Straight(straight),
            StraightPosition.Split => builder.Straight(straight / 2).Curve(radius ?? 0, turn).Straight(straight / 2),
            _ => builder.Straight(straight).Curve(radius ?? 0, turn),
        }).Build();
    }

    private ModuleDrawing PassThroughOrJunction(ModuleStandard standard, SegmentPath main, IReadOnlyList<ResolvedExit> exits, int internalJoints)
    {
        var first = exits.FirstOrDefault(e => e.Direction == ExitSide.Left) ?? exits[0];
        var rest = exits.Where(e => e != first).ToList();
        var second = rest.FirstOrDefault(e => e.Direction == ExitSide.Right) ?? rest[0];
        var extras = rest.Where(e => e != second).ToList();

        var firstPlate = Plate(first, main.StartPose.Reversed());
        var secondPlate = Plate(second, main.EndPose);
        var firstExit = Exit(first, firstPlate);
        var secondExit = Exit(second, secondPlate, FarEndOrientation(second));
        var length = main.Length;

        if (extras.Count > 0) return Junction(standard, main, firstPlate, secondPlate, firstExit, secondExit, first, second, extras, internalJoints);

        var (right, left) = SideProfiles(main, first.PlateWidth / 2, second.PlateWidth / 2, Math.Max(first.PlateWidth, second.PlateWidth), isEndOfLine: false);
        var atFirst = OnPlate(firstExit, SharedExits(firstPlate, farEnd: false));
        var atSecond = OnPlate(secondExit, SharedExits(secondPlate, farEnd: true));
        ModuleExit[] ends = [.. atFirst, .. atSecond];
        var drawing = new ModuleDrawing
        {
            EndPlates = [firstPlate, secondPlate],
            Exits = [.. ends],
            MainPath = PathDrawing.From(main),
            Sides =
            [
                Side(ends, firstPlate, firstExit, secondPlate, secondExit, SidePath(main, right, 0, length)),
                Side(ends, secondPlate, secondExit, firstPlate, firstExit, SidePath(main, left, 0, length).Reversed()),
            ],
            TrackElements = [.. ThroughTracks(standard, main, atFirst, first.Label, atSecond, second.Label)],
        };
        return Finish(standard, main, drawing, right, left, internalJoints);
    }

    private ModuleDrawing EndOfLine(ModuleStandard standard, SegmentPath main, ResolvedExit only, int internalJoints)
    {
        var plate = Plate(only, main.StartPose.Reversed());
        var exit = Exit(only, plate);
        var length = main.Length;
        var (right, left) = SideProfiles(main, only.PlateWidth / 2, only.PlateWidth / 2, only.PlateWidth, isEndOfLine: true);
        var rightSide = SidePath(main, right, 0, length);
        var leftSide = SidePath(main, left, 0, length).Reversed();
        var side = new SegmentPath([.. rightSide.Segments, new LineSegment(rightSide.End, leftSide.Start), .. leftSide.Segments]);

        var isLoop = Math.Abs(_p.Angle ?? 0) >= LoopAngle - Tolerance.Angle;
        if (isLoop)
            Note(AutoDrawNoteCode.LoopModule, "One exit and a curve of 180° or more: probably a loop module. The return-loop track is drawn by hand.", AutoDrawStatus.Check);

        var exits = OnPlate(exit, SharedExits(plate, farEnd: false));
        var drawing = new ModuleDrawing
        {
            EndPlates = [plate],
            Exits = [.. exits],
            MainPath = PathDrawing.From(main),
            Sides = [Side(exits, plate, exit, plate, exit, side)],
            TrackElements = isLoop ? [] : [.. TerminusTracks(main, exits)],
        };
        return Finish(standard, main, drawing, right, left, internalJoints, rightSide.Length);
    }

    private ModuleDrawing Junction(ModuleStandard standard, SegmentPath main, ModuleEndPlate firstPlate, ModuleEndPlate secondPlate, ModuleExit? firstExit, ModuleExit? secondExit,
        ResolvedExit first, ResolvedExit second, IReadOnlyList<ResolvedExit> extras, int internalJoints)
    {
        var spacing = Math.Max(first.PlateWidth, second.PlateWidth) + ModuleAutoDraw.ProvisionalExitGap;
        var onRight = extras.Where(e => e.Direction != ExitSide.Left).ToList();
        var onLeft = extras.Where(e => e.Direction == ExitSide.Left).ToList();
        var endPose = main.EndPose;
        var rightPlates = onRight.Select((e, i) => (Resolved: e, Plate: Plate(e, endPose with { Position = endPose.Position + endPose.Left * (spacing * (i + 1)) }))).ToList();
        var leftPlates = onLeft.Select((e, i) => (Resolved: e, Plate: Plate(e, firstPlate.Pose with { Position = main.StartPose.Position + main.StartPose.Left * (spacing * (i + 1)) }))).Reverse().ToList();
        var rightExits = rightPlates.Select(p => Exit(p.Resolved, p.Plate, FarEndOrientation(p.Resolved), provisional: true));
        var leftExits = leftPlates.Select(p => Exit(p.Resolved, p.Plate, provisional: true));
        IReadOnlyList<ModuleEndPlate> plates = [firstPlate, secondPlate, .. rightPlates.Select(p => p.Plate), .. leftPlates.Select(p => p.Plate)];
        IReadOnlyList<ModuleExit?> exitOf = [firstExit, secondExit, .. rightExits, .. leftExits];
        var atFirst = OnPlate(firstExit, SharedExits(firstPlate, farEnd: false));
        var atSecond = OnPlate(secondExit, SharedExits(secondPlate, farEnd: true));
        IReadOnlyList<ModuleExit> ordered = [.. atFirst, .. atSecond, .. plates.Skip(2).SelectMany((plate, i) => OnPlate(exitOf[i + 2], SharedExits(plate, farEnd: plate.Id != firstPlate.Id)))];

        var sides = plates.Select((plate, i) =>
        {
            var j = (i + 1) % plates.Count;
            return Side(ordered, plate, exitOf[i], plates[j], exitOf[j], new SegmentPath([new LineSegment(plate.RightCorner, plates[j].LeftCorner)]));
        }).ToList();

        Note(AutoDrawNoteCode.JunctionNeedsCompletion, $"Junction: the exits {string.Join(", ", extras.Select(e => e.Label))} are placed provisionally; place them and draw the track work by hand.", AutoDrawStatus.NeedsManualCompletion);

        var drawing = new ModuleDrawing
        {
            EndPlates = [.. plates],
            Exits = [.. ordered],
            MainPath = PathDrawing.From(main),
            Sides = sides,
            TrackElements = [.. ThroughTracks(standard, main, atFirst, first.Label, atSecond, second.Label)],
        };
        var outline = ModuleGeometry.Outline(drawing, Lookup)!;
        if (Math.Max(_p.NumberOfSections ?? 1, internalJoints + 1) > 1)
            Note(AutoDrawNoteCode.SectionsNotGenerated, "Sections of junction modules are drawn by hand; the module is drawn as one section.");

        drawing = drawing.With(edited => edited.Sections = [new() { Label = "1", Outline = PathDrawing.From(outline) }]);
        if (_p.IsOperationPlace)
        {
            var side = sides[0].Path.ToPath();
            var outward = -(side.End - side.Start).Normalized.LeftNormal * standard.OperatorSpaceDepthOrDefault;
            drawing = drawing.With(edited => edited.OperatorSpaces = [new() { Attachment = new() { SideIndex = 0 }, Depth = standard.OperatorSpaceDepthOrDefault, Area = PathDrawing.Polyline([side.Start + outward, side.End + outward, side.End, side.Start], isClosed: true) }]);
        }
        return WithDuckUnder(drawing, outline);
    }

    /// <summary>Sections, internal joints, operator space and duck-under area for pass-through and end-of-line modules.</summary>
    private ModuleDrawing Finish(ModuleStandard standard, SegmentPath main, ModuleDrawing drawing, OffsetProfile right, OffsetProfile left, int internalJoints, double? operatorSideLength = null)
    {
        var length = main.Length;
        var count = Math.Max(1, Math.Max(_p.NumberOfSections ?? 1, internalJoints + 1));
        var cuts = Enumerable.Range(0, count + 1).Select(k => length * k / count).ToList();
        var sections = new List<Section>();
        var joints = new List<InternalJoint>();
        for (var k = 0; k < count; k++)
        {
            var r = SidePath(main, right, cuts[k], cuts[k + 1]);
            var l = SidePath(main, left, cuts[k], cuts[k + 1]).Reversed();
            var outline = new SegmentPath([.. r.Segments, new LineSegment(r.End, l.Start), .. l.Segments, new LineSegment(l.End, r.Start)], isClosed: true);
            sections.Add(new() { Label = $"{k + 1}", Outline = PathDrawing.From(outline) });
            if (k > 0)
            {
                joints.Add(new()
                {
                    FirstSection = $"{k}",
                    SecondSection = $"{k + 1}",
                    Start = SidePoint(main, right, cuts[k]),
                    End = SidePoint(main, left, cuts[k]),
                });
            }
        }
        drawing = drawing.With(edited => { edited.Sections = sections; edited.InternalJoints = joints; });

        if (_p.IsOperationPlace)
        {
            var depth = standard.OperatorSpaceDepthOrDefault;
            // Counter-clockwise, like all areas: along the outer edge, then back along the side.
            var outer = SidePath(main, right.Shifted(-depth), 0, length);
            var inner = SidePath(main, right, 0, length).Reversed();
            var area = new SegmentPath([.. outer.Segments, new LineSegment(outer.End, inner.Start), .. inner.Segments, new LineSegment(inner.End, outer.Start)], isClosed: true);
            drawing = drawing.With(edited => edited.OperatorSpaces = [new() { Attachment = new() { SideIndex = 0, To = operatorSideLength }, Depth = depth, Area = PathDrawing.From(area) }]);
        }
        CheckStraightSides(drawing);
        return WithDuckUnder(drawing, ModuleGeometry.Outline(drawing, Lookup)!);
    }

    /// <summary>Notes a straight side of a curve that comes closer to a track than half its track bed (<see cref="CurveSides.Straight"/>).</summary>
    private void CheckStraightSides(ModuleDrawing drawing)
    {
        if (_p.CurveSides != CurveSides.Straight || drawing.MainPath?.ToPath().Segments.OfType<ArcSegment>().Any() != true) return;
        var halfBed = _profiles.Values.SelectMany(p => p.Tracks).Select(t => t.EffectiveBedWidth).DefaultIfEmpty(0).Max() / 2;
        var tracks = drawing.TrackElements.SelectMany(t => t.Routes()).Select(r => r.Tessellate()).ToList();
        foreach (var side in drawing.Sides.Select(s => s.Path.Tessellate()))
        {
            if (!tracks.Any(track => Measure.PolylineToPolyline(side, track) < halfBed - Tolerance.Length)) continue;
            Note(AutoDrawNoteCode.StraightSideNearTrack, $"A straight side comes closer to a track than half its track bed ({halfBed:0.#} mm); check the module's width.", AutoDrawStatus.Check);
            return;
        }
    }

    /// <summary>
    /// The side beside <paramref name="main"/> from distance <paramref name="from"/> to <paramref name="to"/> along it:
    /// following the curve, or, with straight sides (<see cref="CurveSides.Straight"/>), the part of the whole side, with
    /// each curve made a straight line, between where lines square to the main path at those distances cross it.
    /// </summary>
    private SegmentPath SidePath(SegmentPath main, OffsetProfile profile, double from, double to)
    {
        if (_p.CurveSides != CurveSides.Straight) return SideBuilder.Build(main, profile, from, to);
        var side = SideBuilder.Straightened(SideBuilder.Build(main, profile, 0, main.Length));
        return side.Between(DistanceAlong(main, side, from), DistanceAlong(main, side, to));
    }

    /// <summary>The point of the side beside <paramref name="main"/> at <paramref name="at"/> along it, as <see cref="SidePath"/> draws it.</summary>
    private Point SidePoint(SegmentPath main, OffsetProfile profile, double at)
    {
        if (_p.CurveSides != CurveSides.Straight) return SideBuilder.Beside(main, at, profile.At(at));
        var side = SideBuilder.Straightened(SideBuilder.Build(main, profile, 0, main.Length));
        return side.PoseAt(DistanceAlong(main, side, at)).Position;
    }

    private static double DistanceAlong(SegmentPath main, SegmentPath side, double at) =>
        at <= Tolerance.Length ? 0 : at >= main.Length - Tolerance.Length ? side.Length : SideBuilder.Across(side, main.PoseAt(at));

    private ModuleDrawing WithDuckUnder(ModuleDrawing drawing, SegmentPath outline) =>
        _p.IsDuckunder ? drawing.With(edited => edited.DuckUnderAreas = [new() { Area = PathDrawing.From(outline) }]) : drawing;

    /// <summary>The right and left side offsets, including a widened body (ModuleDrawing §5.3).</summary>
    private (OffsetProfile Right, OffsetProfile Left) SideProfiles(SegmentPath main, double startHalfWidth, double endHalfWidth, double plateWidth, bool isEndOfLine)
    {
        var length = main.Length;
        var right = OffsetProfile.Linear(length, -startHalfWidth, -endHalfWidth);
        var left = OffsetProfile.Linear(length, startHalfWidth, endHalfWidth);
        var width = _p.Width ?? plateWidth;
        if (width < plateWidth - Tolerance.Length)
        {
            Note(AutoDrawNoteCode.WidthBelowPlateIgnored, $"The width {width:0} mm is smaller than the end plate ({plateWidth:0} mm) and is ignored.");
            return (right, left);
        }
        if (width <= plateWidth + Tolerance.Length) return (right, left);

        var target = width - Math.Max(startHalfWidth, endHalfWidth);
        var widened = Widened(length, startHalfWidth, isEndOfLine ? target : endHalfWidth, target, isEndOfLine);
        return _p.WideningSide == WideningSide.Left ? (right, widened) : (widened.Negated(), left);
    }

    private OffsetProfile Widened(double length, double start, double end, double target, bool isEndOfLine)
    {
        var slope = Math.Tan(Math.Clamp(_p.TaperAngle, MinimumTaperAngle, MaximumTaperAngle) * Math.PI / 180);
        var startTaper = (target - start) / slope;
        var endTaper = isEndOfLine ? 0 : (target - end) / slope;
        if (startTaper + endTaper <= length)
            return OffsetProfile.FromKnots((0, start), (startTaper, target), (length - endTaper, target), (length, isEndOfLine ? target : end));

        Note(AutoDrawNoteCode.WideningShortened, "The module is too short to reach its full width with the taper angle; it is narrower than the given width.");
        if (isEndOfLine) return OffsetProfile.FromKnots((0, start), (length, start + slope * length));
        var peakAt = Math.Clamp((end - start + slope * length) / (2 * slope), 0, length);
        return OffsetProfile.FromKnots((0, start), (peakAt, start + slope * peakAt), (length, end));
    }

    /// <summary>
    /// The tracks from the first exit to the second. Before both ends have end profiles, the tracks of the one that has
    /// run straight through to the other's plate; with neither there are none.
    /// </summary>
    private IReadOnlyList<TrackElement> ThroughTracks(ModuleStandard standard, SegmentPath main, IReadOnlyList<ModuleExit> atFirst, string firstLabel, IReadOnlyList<ModuleExit> atSecond, string secondLabel)
    {
        if (_p.NumberOfThroughTracks == 0) return [.. EndTracks(atFirst), .. EndTracks(atSecond)];
        var atStart = Laterals(main, 0, atFirst);
        var atEnd = Laterals(main, main.Length, atSecond);
        if (atStart.Count == 0 && atEnd.Count == 0) return [];
        if (atStart.Count == 0) atStart = atEnd;
        if (atEnd.Count == 0) atEnd = atStart;
        CheckTrackCount(Math.Max(atStart.Count, atEnd.Count));

        var tracks = new List<TrackElement>();
        foreach (var (from, to) in PairTracks(atStart, atEnd, firstLabel, secondLabel))
        {
            if (Math.Abs(from - to) < Tolerance.Length)
            {
                tracks.Add(Generated(main.Offset(from)));
            }
            else if (ReverseCurves(standard, main, from, to) is { } path)
            {
                tracks.Add(Generated(path));
            }
            else
            {
                Note(AutoDrawNoteCode.TrackNotGenerated, $"The track from {from:0.#} mm to {to:0.#} mm beside the centre line can't be generated with reverse curves; draw it by hand.", AutoDrawStatus.NeedsManualCompletion);
            }
        }
        return tracks;
    }

    private IReadOnlyList<TrackElement> TerminusTracks(SegmentPath main, IReadOnlyList<ModuleExit> exits)
    {
        if (_p.NumberOfThroughTracks == 0) return EndTracks(exits);
        var laterals = Laterals(main, 0, exits);
        if (laterals.Count == 0) return [];
        CheckTrackCount(laterals.Count);
        var trackLength = main.Length - ModuleAutoDraw.BufferStopMargin;
        if (trackLength < Tolerance.Length)
        {
            Note(AutoDrawNoteCode.TrackNotGenerated, "The module is too short for tracks with buffer stops.", AutoDrawStatus.NeedsManualCompletion);
            return [];
        }
        var centre = main.Between(0, trackLength);
        return [.. laterals.SelectMany(lateral =>
        {
            var path = centre.Offset(lateral);
            return new TrackElement[] { Generated(path), new BufferStop { Pose = path.EndPose.Reversed(), IsGenerated = true } };
        })];
    }

    private void CheckTrackCount(int fromProfiles)
    {
        if (_p.NumberOfThroughTracks is { } given && given != fromProfiles)
            Note(AutoDrawNoteCode.ThroughTracksMismatch, $"{given} through track(s) are registered, but the end profiles have {fromProfiles}; the end profiles are followed.");
    }

    /// <summary>
    /// The lateral offsets (positive left of the main path) of the tracks of all the end profiles on one end plate, from
    /// right to left; none when the plate has no end profile yet.
    /// </summary>
    private List<double> Laterals(SegmentPath main, double at, IEnumerable<ModuleExit> exits)
    {
        var pose = main.PoseAt(at);
        return [.. exits
            .SelectMany(e => e.EndProfileFrom(Lookup) is { } profile ? ModuleGeometry.TrackPositions(e, profile) : [])
            .Select(t => (t.Position - pose.Position).Dot(pose.Left))
            .Order()];
    }

    /// <summary>The exits on one end plate: the one it belongs to, if it has an end profile, and those beside it.</summary>
    private static IReadOnlyList<ModuleExit> OnPlate(ModuleExit? owner, IEnumerable<ModuleExit> shared) =>
        [.. new[] { owner }.OfType<ModuleExit>(), .. shared];

    /// <summary>The exits beside another exit's end profile on <paramref name="plate"/>; mirrored as at the far end when <paramref name="farEnd"/>.</summary>
    private IReadOnlyList<ModuleExit> SharedExits(ModuleEndPlate plate, bool farEnd) =>
        [.. _shared.Where(s => s.PlateId == plate.Id).Select(s => Exit(s, plate, farEnd ? FarEndOrientation(s) : ProfileOrientation.Normal)).OfType<ModuleExit>()];

    /// <summary>
    /// Pairs track position i at the first exit with position i at the second. When the counts differ,
    /// the nearest positions are paired and the rest are reported.
    /// </summary>
    private List<(double From, double To)> PairTracks(List<double> atStart, List<double> atEnd, string firstLabel, string secondLabel)
    {
        if (atStart.Count == atEnd.Count) return [.. atStart.Zip(atEnd)];

        var candidates = atStart.SelectMany((from, i) => atEnd.Select((to, j) => (i, j, Distance: Math.Abs(from - to)))).OrderBy(c => c.Distance).ThenBy(c => c.i);
        var (usedStart, usedEnd) = (new HashSet<int>(), new HashSet<int>());
        var pairs = new List<(double, double)>();
        foreach (var (i, j, _) in candidates)
        {
            if (usedStart.Contains(i) || usedEnd.Contains(j)) continue;
            usedStart.Add(i);
            usedEnd.Add(j);
            pairs.Add((atStart[i], atEnd[j]));
        }
        foreach (var i in Enumerable.Range(0, atStart.Count).Where(i => !usedStart.Contains(i)))
            Note(AutoDrawNoteCode.TrackNotGenerated, $"The track at exit {firstLabel} ({atStart[i]:0.#} mm beside the centre line) has no counterpart at exit {secondLabel}; draw it by hand.", AutoDrawStatus.NeedsManualCompletion);
        foreach (var j in Enumerable.Range(0, atEnd.Count).Where(j => !usedEnd.Contains(j)))
            Note(AutoDrawNoteCode.TrackNotGenerated, $"The track at exit {secondLabel} ({atEnd[j]:0.#} mm beside the centre line) has no counterpart at exit {firstLabel}; draw it by hand.", AutoDrawStatus.NeedsManualCompletion);
        return pairs;
    }

    /// <summary>
    /// A track that moves sideways from <paramref name="from"/> to <paramref name="to"/> with two reverse
    /// curves centred on a straight module. Null if it doesn't fit, or if the module isn't straight.
    /// </summary>
    private static SegmentPath? ReverseCurves(ModuleStandard standard, SegmentPath main, double from, double to)
    {
        if (main.Segments.Any(s => s is not LineSegment)) return null;
        var radius = standard.MinimumReverseCurveRadius ?? ModuleAutoDraw.FallbackReverseCurveRadius;
        var shift = to - from;
        if (Math.Abs(shift) > 2 * radius) return null;
        var turn = Math.Acos(1 - Math.Abs(shift) / (2 * radius));
        var curvesLength = 2 * radius * Math.Sin(turn);
        if (curvesLength > main.Length) return null;
        var straight = (main.Length - curvesLength) / 2;
        var degrees = Math.Sign(shift) * turn * 180 / Math.PI;
        var start = main.StartPose with { Position = main.StartPose.Position + main.StartPose.Left * from };
        return new PathBuilder(start).Straight(straight).Curve(radius, degrees).Curve(radius, -degrees).Straight(straight).Build();
    }

    private static FlexTrack Generated(SegmentPath path) => new() { Path = PathDrawing.From(path), IsGenerated = true };

    /// <summary>
    /// Without through tracks, the straight track each end profile track on the plate gets from the end plate into the module
    /// (<see cref="ModuleAutoDraw.EndTrackLength"/>); the tracks drawn inside the module are joined to its inner end.
    /// </summary>
    private IReadOnlyList<TrackElement> EndTracks(IEnumerable<ModuleExit> exits)
    {
        var length = ModuleAutoDraw.EndTrackLength(_p);
        return [.. exits
            .SelectMany(e => e.EndProfileFrom(Lookup) is { } profile ? ModuleGeometry.TrackPositions(e, profile) : [])
            .Select(position => Generated(new PathBuilder(position.Reversed()).Straight(length).Build()))];
    }

    /// <summary>The end plate of <paramref name="exit"/>, centred at <paramref name="pose"/>.</summary>
    private static ModuleEndPlate Plate(ResolvedExit exit, Pose pose) => new() { Id = exit.PlateId, Pose = pose, Width = exit.PlateWidth };

    /// <summary>The exit on <paramref name="plate"/> at its offset; null when it has no end profile yet, so only the plate is drawn.</summary>
    private ModuleExit? Exit(ResolvedExit exit, ModuleEndPlate plate, ProfileOrientation orientation = ProfileOrientation.Normal, bool provisional = false) =>
        exit.Profile is not { } profile ? null : new()
        {
            Label = exit.Label,
            Direction = exit.Direction,
            EndProfile = new(profile.Id, profile.Designation),
            Orientation = orientation,
            RailSystems = [_railSystem],
            PlateId = plate.Id,
            PlateOffset = exit.PlateOffset,
            Pose = plate.ExitPose(exit.PlateOffset),
            IsPositionProvisional = provisional,
        };

    /// <summary>
    /// A side from the right corner of <paramref name="from"/> to the left corner of <paramref name="to"/>. It refers to
    /// the plates, and also to their exits, by side and number among <paramref name="exits"/>, for readers that don't know plates.
    /// </summary>
    private static ModuleSide Side(IReadOnlyList<ModuleExit> exits, ModuleEndPlate from, ModuleExit? fromExit, ModuleEndPlate to, ModuleExit? toExit, SegmentPath path) => new()
    {
        FromPlate = from.Id,
        ToPlate = to.Id,
        FromExit = fromExit is null ? null : ExitPlace.Of(exits, fromExit),
        ToExit = toExit is null ? null : ExitPlace.Of(exits, toExit),
        Path = PathDrawing.From(path),
    };

    /// <summary>
    /// The orientation of an exit at the far end of the main path (ModuleDrawing §4.3). Each end is seen from outside,
    /// so an asymmetric profile is mirrored there to keep its asymmetric feature on the same side of the track,
    /// unless the module turns it over (<i>Endewender</i>).
    /// </summary>
    private ProfileOrientation FarEndOrientation(ResolvedExit exit) =>
        _p.IsEndProfileSwitcher || exit.Profile is null || EndProfileAnalysis.Analyze(exit.Profile).IsSymmetric ? ProfileOrientation.Normal : ProfileOrientation.Mirrored;

    private Module Module(ModuleStandard standard, IReadOnlyList<CatalogueReference> addOns, ModuleDrawing drawing) => WithTrackList(standard, new()
    {
        Id = _p.ModuleId ?? Guid.NewGuid(),
        Name = _p.Name,
        Number = _p.Number,
        Prefix = _p.Prefix,
        ModuleOwners = _p.ModuleOwners,
        ConfigurationLabel = _p.ConfigurationLabel,
        Standard = standard.NameOnly,
        AddOns = [.. addOns],
        NumberOfThroughTracks = _p.NumberOfThroughTracks,
        IsTurntable = _p.IsTurntable,
        IsEndProfileSwitcher = _p.IsEndProfileSwitcher,
        Drawing = drawing.WithInferredExitDirections().With(edited => { edited.RegistryMeasures = new()
            {
                Straight = _p.Straight,
                Radius = _p.Radius,
                Angle = _p.Angle,
                Length = _p.Length,
                Width = _p.Width,
                NumberOfSections = _p.NumberOfSections,
            }; edited.AutoDraw = new() { GeneratorVersion = ModuleAutoDraw.GeneratorVersion, Parameters = _p }; edited.NumberTrackElements(); }),
    });

    /// <summary>The list of tracks of the generated tracks, with their lengths (spec MD-8).</summary>
    private Module WithTrackList(ModuleStandard standard, Module module)
    {
        EndProfile? Find(Guid id) => Lookup(id) ?? catalogue.FindEndProfile(id);
        return module.WithGeneratedTrackList().WithMeasuredTracks(StationTrackMeasurement.FoulingDistance(standard, Find), Find);
    }

    private EndProfile? Lookup(Guid id) => _profiles.GetValueOrDefault(id);

    private void Note(AutoDrawNoteCode code, string message, AutoDrawStatus status = AutoDrawStatus.Complete)
    {
        _notes.Add(new(code, message));
        if (status > _status) _status = status;
    }

    private AutoDrawResult Fail(AutoDrawNoteCode code, string message)
    {
        Note(code, message, AutoDrawStatus.NeedsManualDrawing);
        return Result(null);
    }

    private AutoDrawResult Result(Module? module) => new()
    {
        Status = module is null ? AutoDrawStatus.NeedsManualDrawing : _status,
        Module = module,
        Notes = _notes,
    };
}
