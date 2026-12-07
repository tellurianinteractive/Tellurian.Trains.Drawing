using System.Globalization;
using Tellurian.Trains.Drawing.Import.Dxf;

namespace Tellurian.Trains.Drawing.Import.EndProfiles;

/// <summary>
/// Makes an end profile from a CAD drawing of an end plate in end view, as the standards' drawings have them: the
/// largest closed outline with a straight bottom is the plate, its lines and arcs kept as drawn; circles in it up to
/// <see cref="ImportTolerances.MaxScrewHoleDiameter"/> are screw holes, and other openings, such as for cables, are
/// left out. Tracks come from rails drawn above the plate, pairs of small closed shapes about a gauge apart; without
/// them, from the track beds: level stretches of the plate's top that are higher than the edge on both sides and at
/// least a sleeper long, rail top being the default track height above them. A track bed wide enough for several
/// tracks gets them the usual distance apart. Dimensions and text are left out. The profile's origin is the middle of
/// the plate at rail top, as the model has it.
/// </summary>
public static class EndProfileDxfImporter
{
    /// <summary>
    /// Imports the end profile drawn in the DXF file in <paramref name="dxf"/>, designating it <paramref name="designation"/>;
    /// in H0 unless <paramref name="options"/> say otherwise.
    /// </summary>
    public static EndProfileImportResult Import(Stream dxf, string designation, EndProfileImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(dxf);
        return Read(() => DxfReader.Read(dxf), designation, options);
    }

    /// <summary>
    /// Imports the end profile drawn in <paramref name="dxfText"/>, the text of a DXF file, designating it
    /// <paramref name="designation"/>; in H0 unless <paramref name="options"/> say otherwise.
    /// </summary>
    public static EndProfileImportResult Import(string dxfText, string designation, EndProfileImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(dxfText);
        return Read(() => DxfReader.Parse(dxfText), designation, options);
    }

    private static EndProfileImportResult Read(Func<CadDrawing> read, string designation, EndProfileImportOptions? options)
    {
        CadDrawing drawing;
        try
        {
            drawing = read();
        }
        catch (InvalidDataException ex)
        {
            return new() { Findings = [new(ImportFindingCode.UnreadableFile, ex.Message)] };
        }
        return Import(drawing, designation, options);
    }

    /// <summary>Imports the end profile drawn in <paramref name="drawing"/>, designating it <paramref name="designation"/>.</summary>
    internal static EndProfileImportResult Import(CadDrawing drawing, string designation, EndProfileImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentException.ThrowIfNullOrWhiteSpace(designation);
        options ??= EndProfileImportOptions.Default;
        var findings = DrawingFindings.Of(drawing);

        var (loops, _) = ShapeLoops.Find(drawing.Shapes);
        var plate = loops.OrderByDescending(l => l.Area).Select(l => (Loop: l, Found: PlateOf(l))).FirstOrDefault(p => p.Found is not null);
        if (plate.Found is not { } found)
        {
            findings.Add(new(ImportFindingCode.NoEndPlate, "No closed outline of an end plate, with a straight bottom, was found."));
            return new() { Findings = findings };
        }
        var shape = found.Shape;
        var outline = plate.Loop.Polygon;
        var others = loops.Where(l => !ReferenceEquals(l, plate.Loop)).ToList();
        var circles = drawing.Shapes.Where(s => s.IsCircle).Select(s => (ArcSegment)s.Geometry).Where(c => outline.Contains(c.Center)).ToList();
        var holes = circles.Where(IsScrewHole).DistinctBy(c => (Round(c.Center.X), Round(c.Center.Y))).ToList();
        var openings = others.Count(l => outline.Contains(l.Polygon.Centroid)) + circles.Count(c => !IsScrewHole(c)) + (found.HasRecessInBottom ? 1 : 0);

        var tracks = DrawnTracks(others.Where(l => !outline.Contains(l.Polygon.Centroid)).ToList(), shape, options);
        if (tracks.Count == 0)
        {
            tracks = BedTracks(shape, options, findings);
            if (tracks.Count > 0)
                findings.Add(new(ImportFindingCode.RailTopAssumed, string.Create(CultureInfo.InvariantCulture, $"The rails aren't drawn: rail top is taken to be {TrackCrossSection.DefaultHeight:0.#} mm above the track bed.")));
        }
        if (tracks.Count == 0)
        {
            findings.Add(new(ImportFindingCode.NoTrackBed, "No tracks were found: neither rails drawn above the plate nor a raised track bed."));
            return new() { Findings = findings };
        }
        if (openings > 0)
            findings.Add(new(ImportFindingCode.OpeningsIgnored, string.Create(CultureInfo.InvariantCulture, $"{openings} openings in the plate that aren't screw holes, such as for cables, were left out.")) { Count = openings });

        var profile = Profile(designation, options, shape, tracks, holes);
        foreach (var problem in EndProfileValidation.Validate(profile))
            findings.Add(new(ImportFindingCode.EndProfileProblem, string.Create(CultureInfo.InvariantCulture, $"{problem.Code}: {problem.First + 1} and {problem.Second + 1}.")));
        return new() { EndProfile = profile, Findings = findings };
    }

