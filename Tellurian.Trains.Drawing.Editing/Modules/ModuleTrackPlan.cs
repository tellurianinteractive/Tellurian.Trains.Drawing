using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that draw a module's tracks as polylines (spec MD-6): add a track, move, insert and delete its points,
/// delete tracks. A track is a <see cref="FlexTrack"/> of straight lines, joined to another where its end lies on it, at
/// one of its points or between them. Moving a point moves what is joined there: the ends of tracks at the point follow,
/// and a branch joined between the point and its neighbours stays where it was along that line. A track changed by hand
/// is no longer a generated one (<see cref="TrackElement.IsGenerated"/>).
/// </summary>
public static class ModuleTrackPlan
{
    /// <summary>Whether <paramref name="element"/> can be edited as a polyline: a track of straight lines.</summary>
    public static bool IsPolyline(TrackElement element) =>
        element is FlexTrack track && track.Path.ToPath().Segments is { Count: > 0 } segments && segments.All(s => s is LineSegment);

    /// <summary>The points of a polyline track, from its start to its end; none for another kind of element.</summary>
    public static IReadOnlyList<Point> Points(TrackElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!IsPolyline(element)) return [];
        var segments = ((FlexTrack)element).Path.ToPath().Segments;
        return [segments[0].Start, .. segments.Select(s => s.End)];
    }

    /// <summary>The track with element id <paramref name="id"/> in <paramref name="drawing"/>, if it is a polyline.</summary>
    public static FlexTrack? Track(ModuleDrawing drawing, int id)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing.TrackElements.FirstOrDefault(e => e.Id == id) is { } element && IsPolyline(element) ? (FlexTrack)element : null;
    }

    /// <summary>Adds a track through <paramref name="points"/>, at least two, as drawn with the track tool.</summary>
    public static IEditCommand<ModuleFileContent> Add(IReadOnlyList<Point> points) =>
        new EditCommand<ModuleFileContent>("Add track", content =>
        {
            var distinct = points.Where((p, i) => i == 0 || !p.IsCloseTo(points[i - 1])).ToList();
            if (distinct.Count < 2) return content;
            return WithDrawing(content, content.Module.Drawing.With(edited =>
            {
                edited.TrackElements = [.. edited.TrackElements, new FlexTrack { Path = PathDrawing.Polyline(TurntableTracks.Radial(edited, distinct)) }];
                edited.NumberTrackElements();
            }));
        });

    /// <summary>
    /// Adds a track parallel to track <paramref name="id"/>, <paramref name="distance"/> mm from it, to its left as seen from
    /// its first point towards its last when <paramref name="toTheLeft"/>, otherwise to its right: every line moved sideways
    /// and the bends kept at the same distance (<see cref="Polyline.Offset"/>). Its ends are free, to be joined as needed.
    /// </summary>
    public static IEditCommand<ModuleFileContent> ParallelCopy(int id, double distance, bool toTheLeft) =>
        new EditCommand<ModuleFileContent>("Parallel track", content =>
        {
            if (distance <= 0 || Track(content.Module.Drawing, id) is not { } track) return content;
            var parallel = new Polyline(Points(track), isClosed: false).Offset(toTheLeft ? distance : -distance);
            return Add(parallel.Points).Apply(content);
        });

    /// <summary>
    /// Moves point <paramref name="index"/> of track <paramref name="id"/> to <paramref name="to"/>, with what is joined there
    /// (<see cref="WithPointMoved"/>).
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetPoint(int id, int index, Point to) =>
        new EditCommand<ModuleFileContent>("Move track point", content =>
            WithPointMoved(content.Module.Drawing, id, index, to) is { } drawing ? WithDrawing(content, drawing) : content);

    /// <summary>Adds a point to track <paramref name="id"/> in the middle of the line after point <paramref name="after"/>.</summary>
    public static IEditCommand<ModuleFileContent> InsertPoint(int id, int after) =>
        new EditCommand<ModuleFileContent>("Add track point", content =>
        {
            if (Track(content.Module.Drawing, id) is not { } track) return content;
            var points = Points(track).ToList();
            if (after < 0 || after >= points.Count - 1) return content;
            points.Insert(after + 1, Point.Lerp(points[after], points[after + 1], 0.5));
            return WithDrawing(content, Replaced(content.Module.Drawing, track, points));
        });

    /// <summary>
    /// Splits track <paramref name="id"/> into tracks of their own, each from one place where something meets it to the
    /// next: its points, the ends of other tracks on it, as where a branch starts, single and double slips where it crosses
    /// another track, and the module's outline where it crosses it. Not at a flat crossing (one without slips), which stays
    /// two tracks crossing. The parts end where the next starts, so they stay joined. The first part keeps the track's id;
    /// each part keeps its gauges and station track, and the parts with the track's ends its mark as a future extension.
    /// Nothing changes when there is no such place between its ends.
    /// </summary>
    public static IEditCommand<ModuleFileContent> Split(int id) =>
        new EditCommand<ModuleFileContent>("Split track", content =>
        {
            var drawing = content.Module.Drawing;
            if (Track(drawing, id) is not { } track) return content;
            var points = Points(track);
            var crossings = TrackCrossings.Of(drawing).Where(c => c.FirstTrack == id || c.SecondTrack == id).ToList();
            bool IsFlatCrossing(Point at) =>
                crossings.Exists(c => c.At.IsCloseTo(at, ModuleGeometry.CornerTolerance) && ModuleCrossings.SlipsOf(drawing, c) is null);

            // The places between the points: other tracks' ends, slips and the outline, each on its line.
            var places = OtherEnds(drawing, track)
                .Concat(crossings.Where(c => ModuleCrossings.SlipsOf(drawing, c) is not null).Select(c => c.At))
                .Concat(OutlineCrossings(ModuleJoints.Outline(content), points));
            var between = Enumerable.Range(0, points.Count - 1).Select(_ => new List<Point>()).ToList();
            foreach (var place in places)
            {
                if (points.Any(p => p.IsCloseTo(place, ModuleGeometry.CornerTolerance))) continue;
                for (var line = 0; line + 1 < points.Count; line++)
                {
                    if (!Measure.ClosestPointOnSegment(place, points[line], points[line + 1]).IsCloseTo(place, ModuleGeometry.CornerTolerance)) continue;
                    if (!between[line].Exists(p => p.IsCloseTo(place, ModuleGeometry.CornerTolerance))) between[line].Add(place);
                    break;
                }
            }

            var split = new List<Point> { points[0] };
            var cuts = new List<int>();
            for (var line = 0; line + 1 < points.Count; line++)
            {
                foreach (var place in between[line].OrderBy(p => p.DistanceTo(points[line])))
                {
                    cuts.Add(split.Count);
                    split.Add(place);
                }
                if (line + 2 < points.Count && !IsFlatCrossing(points[line + 1])) cuts.Add(split.Count);
                split.Add(points[line + 1]);
            }
            return cuts.Count == 0 ? content : WithDrawing(content, Split(drawing, track, split, cuts));
        });

    /// <summary>Where the lines through <paramref name="points"/> cross <paramref name="outline"/>, their ends left out.</summary>
    private static IEnumerable<Point> OutlineCrossings(SegmentPath? outline, IReadOnlyList<Point> points)
    {
        if (outline is null) yield break;
        var edges = outline.Tessellate();
        var corners = edges.Points;
        for (var line = 0; line + 1 < points.Count; line++)
            for (var e = 0; e < edges.EdgeCount; e++)
                if (Measure.SegmentIntersection(points[line], points[line + 1], corners[e], corners[(e + 1) % corners.Count]) is { } at) yield return at;
    }

    /// <summary>
    /// <paramref name="drawing"/> with <paramref name="track"/>, going through <paramref name="points"/>, split at the
    /// points <paramref name="cuts"/>, by their indexes, none of them an end.
    /// </summary>
    private static ModuleDrawing Split(ModuleDrawing drawing, FlexTrack track, IReadOnlyList<Point> points, IReadOnlyList<int> cuts)
    {
        var bounds = cuts.Prepend(0).Append(points.Count - 1).ToList();
        var parts = new List<TrackElement>();
        for (var p = 0; p + 1 < bounds.Count; p++)
        {
            var (first, last) = (bounds[p], bounds[p + 1]);
            var isPartWithEnd = first == 0 || last == points.Count - 1;
            parts.Add(track.With(part =>
            {
                part.Path = PathDrawing.Polyline([.. points.Skip(first).Take(last - first + 1)]);
                part.IsGenerated = false;
                part.IsFutureExtension = track.IsFutureExtension && isPartWithEnd;
                if (first > 0) part.Id = 0;
            }));
        }
        return drawing.With(edited =>
        {
            edited.TrackElements = [.. edited.TrackElements.SelectMany(e => e.Id == track.Id ? parts : [e])];
            edited.NumberTrackElements();
        });
    }

    /// <summary>
    /// Moves the selected tracks and track points by <paramref name="offset"/>: a point with what is joined there, a whole
    /// track with all its points.
    /// </summary>
    public static IEditCommand<ModuleFileContent> Move(IReadOnlyList<ModuleItem> items, Vector offset) =>
        new EditCommand<ModuleFileContent>("Move tracks", content =>
        {
            var drawing = content.Module.Drawing;
            var whole = items.Where(i => i.Kind == ModuleItemKind.Track).Select(i => i.Joint).ToHashSet();
            foreach (var id in whole)
            {
                if (Track(drawing, id) is { } track) drawing = Replaced(drawing, track, [.. Points(track).Select(p => p + offset)]);
                else if (drawing.TrackElements.FirstOrDefault(e => e.Id == id) is Turntable turntable)
                    drawing = WithTurntable(drawing, turntable.Id, t => t.Center += offset);
            }
            foreach (var item in items.Where(i => i.Kind == ModuleItemKind.TrackPoint && !whole.Contains(i.Joint)))
            {
                if (Track(drawing, item.Joint) is not { } track || Points(track) is not { } points || item.Point >= points.Count) continue;
                drawing = WithPointMoved(drawing, item.Joint, item.Point, points[item.Point] + offset) ?? drawing;
            }
            return ReferenceEquals(drawing, content.Module.Drawing) ? content : WithDrawing(content, drawing);
        });

    /// <summary>
    /// Deletes the selected tracks, and the selected points of the others; a track keeps at least two points, so deleting
    /// more deletes the track.
    /// </summary>
    public static IEditCommand<ModuleFileContent> Delete(IReadOnlyList<ModuleItem> items) =>
        new EditCommand<ModuleFileContent>("Delete tracks", content =>
        {
            var drawing = content.Module.Drawing;
            var whole = items.Where(i => i.Kind == ModuleItemKind.Track).Select(i => i.Joint).ToHashSet();
            var elements = new List<TrackElement>();
            foreach (var element in drawing.TrackElements)
            {
                if (whole.Contains(element.Id)) continue;
                var deleted = items.Where(i => i.Kind == ModuleItemKind.TrackPoint && i.Joint == element.Id).Select(i => i.Point).ToHashSet();
                if (deleted.Count == 0 || !IsPolyline(element))
                {
                    elements.Add(element);
                    continue;
                }
                var kept = Points(element).Where((_, i) => !deleted.Contains(i)).ToList();
                if (kept.Count >= 2) elements.Add(element.With(edited => { ((FlexTrack)edited).Path = PathDrawing.Polyline(kept); edited.IsGenerated = false; }));
            }
            return elements.Count == drawing.TrackElements.Count && whole.Count == 0 && !items.Any(i => i.Kind == ModuleItemKind.TrackPoint)
                ? content
                : WithDrawing(content, drawing.With(edited => edited.TrackElements = elements));
        });

    /// <summary>
    /// <paramref name="drawing"/> with point <paramref name="index"/> of track <paramref name="id"/> at <paramref name="to"/>:
    /// the ends of tracks at the point follow (<see cref="TrackJoints.Moved"/>), and a track end lying on one of the two lines
    /// next to the point, between its ends, keeps its share of the way along that line. Null when there is no such point.
    /// </summary>
    public static ModuleDrawing? WithPointMoved(ModuleDrawing drawing, int id, int index, Point to)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (Track(drawing, id) is not { } track || Points(track) is not { } points || index < 0 || index >= points.Count) return null;
        var from = points[index];
        if (from.IsCloseTo(to, Tolerance.Length / 1000)) return null;
        var moved = points.ToList();
        moved[index] = to;
        // The branches between the point and its neighbours, with where they are along their line, before anything moves.
        var branches = new List<(Point At, Point Start, Point End, double Share)>();
        foreach (var neighbour in new[] { index - 1, index + 1 }.Where(n => n >= 0 && n < points.Count))
        {
            var (a, b) = (points[Math.Min(index, neighbour)], points[Math.Max(index, neighbour)]);
            foreach (var end in OtherEnds(drawing, track))
            {
                if (end.IsCloseTo(a, ModuleGeometry.CornerTolerance) || end.IsCloseTo(b, ModuleGeometry.CornerTolerance)) continue;
                var closest = Measure.ClosestPointOnSegment(end, a, b);
                if (!closest.IsCloseTo(end, ModuleGeometry.CornerTolerance)) continue;
                branches.Add((end, a, b, a.DistanceTo(end) / a.DistanceTo(b)));
            }
        }
        var result = TrackJoints.Moved(drawing, from, to);
        result = Replaced(result, Track(result, id)!, moved);
        foreach (var (at, a, b, share) in branches)
        {
            var newA = a.IsCloseTo(from, ModuleGeometry.CornerTolerance) ? to : a;
            var newB = b.IsCloseTo(from, ModuleGeometry.CornerTolerance) ? to : b;
            result = TrackJoints.Moved(result, at, Point.Lerp(newA, newB, share));
        }
        return result;
    }

    /// <summary>The ends of the tracks other than <paramref name="track"/>.</summary>
    private static IEnumerable<Point> OtherEnds(ModuleDrawing drawing, TrackElement track) =>
        drawing.TrackElements.Where(e => !ReferenceEquals(e, track)).SelectMany(e => e.Routes()).SelectMany(r => new[] { r.Start, r.End });

    /// <summary>
    /// Gives turntable <paramref name="id"/> the <paramref name="diameter"/>, mm, keeping its centre; a diameter that isn't
    /// positive changes nothing.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetTurntableDiameter(int id, double diameter) =>
        new EditCommand<ModuleFileContent>("Change turntable diameter", content =>
            diameter > 0 && content.Module.Drawing.TrackElements.Any(e => e.Id == id && e is Turntable)
                ? WithDrawing(content, WithTurntable(content.Module.Drawing, id, t => t.Diameter = diameter))
                : content);

    /// <summary>
    /// Gives turntable <paramref name="id"/> the track angles, degrees (<see cref="Turntable.TrackAngles"/>); none, for tracks
    /// anywhere round it.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetTurntableTrackAngles(int id, IReadOnlyList<double> angles) =>
        new EditCommand<ModuleFileContent>("Change turntable track angles", content =>
        {
            ArgumentNullException.ThrowIfNull(angles);
            if (!content.Module.Drawing.TrackElements.Any(e => e.Id == id && e is Turntable)) return content;
            var normalized = TurntableTracks.Normalized(angles);
            return WithDrawing(content, WithTurntable(content.Module.Drawing, id, t => t.TrackAngles = normalized.Count > 0 ? [.. normalized] : null));
        });

    /// <summary>
    /// Marks track <paramref name="id"/> as track for a future extension of the module, or not (<see cref="TrackElement.IsFutureExtension"/>):
    /// where it ends at an end plate it needs no end profile, and end profiles aren't matched to it.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetFutureExtension(int id, bool isFutureExtension) =>
        new EditCommand<ModuleFileContent>("Mark future extension", content =>
            content.Module.Drawing.TrackElements.Any(e => e.Id == id && e.IsFutureExtension != isFutureExtension)
                ? WithDrawing(content, content.Module.Drawing.With(edited => edited.TrackElements =
                    [.. edited.TrackElements.Select(e => e.Id == id ? e.With(changed => changed.IsFutureExtension = isFutureExtension) : e)]))
                : content);

    /// <summary>
    /// Gives track <paramref name="id"/> the <paramref name="gauge"/>, mm, or takes it away, among the gauges it has
    /// (<see cref="TrackGauges.EffectiveGauges"/>, its scale's standard gauge when it states none): several make a
    /// mixed-gauge track. A track left with only the standard gauge states none, as before gauges were given, and one left
    /// with none keeps the gauge it had. The legacy narrow-gauge mark is replaced by the gauges.
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetGauge(int id, double gauge, bool hasIt) =>
        new EditCommand<ModuleFileContent>("Change gauge", content =>
        {
            if (content.Module.Drawing.TrackElements.FirstOrDefault(e => e.Id == id) is not { } track) return content;
            var scale = content.Module.Standard?.Scale;
            var standard = TrackGauges.Standard(scale);
            var current = TrackGauges.EffectiveGauges(track, scale) is { Count: > 0 } stated ? stated : standard is { } s ? [s] : [];
            List<double> gauges = hasIt
                ? [.. current.Append(gauge).Distinct().Order()]
                : [.. current.Where(g => Math.Abs(g - gauge) > Tolerance.Length)];
            if (gauges.Count == 0) return content;
            var stateless = standard is { } only && gauges is [var single] && Math.Abs(single - only) <= Tolerance.Length;
            return WithDrawing(content, content.Module.Drawing.With(edited => edited.TrackElements =
                [.. edited.TrackElements.Select(e => e.Id == id ? e.With(changed =>
                {
                    changed.Gauges = stateless ? null : gauges;
                    changed.IsNarrowGauge = false;
                }) : e)]));
        });

    private static ModuleDrawing WithTurntable(ModuleDrawing drawing, int id, Action<Turntable> change) =>
        drawing.With(edited => edited.TrackElements = [.. edited.TrackElements.Select(e => e.Id == id && e is Turntable ? e.With(changed => change((Turntable)changed)) : e)]);

    /// <summary>
    /// <paramref name="drawing"/> with <paramref name="track"/> going through <paramref name="points"/>, drawn by hand now;
    /// meeting a turntable's rim at right angles (<see cref="TurntableTracks"/>).
    /// </summary>
    private static ModuleDrawing Replaced(ModuleDrawing drawing, FlexTrack track, IReadOnlyList<Point> points)
    {
        var radial = TurntableTracks.Radial(drawing, points);
        return drawing.With(edited => edited.TrackElements = [.. edited.TrackElements.Select(e => e.Id == track.Id
            ? e.With(changed => { ((FlexTrack)changed).Path = PathDrawing.Polyline(radial); changed.IsGenerated = false; })
            : e)]);
    }

    private static ModuleFileContent WithDrawing(ModuleFileContent content, ModuleDrawing drawing) =>
        content with { Module = content.Module.With(m => m.Drawing = drawing) };
}
