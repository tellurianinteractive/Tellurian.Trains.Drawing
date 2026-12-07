using System.Globalization;
using Tellurian.Trains.Drawing.Import.Dxf;
using Tellurian.Trains.Drawing.Import.Recognition;
using Tellurian.Trains.Drawing.Import.Topology;

namespace Tellurian.Trains.Drawing.Import;

/// <summary>
/// Makes a module drawing from a CAD drawing of a module: its outline, section dividers, work areas and tracks, all drawn
/// as lines (<see cref="ModuleRecognizer"/>). The module gets an end plate on each straight stretch of its outline where
/// tracks reach the edge, without end profiles: the user gives them, from the end profiles that fit the tracks there.
/// Tracks are straight lines as drawn, turnouts too; a track that ends before the edge ends at a buffer stop. The module
/// lies as drawn, with its origin at the middle of its leftmost end plate.
/// </summary>
public static class ModuleImporter
{
    /// <summary>
    /// Imports the module drawn in the DXF file in <paramref name="dxf"/>, naming it <paramref name="name"/>; in H0 unless
    /// <paramref name="options"/> give another scale.
    /// </summary>
    public static ModuleImportResult Import(Stream dxf, string name, ImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(dxf);
        return Read(() => DxfReader.Read(dxf), name, options ?? ImportOptions.Default);
    }

    /// <summary>
    /// Imports the module drawn in <paramref name="dxfText"/>, the text of a DXF file, naming it <paramref name="name"/>; in
    /// H0 unless <paramref name="options"/> give another scale.
    /// </summary>
    public static ModuleImportResult Import(string dxfText, string name, ImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(dxfText);
        return Read(() => DxfReader.Parse(dxfText), name, options ?? ImportOptions.Default);
    }