    private static bool IsScrewHole(ArcSegment circle) => 2 * circle.Radius <= ImportTolerances.MaxScrewHoleDiameter + Tolerance.Length;

    /// <summary>The end profile of what was found, moved so its origin is the middle of the plate at rail top.</summary>
    private static EndProfile Profile(string designation, EndProfileImportOptions options, PlateShape shape, List<FoundTrack> tracks, List<ArcSegment> holes)
    {
        var railTop = tracks.Max(t => t.RailTop);
        var origin = new Vector(Round((shape.Left + shape.Right) / 2), railTop);
        var heights = tracks.Select(t => Round(railTop - t.Bed)).ToList();
        var sameHeight = heights.All(h => Math.Abs(h - heights[0]) <= Tolerance.Length);
        var moved = Cleaned(shape.Moved(-origin) ?? shape);
        return new EndProfile
        {
            Id = Guid.NewGuid(),
            Designation = designation.Trim(),
            Scale = options.Scale,
            Plate = moved,
            Outline = moved.Outline(),
            GroundLine = moved.GroundLine(),
            TrackHeight = sameHeight && !IsDefaultHeight(heights[0]) ? heights[0] : null,
            Tracks = [.. tracks.Select((t, i) => new EndProfileTrack
            {
                Offset = Round(t.Centre - origin.X),
                Gauges = [t.Gauge],
                Height = sameHeight || IsDefaultHeight(heights[i]) ? null : heights[i],
            })],
            ScrewHoles = [.. holes
                .Select(c => new ScrewHole(new Point(Round(c.Center.X - origin.X), Round(c.Center.Y - origin.Y)), Round(2 * c.Radius)))
                .OrderBy(h => h.Center.X).ThenByDescending(h => h.Center.Y)],
        };
    }

    /// <summary>A track found in the drawing, in its coordinates: centre, gauge, rail top and the track bed it stands on.</summary>
    private sealed record FoundTrack(double Centre, double Gauge, double RailTop, double Bed);

    /// <summary>The plate an outline gives, and whether a recess in its bottom, such as a cable passage, was left out.</summary>
    private sealed record FoundPlate(PlateShape Shape, bool HasRecessInBottom);

    /// <summary>
    /// The plate whose outline <paramref name="loop"/> is: its lowest corners on the left and on the right are the
    /// bottom corners, and the way between them over the top, without the sides, is the upper edge from left to right.
    /// The way between them below is the bottom, straight in the model: a recess in it is left out. Null when the loop
    /// doesn't have two bottom corners or isn't a valid plate.
    /// </summary>
    private static FoundPlate? PlateOf(ShapeLoop loop)
    {
        var segments = loop.Segments;
        var bottom = loop.Bounds.Min.Y;
        bool AtBottom(Segment s) => s is LineSegment && Math.Abs(s.Start.Y - bottom) <= ImportTolerances.Snap && Math.Abs(s.End.Y - bottom) <= ImportTolerances.Snap;
        static bool IsVertical(Segment s) => s is LineSegment && Math.Abs(s.End.X - s.Start.X) <= ImportTolerances.Snap;

        var corners = Enumerable.Range(0, segments.Count).Where(i => Math.Abs(segments[i].Start.Y - bottom) <= ImportTolerances.Snap).ToList();
        if (corners.Count < 2) return null;
        var left = corners.MinBy(i => segments[i].Start.X);
        var right = corners.MaxBy(i => segments[i].Start.X);
        if (segments[right].Start.X - segments[left].Start.X < ImportTolerances.Snap) return null;
        var (one, other) = (Between(segments, left, right), Between(segments, right, left));
        var (upper, lower) = Top(one) >= Top(other) ? (one, other) : (other, one);
        var edge = upper[0].Start.X <= upper[^1].End.X ? upper : [.. upper.AsEnumerable().Reverse().Select(s => s.Reversed())];
        // Without the sides, which only join the bottom corners to the upper edge.
        while (edge.Count > 1 && (IsVertical(edge[0]) || AtBottom(edge[0]))) edge.RemoveAt(0);
        while (edge.Count > 1 && (IsVertical(edge[^1]) || AtBottom(edge[^1]))) edge.RemoveAt(edge.Count - 1);
        var shape = PlateShape.TryCreate(edge[0].Start, edge.Select(s => s is ArcSegment arc ? PlateSegment.Arc(arc.Center, arc.End) : PlateSegment.Line(s.End)), bottom);
        return shape is null ? null : new FoundPlate(shape, !lower.All(AtBottom));

        static double Top(List<Segment> path) => path.Max(s => s.Bounds.Max.Y);
    }

    /// <summary>The segments of a loop from the one at <paramref name="from"/> up to the one before <paramref name="to"/>, going round.</summary>
    private static List<Segment> Between(IReadOnlyList<Segment> segments, int from, int to)
    {
        var path = new List<Segment>();
        for (var i = from; i != to; i = (i + 1) % segments.Count) path.Add(segments[i]);
        return path;
    }

    /// <summary>
    /// Tracks from rails drawn above the plate: closed shapes no wider than <see cref="ImportTolerances.MaxRailWidthPerGauge"/>
    /// of the gauge, paired from left to right when they are about a gauge apart. A track stands on the sleeper drawn under
    /// it, or else on the plate.
    /// </summary>
    private static List<FoundTrack> DrawnTracks(List<ShapeLoop> above, PlateShape plate, EndProfileImportOptions options)
    {
        var rails = above.Select(l => l.Bounds).Where(b => b.Width > Tolerance.Length && b.Width <= ImportTolerances.MaxRailWidthPerGauge * options.Gauge).OrderBy(b => b.Center.X).ToList();
        var sleepers = above.Select(l => l.Bounds).Where(b => b.Width >= options.Gauge).ToList();
        var tracks = new List<FoundTrack>();
        for (var i = 0; i + 1 < rails.Count; i++)
        {
            var (left, right) = (rails[i], rails[i + 1]);
            var gauge = right.Center.X - left.Center.X;
            if (Math.Abs(gauge - options.Gauge) > ImportTolerances.RailPairGauge * options.Gauge) continue;
            var centre = (left.Center.X + right.Center.X) / 2;
            var railTop = Round(Math.Max(left.Max.Y, right.Max.Y));
            var bed = sleepers.Where(s => s.Min.X <= centre && s.Max.X >= centre && s.Max.Y <= railTop).Select(s => (double?)s.Min.Y).Max()
                ?? plate.EdgeHeightAt(centre) ?? railTop - TrackCrossSection.DefaultHeight;
            tracks.Add(new(centre, Round(gauge), railTop, bed));
            i++;
        }
        return tracks;
    }