    private static ModuleImportResult Read(Func<CadDrawing> read, string name, ImportOptions options)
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
        return Import(drawing, name, options);
    }

    /// <summary>Imports the module drawn in <paramref name="drawing"/>, naming it <paramref name="name"/>; in H0 unless <paramref name="options"/> give another scale.</summary>
    internal static ModuleImportResult Import(CadDrawing drawing, string name, ImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        options ??= ImportOptions.Default;
        var findings = new List<ImportFinding>();
        if (!drawing.HasUnits) findings.Add(new(ImportFindingCode.UnitsAssumed, "The file doesn't state its units; they are taken to be millimetres."));
        if (drawing.IgnoredEntities.Count > 0)
        {
            var ignored = string.Join(", ", drawing.IgnoredEntities.OrderBy(i => i.Key, StringComparer.Ordinal).Select(i => string.Create(CultureInfo.InvariantCulture, $"{i.Value} {i.Key}")));
            findings.Add(new(ImportFindingCode.EntitiesIgnored, $"Left out: {ignored}.") { Count = drawing.IgnoredEntities.Values.Sum() });
        }

        // Turntables first, before text removal takes their circles for letters.
        var (found, lines) = TurntableFinder.Find(LineNetwork.Build(drawing.Lines.Select(l => (l.Start, l.End))), options);
        var cleaned = TextRemoval.Clean(lines);
        if (ModuleRecognizer.Recognize(cleaned.Network, findings, found) is not { } recognized) return new() { Findings = findings };
        var outlinePolygon = new Polyline([.. recognized.Outline], isClosed: true);
        var turntables = found.Where(t => outlinePolygon.Contains(t.Center)).ToList();

        var plates = Plates(recognized);
        if (plates.Count == 0)
        {
            findings.Add(new(ImportFindingCode.NoTrackAtEdge, "No track reaches the edge of the module, so it has no end plate."));
            return new() { Findings = findings };
        }
        // The origin is at the middle of the leftmost end plate.
        var origin = plates.Select(p => p.Pose.Position).OrderBy(p => p.X).ThenBy(p => p.Y).First().AsVector;
        Point Moved(Point point) => point - origin;

        var moduleDrawing = new ModuleDrawing
        {
            EndPlates = [.. plates.Select((p, i) => new ModuleEndPlate { Id = i + 1, Pose = p.Pose with { Position = Moved(p.Pose.Position) }, Width = p.Width })],
            Sides = Sides(recognized.Outline, plates, Moved),
            TrackElements = WithTurntables(Tracks(recognized, turntables, Moved), turntables, Moved),
            OperatorSpaces = [.. recognized.WorkAreas.Select(area => new OperatorSpace { Area = PathDrawing.Polyline(area.Select(Moved), isClosed: true) })],
        };
        moduleDrawing.NumberTrackElements();
        moduleDrawing = WithSections(moduleDrawing, recognized.Dividers.Select(d => d.Select(Moved).ToList()), findings);

        if (cleaned.RemovedShapes > 0)
            findings.Add(new(ImportFindingCode.ShapesRemoved, string.Create(CultureInfo.InvariantCulture, $"{cleaned.RemovedShapes} closed shapes, such as letters of text, were left out.")) { Count = cleaned.RemovedShapes });
        if (cleaned.Joins > 0)
            findings.Add(new(ImportFindingCode.TracksJoinedAcrossText, string.Create(CultureInfo.InvariantCulture, $"Tracks hidden behind text were joined again in {cleaned.Joins} places.")) { Count = cleaned.Joins });
        foreach (var turntable in turntables)
            findings.Add(new(ImportFindingCode.TurntableDrawn, string.Create(CultureInfo.InvariantCulture, $"A circle {turntable.Diameter:0} mm across is drawn as a turntable.")) { At = Moved(turntable.Center) });
        foreach (var centre in cleaned.Turntables)
            findings.Add(new(ImportFindingCode.PossibleTurntable, "A circle with a track through it was left out: it may be a turntable, which is drawn by hand.") { At = Moved(centre) });

        var module = new Module { Id = Guid.NewGuid(), Name = name, Drawing = moduleDrawing };
        return new() { Module = module, Findings = findings };
    }

    /// <summary>
    /// The end plates: one on each straight stretch of the outline where tracks end, as long as the stretch, or reaching
    /// <see cref="ImportTolerances.PlateMargin"/> beyond the outermost tracks on a stretch longer than
    /// <see cref="ImportTolerances.MaxPlateWidth"/>; in counter-clockwise order round the outline.
    /// </summary>
    private static List<Plate> Plates(RecognizedModule module)
    {
        var outline = module.Outline;
        var ends = module.Tracks.SelectMany(t => new[] { t.Start, t.End })
            .Select(p => NetworkAnalysis.ToEdge(outline, p))
            .Where(x => x.Distance <= ImportTolerances.Snap)
            .GroupBy(x => x.Edge)
            .OrderBy(g => g.Key);
        var plates = new List<Plate>();
        foreach (var stretch in ends)
        {
            var (a, b) = (outline[stretch.Key], outline[(stretch.Key + 1) % outline.Count]);
            var length = a.DistanceTo(b);
            var direction = (b - a).Normalized;
            var (from, to) = (0.0, length);
            if (length > ImportTolerances.MaxPlateWidth)
            {
                var along = stretch.Select(x => (x.Nearest - a).Dot(direction)).ToList();
                (from, to) = (Math.Max(0, along.Min() - ImportTolerances.PlateMargin), Math.Min(length, along.Max() + ImportTolerances.PlateMargin));
            }
            plates.Add(new Plate(stretch.Key, from, to, a, direction));
        }
        // Plates meeting in a corner keep apart, so that there is a side between them.
        for (var i = 0; i < plates.Count; i++)
        {
            var (plate, next) = (plates[i], plates[(i + 1) % plates.Count]);
            if (plates.Count == 1 || next.Stretch != (plate.Stretch + 1) % outline.Count) continue;
            var length = outline[plate.Stretch].DistanceTo(outline[(plate.Stretch + 1) % outline.Count]);
            if (plate.To >= length - Tolerance.Length && next.From <= Tolerance.Length) plates[(i + 1) % plates.Count] = next with { From = ImportTolerances.PlateCornerGap };
        }
        return plates;
    }

    /// <summary>
    /// The sides: from each plate's right corner, the end of the plate walking counter-clockwise, round the outline to the
    /// next plate's left corner.
    /// </summary>
    private static List<ModuleSide> Sides(IReadOnlyList<Point> outline, List<Plate> plates, Func<Point, Point> moved)
    {
        var sides = new List<ModuleSide>();
        for (var i = 0; i < plates.Count; i++)
        {
            var (plate, next) = (plates[i], plates[(i + 1) % plates.Count]);
            var points = new List<Point> { plate.RightCorner };
            // The corners of the outline from the end of the plate's stretch to the start of the next plate's stretch.
            var corner = (plate.Stretch + 1) % outline.Count;
            var steps = (next.Stretch - plate.Stretch + outline.Count) % outline.Count;
            if (steps == 0 && plates.Count == 1) steps = outline.Count;
            for (var k = 0; k < steps; k++) points.Add(outline[(corner + k) % outline.Count]);
            points.Add(next.LeftCorner);
            var distinct = points.Where((p, k) => k == 0 || p.DistanceTo(points[k - 1]) > Tolerance.Length).Select(moved).ToList();
            sides.Add(new ModuleSide
            {
                FromPlate = i + 1,
                ToPlate = (i + 1) % plates.Count + 1,
                Mode = SideMode.Custom,
                Path = PathDrawing.Polyline(distinct),
            });
        }
        return sides;
    }

    /// <summary>
    /// The tracks as the editor draws them (<c>ModuleTrackPlan</c>): each a polyline that goes on through the points where
    /// it continues within <see cref="ImportTolerances.BranchAngle"/>, the straightest way: through a crossing, along the
    /// main track of a turnout, round the bends of a curve. A turnout's branch ends on the track it leaves. A buffer stop
    /// is where a track ends inside the module, but not on a turntable's rim.
    /// </summary>
    private static List<TrackElement> Tracks(RecognizedModule module, List<FoundTurntable> turntables, Func<Point, Point> moved)
    {
        var network = LineNetwork.Build(module.Tracks);
        var partners = NetworkAnalysis.Partners(network, _ => true, ImportTolerances.BranchAngle);
        var elements = new List<TrackElement>();
        var done = new bool[network.Edges.Count];
        for (var edge = 0; edge < network.Edges.Count; edge++)
        {
            if (done[edge]) continue;
            done[edge] = true;
            // Walk both ways from the line, each way into the line its end continues into, until the track ends.
            List<int> Onward(int end)
            {
                var nodes = new List<int>();
                while (partners[end] >= 0 && !done[LineNetwork.EdgeOf(partners[end])])
                {
                    var next = partners[end];
                    done[LineNetwork.EdgeOf(next)] = true;
                    nodes.Add(network.OtherNodeOf(next));
                    end = next ^ 1;
                }
                return nodes;
            }
            var backward = Onward(2 * edge);
            var forward = Onward(2 * edge + 1);
            backward.Reverse();
            IEnumerable<int> nodes = [.. backward, network.Edges[edge].A, network.Edges[edge].B, .. forward];
            var points = WithoutStraightPoints([.. nodes.Select(n => network.Nodes[n])]);
            elements.Add(new FlexTrack { Path = PathDrawing.Polyline(points.Select(moved)) });
        }
        for (var node = 0; node < network.Nodes.Count; node++)
        {
            var ends = network.EndsAt(node);
            if (ends.Count != 1) continue;
            var point = network.Nodes[node];
            if (NetworkAnalysis.ToEdge(module.Outline, point).Distance <= ImportTolerances.Snap) continue;
            if (turntables.Exists(t => t.IsOnRim(point, ImportTolerances.EdgeDistance))) continue;
            elements.Add(new BufferStop { Pose = new Pose(moved(point), network.Direction(ends[0])) });
        }
        return elements;
    }

    /// <summary>
    /// The tracks with the turntables, each with its <see cref="Turntable.TrackAngles"/>: the directions of the tracks that
    /// end on its rim, as the turntable is built (<see cref="TurntableAngles"/>), with those tracks' ends moved there.
    /// </summary>
    private static List<TrackElement> WithTurntables(List<TrackElement> tracks, List<FoundTurntable> turntables, Func<Point, Point> moved)
    {
        foreach (var found in turntables)
        {
            var turntable = new Turntable { Center = moved(found.Center), Diameter = found.Diameter };
            var ends = tracks.OfType<FlexTrack>()
                .SelectMany(t => new[] { (Track: t, Point: t.Path.ToPath().Start, IsStart: true), (Track: t, Point: t.Path.ToPath().End, IsStart: false) })
                .Where(e => turntable.IsOnRim(e.Point, ImportTolerances.EdgeDistance))
                .ToList();
            var angles = TurntableAngles.Snapped([.. ends.Select(e => (turntable.AngleOf(e.Point), turntable.AngleOf(Next(e.Track, e.IsStart))))]);
            for (var i = 0; i < ends.Count; i++)
            {
                var points = PathPoints(ends[i].Track);
                points[ends[i].IsStart ? 0 : points.Count - 1] = turntable.RimPoint(angles[i]);
                ends[i].Track.Path = PathDrawing.Polyline(points);
            }
            if (angles.Count > 0) turntable.TrackAngles = [.. angles.Distinct().Order()];
            tracks.Add(turntable);
        }
        return tracks;
    }

    /// <summary>The point of the track next to its start, or to its end: where its last stretch comes from.</summary>
    private static Point Next(FlexTrack track, bool isStart)
    {
        var points = PathPoints(track);
        return isStart ? points[1] : points[^2];
    }

    private static List<Point> PathPoints(FlexTrack track)
    {
        var segments = track.Path.ToPath().Segments;
        return [segments[0].Start, .. segments.Select(s => s.End)];
    }

    /// <summary>
    /// The points of a track without those where it goes straight on, within <see cref="ImportTolerances.StraightAngle"/>,
    /// as where the drawing's lines were cut at a crossing or a divider: only the corners remain to be edited. A track
    /// branching off ends on the line, between its points.
    /// </summary>
    private static List<Point> WithoutStraightPoints(List<Point> points)
    {
        for (var i = points.Count - 2; i > 0; i--)
            if (180 - LineNetwork.Between((points[i - 1] - points[i]).Direction, (points[i + 1] - points[i]).Direction) <= ImportTolerances.StraightAngle) points.RemoveAt(i);
        return points;
    }

    /// <summary>
    /// The drawing with its sections cut by the dividers; a divider that can't cut the module, e.g. because it doesn't
    /// reach the edge at both ends, is left out.
    /// </summary>
    private static ModuleDrawing WithSections(ModuleDrawing drawing, IEnumerable<List<Point>> dividers, List<ImportFinding> findings)
    {
        if (ModuleGeometry.Outline(drawing, _ => null) is not { } outline) return drawing;
        var joints = new List<InternalJoint>();
        var cut = ModuleSections.WithJoints(drawing, outline, joints) ?? drawing;
        foreach (var divider in dividers)
        {
            var joint = new InternalJoint
            {
                FirstSection = "",
                SecondSection = "",
                Start = divider[0],
                End = divider[^1],
                Bends = divider.Count > 2 ? divider[1..^1] : null,
            };
            if (ModuleSections.WithJoints(drawing, outline, [.. joints, joint]) is { } withJoint)
            {
                joints.Add(joint);
                cut = withJoint;
                continue;
            }
            findings.Add(new(ImportFindingCode.DividerIgnored, "A section divider couldn't be used: it doesn't divide the module from edge to edge.") { At = Point.Lerp(divider[0], divider[^1], 0.5) });
        }
        return cut;
    }

    /// <summary>An end plate on stretch <see cref="Stretch"/> of the outline, from <see cref="From"/> to <see cref="To"/> mm along it.</summary>
    private sealed record Plate(int Stretch, double From, double To, Point StretchStart, Vector Direction)
    {
        public double Width => To - From;

        /// <summary>The corner first met walking counter-clockwise: the left one, seen from outside.</summary>
        public Point LeftCorner => StretchStart + Direction * From;

        /// <summary>The corner last met walking counter-clockwise: the right one, seen from outside.</summary>
        public Point RightCorner => StretchStart + Direction * To;

        /// <summary>The middle of the plate, heading out of the module: to the right walking counter-clockwise.</summary>
        public Pose Pose => new(Point.Lerp(LeftCorner, RightCorner, 0.5), (-Direction.LeftNormal).Direction);
    }
}