    /// <summary>
    /// Tracks on the track beds of the plate: level stretches of its upper edge with lower edge on both sides, at least
    /// <see cref="EndProfileImportOptions.MinTrackBedWidth"/> wide. A wider bed gets as many tracks as fit
    /// <see cref="EndProfileImportOptions.TrackSpacing"/> apart, centred on it.
    /// </summary>
    private static List<FoundTrack> BedTracks(PlateShape plate, EndProfileImportOptions options, List<ImportFinding> findings)
    {
        var points = plate.UpperEdge;
        bool IsLevelLine(int segment) =>
            plate.Segments[segment].Kind == PlateSegmentKind.Line && Math.Abs(points[segment].Y - points[segment + 1].Y) <= ImportTolerances.Snap;

        var tracks = new List<FoundTrack>();
        for (var first = 0; first < plate.Segments.Count; first++)
        {
            if (!IsLevelLine(first)) continue;
            var last = first;
            while (last + 1 < plate.Segments.Count && IsLevelLine(last + 1) && Math.Abs(points[last + 2].Y - points[first].Y) <= ImportTolerances.Snap) last++;
            var (from, to, y) = (points[first], points[last + 1], points[first].Y);
            var isRaised = first > 0 && last + 2 < points.Count && points[first - 1].Y < y - ImportTolerances.Snap && points[last + 2].Y < y - ImportTolerances.Snap;
            var width = to.X - from.X;
            if (isRaised && width >= options.MinTrackBedWidth - ImportTolerances.Snap)
            {
                var count = 1 + (int)Math.Floor((width - options.MinTrackBedWidth) / options.TrackSpacing + Tolerance.Length);
                var middle = (from.X + to.X) / 2;
                tracks.AddRange(EndProfileTemplate.CentredOffsets(count, options.TrackSpacing).Select(o => new FoundTrack(middle + o, options.Gauge, y + TrackCrossSection.DefaultHeight, y)));
                if (count > 1)
                    findings.Add(new(ImportFindingCode.TrackSpacingAssumed, string.Create(CultureInfo.InvariantCulture, $"A track bed {width:0.#} mm wide holds {count} tracks, placed {options.TrackSpacing:0.#} mm apart.")) { Count = count });
            }
            first = last;
        }
        return tracks;
    }

    /// <summary>The plate with its corners and arc centres rounded to <see cref="ImportTolerances.PlateRounding"/>.</summary>
    private static PlateShape Cleaned(PlateShape plate)
    {
        static Point Clean(Point p) => new(Round(p.X, ImportTolerances.PlateRounding), Round(p.Y, ImportTolerances.PlateRounding));
        var segments = plate.Segments.Select(s => s.Kind switch
        {
            PlateSegmentKind.Line when s.End is { } end => PlateSegment.Line(Clean(end)),
            PlateSegmentKind.Arc when s.Center is { } center && s.End is { } end => PlateSegment.Arc(Clean(center), Clean(end)),
            _ => s,
        });
        return PlateShape.TryCreate(Clean(plate.Start), segments, Round(plate.Bottom, ImportTolerances.PlateRounding)) ?? plate;
    }

    private static bool IsDefaultHeight(double height) => Math.Abs(height - TrackCrossSection.DefaultHeight) <= ImportTolerances.EndProfileRounding / 2;

    /// <summary>The value rounded to <see cref="ImportTolerances.EndProfileRounding"/>.</summary>
    private static double Round(double value) => Round(value, ImportTolerances.EndProfileRounding);

    /// <summary>The value rounded to <paramref name="step"/>, as a whole number of steps divided, so 16.5 stays 16.5; never −0.</summary>
    private static double Round(double value, double step)
    {
        var steps = Math.Round(1 / step);
        var rounded = Math.Round(value * steps) / steps;
        return rounded == 0 ? 0 : rounded;
    }
}
