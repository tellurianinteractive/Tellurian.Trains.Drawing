using Tellurian.Trains.Drawing.Import.Topology;

namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>
/// Recognises a module in the lines of a drawing without text (<see cref="TextRemoval"/>):
/// <list type="number">
/// <item>The <b>box</b> is the outer edge of the drawing: the module with its work areas. Everything outside it, such as
/// measures, is left out.</item>
/// <item><b>Tracks</b> are known by ending inside the box, where they have buffer stops, or by branching at a small angle,
/// as in turnouts, and they go on through points where they continue within <see cref="ImportTolerances.BranchAngle"/>.</item>
/// <item>Of the other lines inside the box, a line that tracks pass through is a <b>section divider</b>. Two lines that
/// cross with no track known on either are a track and a divider: the divider is the shorter, since it goes across the
/// module. A line that crosses nothing is a track when both its ends are where tracks end on the box, and otherwise
/// <b>divides off a work area</b>.</item>
/// <item>The box divided by those lines gives the <b>module</b>, the part with the tracks, and the <b>work areas</b>,
/// the parts without.</item>
/// </list>
/// </summary>
internal static class ModuleRecognizer
{
    private const int ClassificationRounds = 8;

    /// <summary>
    /// The module in <paramref name="network"/>, with the <paramref name="turntables"/> found in it before; null when there
    /// is none, with the reason among <paramref name="findings"/>.
    /// </summary>
    public static RecognizedModule? Recognize(LineNetwork network, List<ImportFinding> findings, IReadOnlyList<FoundTurntable>? turntables = null)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(findings);
        if (Box(network) is not { } boxNodes)
        {
            findings.Add(new(ImportFindingCode.NoOutline, "No closed outline of a module was found."));
            return null;
        }
        var box = boxNodes.Select(n => network.Nodes[n]).ToList();
        var boxPolygon = new Polyline(box, isClosed: true);
        var onBox = boxNodes.ToHashSet();
        var boxEdges = BoxEdges(network, boxNodes);
        var interior = Enumerable.Range(0, network.Edges.Count).Where(e => !boxEdges.Contains(e) && boxPolygon.Contains(network.Middle(e))).ToHashSet();
        var partners = NetworkAnalysis.Partners(network, e => interior.Contains(e));

        var isTrack = new bool[network.Edges.Count];
        Spread(network, Seeds(network, interior, boxEdges, onBox, partners), interior, onBox, isTrack, partners);
        var lines = Classify(network, interior, boxEdges, onBox, box, isTrack, partners);
        var rimDividers = RimDividers(network, onBox, box, isTrack, turntables ?? []);

        // The box cut by the dividers and the edges of work areas: the parts with tracks are the module's sections, the
        // parts without are work areas.
        var cuts = lines.SelectMany(l => l.Edges).ToHashSet();
        var trackMiddles = Enumerable.Range(0, network.Edges.Count).Where(e => isTrack[e]).Select(network.Middle).ToList();
        var parts = NetworkAnalysis.Faces(network, e => boxEdges.Contains(e) || cuts.Contains(e))
            .Where(face => face.Count >= 3 && NetworkAnalysis.SignedArea([.. face.Select(n => network.Nodes[n])]) > 0)
            .Select(face => (Face: face, HasTracks: trackMiddles.Exists(new Polyline([.. face.Select(n => network.Nodes[n])], isClosed: true).Contains)))
            .ToList();
        var sections = parts.Where(p => p.HasTracks).Select(p => p.Face).ToList();
        if (sections.Count == 0)
        {
            findings.Add(new(ImportFindingCode.NoTracks, "No tracks were found inside the outline."));
            return null;
        }
        var (outlineNodes, outlineCount) = Outline(network, sections);
        if (outlineCount > 1)
            findings.Add(new(ImportFindingCode.SeveralModules, "There are tracks in more than one part of the drawing; only the part with the most tracks is imported."));

        var outline = NetworkAnalysis.WithoutStraightCorners([.. outlineNodes.Select(n => network.Nodes[n])]);
        var outlinePolygon = new Polyline(outline, isClosed: true);
        var tracks = Enumerable.Range(0, network.Edges.Count).Where(e => isTrack[e] && outlinePolygon.Contains(network.Middle(e))).ToList();
        return new RecognizedModule(
            outline,
            [.. parts.Where(p => !p.HasTracks).Select(p => NetworkAnalysis.WithoutStraightCorners([.. p.Face.Select(n => network.Nodes[n])])).Where(IsWide)],
            [.. Joints(network, sections), .. rimDividers],
            TrackLines(network, tracks, outline));
    }

    /// <summary>Whether a part is at least <see cref="ImportTolerances.MinWorkAreaWidth"/> wide on average: twice its area by its perimeter.</summary>
    private static bool IsWide(List<Point> polygon) =>
        2 * Math.Abs(NetworkAnalysis.SignedArea(polygon)) / new Polyline(polygon, isClosed: true).Length >= ImportTolerances.MinWorkAreaWidth;

    /// <summary>
    /// The outline of the sections together: the largest loop of their edges that only one of them has, and how many such
    /// loops there are, more than one when the sections aren't all joined.
    /// </summary>
    private static (List<int> Nodes, int Count) Outline(LineNetwork network, List<List<int>> sections)
    {
        var edges = Steps(sections).ToList();
        var all = edges.ToHashSet();
        var next = edges.Where(s => !all.Contains((s.To, s.From))).GroupBy(s => s.From).ToDictionary(g => g.Key, g => new Queue<int>(g.Select(s => s.To)));
        var loops = new List<List<int>>();
        foreach (var start in next.Keys.ToList())
        {
            while (next[start].Count > 0)
            {
                var loop = new List<int> { start };
                var at = next[start].Dequeue();
                while (at != start && next.TryGetValue(at, out var onward) && onward.Count > 0)
                {
                    loop.Add(at);
                    at = onward.Dequeue();
                }
                if (at == start && loop.Count >= 3) loops.Add(loop);
            }
        }
        var areas = loops.Select(l => (Loop: l, Area: NetworkAnalysis.SignedArea([.. l.Select(n => network.Nodes[n])]))).Where(x => x.Area > 0).ToList();
        return (areas.MaxBy(x => x.Area).Loop, areas.Count);
    }

    /// <summary>The section dividers: the runs of edges that two sections share, each from the outline to the outline.</summary>
    private static List<IReadOnlyList<Point>> Joints(LineNetwork network, List<List<int>> sections)
    {
        var steps = Steps(sections).ToHashSet();
        var shared = steps.Where(s => s.From < s.To && steps.Contains((s.To, s.From))).ToList();
        var index = Enumerable.Range(0, network.Edges.Count).ToDictionary(e => (Math.Min(network.Edges[e].A, network.Edges[e].B), Math.Max(network.Edges[e].A, network.Edges[e].B)));
        var edges = shared.Select(s => index[(s.From, s.To)]).ToList();
        var groups = new DisjointSet(network.Nodes.Count);
        foreach (var edge in edges) groups.Join(network.Edges[edge].A, network.Edges[edge].B);
        return [.. edges.GroupBy(e => groups.Find(network.Edges[e].A)).Select(g => Path(network, [.. g])).OfType<List<Point>>()];
    }

    /// <summary>The edges of the faces, each in the direction it is walked.</summary>
    private static IEnumerable<(int From, int To)> Steps(List<List<int>> faces) =>
        faces.SelectMany(face => face.Select((node, i) => (node, face[(i + 1) % face.Count])));

    /// <summary>The nodes of the box: the largest simple loop round the outside of the drawing; null when there is none.</summary>
    private static List<int>? Box(LineNetwork network)
    {
        var outsides = NetworkAnalysis.Faces(network, _ => true)
            .Where(face => face.Count >= 3)
            .Select(face => (Face: face, Area: NetworkAnalysis.SignedArea([.. face.Select(n => network.Nodes[n])])))
            .Where(x => x.Area < 0)
            .ToList();
        if (outsides.Count == 0) return null;
        var outside = outsides.MinBy(x => x.Area).Face;
        var loop = NetworkAnalysis.SimpleCycles(outside)
            .Select(cycle => (Cycle: cycle, Area: NetworkAnalysis.SignedArea([.. cycle.Select(n => network.Nodes[n])])))
            .Where(x => Math.Abs(x.Area) > 0)
            .OrderByDescending(x => Math.Abs(x.Area))
            .Select(x => x.Cycle)
            .FirstOrDefault();
        if (loop is null) return null;
        // The outside is walked clockwise; the box goes counter-clockwise.
        if (NetworkAnalysis.SignedArea([.. loop.Select(n => network.Nodes[n])]) < 0) loop.Reverse();
        return loop;
    }

    private static HashSet<int> BoxEdges(LineNetwork network, List<int> boxNodes)
    {
        var pairs = new HashSet<(int, int)>();
        for (var i = 0; i < boxNodes.Count; i++)
        {
            var (a, b) = (boxNodes[i], boxNodes[(i + 1) % boxNodes.Count]);
            pairs.Add((Math.Min(a, b), Math.Max(a, b)));
        }
        return [.. Enumerable.Range(0, network.Edges.Count).Where(e => pairs.Contains((Math.Min(network.Edges[e].A, network.Edges[e].B), Math.Max(network.Edges[e].A, network.Edges[e].B))))];
    }

    /// <summary>
    /// The lines known to be tracks: those that end inside the box, where no other line is, and those meeting in a point
    /// at less than <see cref="ImportTolerances.BranchAngle"/> where one of them ends, as a turnout's branch meets its straight
    /// track. Where lines cross at a small angle, both going on, they may be a track and the edge of a part of the module.
    /// </summary>
    private static List<int> Seeds(LineNetwork network, HashSet<int> interior, HashSet<int> boxEdges, HashSet<int> onBox, int[] partners)
    {
        var seeds = new List<int>();
        for (var node = 0; node < network.Nodes.Count; node++)
        {
            if (onBox.Contains(node)) continue;
            var ends = network.EndsAt(node).Where(e => interior.Contains(LineNetwork.EdgeOf(e))).ToList();
            var all = network.EndsAt(node).Count(e => interior.Contains(LineNetwork.EdgeOf(e)) || boxEdges.Contains(LineNetwork.EdgeOf(e)));
            if (ends.Count == 1 && all == 1) seeds.Add(LineNetwork.EdgeOf(ends[0]));
            if (ends.Count < 3) continue;
            for (var i = 0; i < ends.Count; i++)
            {
                for (var j = i + 1; j < ends.Count; j++)
                {
                    // Lines leaving in the same direction within the straight angle are one line drawn twice, not a branch.
                    var angle = LineNetwork.Between(network.Direction(ends[i]), network.Direction(ends[j]));
                    if (angle <= ImportTolerances.StraightAngle || angle >= ImportTolerances.BranchAngle) continue;
                    if (partners[ends[i]] >= 0 && partners[ends[j]] >= 0) continue;
                    seeds.Add(LineNetwork.EdgeOf(ends[i]));
                    seeds.Add(LineNetwork.EdgeOf(ends[j]));
                }
            }
        }
        return seeds;
    }

    /// <summary>
    /// Marks the tracks that <paramref name="seeds"/> go on into: through every point inside the box, into each line that
    /// continues it within <see cref="ImportTolerances.BranchAngle"/>.
    /// </summary>
    private static void Spread(LineNetwork network, IEnumerable<int> seeds, HashSet<int> interior, HashSet<int> onBox, bool[] isTrack, int[] partners)
    {
        var queue = new Queue<int>();
        foreach (var seed in seeds.Where(s => !isTrack[s]))
        {
            isTrack[seed] = true;
            queue.Enqueue(seed);
        }
        while (queue.Count > 0)
        {
            var edge = queue.Dequeue();
            foreach (var end in new[] { 2 * edge, 2 * edge + 1 })
            {
                var node = network.NodeOf(end);
                if (onBox.Contains(node)) continue;
                foreach (var next in Continuing(network, end, interior, partners))
                {
                    var nextEdge = LineNetwork.EdgeOf(next);
                    if (isTrack[nextEdge]) continue;
                    isTrack[nextEdge] = true;
                    queue.Enqueue(nextEdge);
                }
            }
        }
    }

    /// <summary>
    /// The ends at the node of <paramref name="end"/> that continue its line: the one it goes straight on into, when there
    /// is one, as where lines cross; else those within <see cref="ImportTolerances.BranchAngle"/>, as along a curve or from
    /// a turnout's branch into its track.
    /// </summary>
    private static IEnumerable<int> Continuing(LineNetwork network, int end, HashSet<int> lines, int[] partners)
    {
        if (partners[end] >= 0) return lines.Contains(LineNetwork.EdgeOf(partners[end])) ? [partners[end]] : [];
        var onward = network.Direction(end) + Angle.Half;
        return network.EndsAt(network.NodeOf(end)).Where(e => e != end && lines.Contains(LineNetwork.EdgeOf(e)) && LineNetwork.Between(network.Direction(e), onward) < ImportTolerances.BranchAngle);
    }

    /// <summary>The lines inside the box that aren't tracks, each with what it is; tracks found on the way are marked.</summary>
    private static List<Line> Classify(LineNetwork network, HashSet<int> interior, HashSet<int> boxEdges, HashSet<int> onBox, List<Point> box, bool[] isTrack, int[] partners)
    {
        var boxSides = NetworkAnalysis.WithoutStraightCorners(box);
        for (var round = 0; round < ClassificationRounds; round++)
        {
            var lines = Lines(network, interior, onBox, isTrack, partners);
            var crossed = Crossings(network, lines, onBox, isTrack, partners);
            var plain = crossed.Count == 0 ? PlainTracks(network, lines, onBox, isTrack, boxSides) : crossed;
            if (plain.Count == 0) plain = SlotSides(network, lines, boxEdges, isTrack);
            if (plain.Count == 0)
                return [.. lines.Select(l => l with { Kind = TouchesTrack(network, l, onBox, isTrack) ? LineKind.Divider : LineKind.WorkAreaEdge })];
            Spread(network, plain.SelectMany(l => l.Edges), interior, onBox, isTrack, partners);
        }
        return [.. Lines(network, interior, onBox, isTrack, partners).Select(l => l with { Kind = TouchesTrack(network, l, onBox, isTrack) ? LineKind.Divider : LineKind.WorkAreaEdge })];
    }

    /// <summary>
    /// The lines that aren't tracks, as the parts of them that continue each other within <see cref="ImportTolerances.BranchAngle"/>
    /// through points inside the box.
    /// </summary>
    private static List<Line> Lines(LineNetwork network, HashSet<int> interior, HashSet<int> onBox, bool[] isTrack, int[] partners)
    {
        var others = interior.Where(e => !isTrack[e]).ToHashSet();
        var groups = new DisjointSet(network.Edges.Count);
        foreach (var edge in others)
        {
            foreach (var end in new[] { 2 * edge, 2 * edge + 1 })
            {
                if (onBox.Contains(network.NodeOf(end))) continue;
                foreach (var next in Continuing(network, end, others, partners)) groups.Join(edge, LineNetwork.EdgeOf(next));
            }
        }
        return [.. others.GroupBy(groups.Find).Select(g => new Line([.. g], LineKind.Divider))];
    }

    private static bool TouchesTrack(LineNetwork network, Line line, HashSet<int> onBox, bool[] isTrack) =>
        line.Edges.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B })
            .Any(node => !onBox.Contains(node) && network.EndsAt(node).Any(end => isTrack[LineNetwork.EdgeOf(end)]));

    /// <summary>
    /// The lines that are tracks because of a line they cross: a line that a divider crosses is a track; and in a drawing
    /// where no track is known, of two lines that cross, the longer is a track and the shorter a divider across the module.
    /// </summary>
    private static List<Line> Crossings(LineNetwork network, List<Line> lines, HashSet<int> onBox, bool[] isTrack, int[] partners)
    {
        var isAnyTrackKnown = isTrack.Any(t => t);
        var lineOf = new Dictionary<int, Line>();
        foreach (var line in lines)
            foreach (var edge in line.Edges) lineOf[edge] = line;
        var dividers = lines.Where(l => TouchesTrack(network, l, onBox, isTrack)).ToHashSet();
        var tracks = new List<Line>();
        for (var node = 0; node < network.Nodes.Count; node++)
        {
            // Lines passing through the point: both of their ends there continue straight into each other.
            var passing = network.EndsAt(node)
                .Where(e => partners[e] >= 0 && lineOf.TryGetValue(LineNetwork.EdgeOf(e), out var line) && lineOf.TryGetValue(LineNetwork.EdgeOf(partners[e]), out var other) && ReferenceEquals(other, line))
                .Select(e => lineOf[LineNetwork.EdgeOf(e)])
                .Distinct()
                .ToList();
            if (passing.Count < 2) continue;
            IEnumerable<Line> crossed =
                passing.Exists(dividers.Contains) ? passing.Where(l => !dividers.Contains(l)) :
                isAnyTrackKnown ? [] :
                [passing.OrderByDescending(l => l.Edges.Sum(network.Length)).First()];
            tracks.AddRange(crossed.Where(l => !tracks.Contains(l)));
        }
        return tracks;
    }

    /// <summary>
    /// The lines that nothing meets between their ends, which run between two straight sides of the box that tracks end
    /// on: tracks without turnouts or buffer stops. In a drawing where no track is known, as a plain line module, every
    /// such line between two sides of the box is one.
    /// </summary>
    private static List<Line> PlainTracks(LineNetwork network, List<Line> lines, HashSet<int> onBox, bool[] isTrack, List<Point> boxSides)
    {
        var trackSides = Enumerable.Range(0, network.Edges.Count).Where(e => isTrack[e])
            .SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B })
            .Where(onBox.Contains)
            .Select(n => NetworkAnalysis.ToEdge(boxSides, network.Nodes[n]).Edge)
            .ToHashSet();
        var isAnyTrackKnown = trackSides.Count > 0 || isTrack.Any(t => t);
        int Side(int node) => NetworkAnalysis.ToEdge(boxSides, network.Nodes[node]).Edge;
        return [.. lines.Where(line =>
        {
            if (TouchesTrack(network, line, onBox, isTrack)) return false;
            var ends = Terminals(network, line.Edges);
            if (ends.Count != 2 || !ends.TrueForAll(onBox.Contains) || !IsBare(network, line, ends)) return false;
            return isAnyTrackKnown ? ends.TrueForAll(n => trackSides.Contains(Side(n))) : Side(ends[0]) != Side(ends[1]);
        })];
    }

    /// <summary>
    /// The section dividers through turntables: tracks as far as the lines tell, from a turntable's rim to a straight side
    /// of the box that no other track reaches, since a track to an end plate would have others beside it. A divider goes on
    /// straight through the turntable's centre, along the line from the opposite side of its rim when there is one, which
    /// is no track either, and on to the box's edge: the sections apart, each has half the turntable (Lokstationen). Only
    /// when other tracks still reach the box, so that the module keeps its ends: a turntable module with a single track to
    /// each end keeps them.
    /// </summary>
    private static List<IReadOnlyList<Point>> RimDividers(LineNetwork network, HashSet<int> onBox, List<Point> box, bool[] isTrack, IReadOnlyList<FoundTurntable> turntables)
    {
        if (turntables.Count == 0) return [];
        var boxSides = NetworkAnalysis.WithoutStraightCorners(box);
        int Side(int node) => NetworkAnalysis.ToEdge(boxSides, network.Nodes[node]).Edge;
        var trackEdges = Enumerable.Range(0, network.Edges.Count).Where(e => isTrack[e]).ToList();
        var fromRims = FromRims(network, trackEdges, turntables);
        var dividers = new List<(List<int> Edges, List<Point> Path)>();
        foreach (var line in fromRims.Where(l => onBox.Contains(l.Far)))
        {
            // Each half of a divider drawn through the turntable from edge to edge qualifies: it is one divider.
            if (dividers.Exists(d => d.Edges.Contains(line.Chain[0]))) continue;
            var side = Side(line.Far);
            var chainEdges = line.Chain.ToHashSet();
            var othersOnSide = trackEdges.Where(e => !chainEdges.Contains(e))
                .SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B })
                .Any(n => onBox.Contains(n) && Side(n) == side);
            if (othersOnSide) continue;
            // On through the centre: along the line from the opposite side of the rim, if any, then to the box's edge.
            var opposite = fromRims.FirstOrDefault(o => ReferenceEquals(o.Turntable, line.Turntable) && !ReferenceEquals(o.Chain, line.Chain)
                && Math.Abs(LineNetwork.Between(new Angle(o.Angle), new Angle(line.Angle + 180))) <= 2 * ImportTolerances.TrackAngleSnap);
            var onward = opposite.Points ?? [line.Turntable.Center + Vector.FromAngle(new Angle(line.Angle + 180), line.Turntable.Diameter / 2)];
            List<Point> divider = [.. Enumerable.Reverse(line.Points), .. onward];
            if (NetworkAnalysis.ToEdge(box, divider[^1]).Distance > ImportTolerances.Snap)
            {
                var from = divider.Count > 1 ? divider[^2] : line.Turntable.Center;
                if (ToBox(divider[^1], (divider[^1] - from).Normalized, box) is not { } edge) continue;
                divider.Add(edge);
            }
            dividers.Add(([.. line.Chain, .. opposite.Chain ?? []], divider));
        }
        var dividing = dividers.SelectMany(d => d.Edges).ToHashSet();
        var keepsEnds = trackEdges.Where(e => !dividing.Contains(e)).Any(e => onBox.Contains(network.Edges[e].A) || onBox.Contains(network.Edges[e].B));
        if (!keepsEnds) return [];
        foreach (var edge in dividing) isTrack[edge] = false;
        return [.. dividers.Select(d => (IReadOnlyList<Point>)d.Path)];
    }

    /// <summary>The tracks of <paramref name="trackEdges"/> that run from a turntable's rim without branching, each with its points from the rim outward.</summary>
    private static List<(List<int> Chain, FoundTurntable Turntable, double Angle, List<Point> Points, int Far)> FromRims(LineNetwork network, List<int> trackEdges, IReadOnlyList<FoundTurntable> turntables)
    {
        var groups = new DisjointSet(network.Nodes.Count);
        foreach (var edge in trackEdges) groups.Join(network.Edges[edge].A, network.Edges[edge].B);
        var fromRims = new List<(List<int> Chain, FoundTurntable Turntable, double Angle, List<Point> Points, int Far)>();
        foreach (var chain in trackEdges.GroupBy(e => groups.Find(network.Edges[e].A)).Select(g => g.ToList()))
        {
            var ends = Terminals(network, chain);
            if (ends.Count != 2 || Path(network, chain) is not { } path) continue;
            foreach (var (rimEnd, farEnd) in new[] { (ends[0], ends[1]), (ends[1], ends[0]) })
            {
                if (turntables.FirstOrDefault(t => t.IsOnRim(network.Nodes[rimEnd], ImportTolerances.EdgeDistance)) is not { } turntable) continue;
                if (path[0].DistanceTo(network.Nodes[rimEnd]) > path[^1].DistanceTo(network.Nodes[rimEnd])) path.Reverse();
                fromRims.Add((chain, turntable, (network.Nodes[rimEnd] - turntable.Center).Direction.Normalized.Degrees, path, farEnd));
                break;
            }
        }
        return fromRims;
    }

    /// <summary>Where the ray from <paramref name="from"/> in <paramref name="direction"/> first meets the box; null when it doesn't.</summary>
    private static Point? ToBox(Point from, Vector direction, List<Point> box)
    {
        Point? nearest = null;
        var best = double.MaxValue;
        for (var i = 0; i < box.Count; i++)
        {
            var (a, b) = (box[i], box[(i + 1) % box.Count]);
            var side = b - a;
            var cross = (direction.X * side.Y) - (direction.Y * side.X);
            if (Math.Abs(cross) < Tolerance.Length) continue;
            var offset = a - from;
            var t = ((offset.X * side.Y) - (offset.Y * side.X)) / cross;
            var u = ((offset.X * direction.Y) - (offset.Y * direction.X)) / cross;
            if (t <= ImportTolerances.Snap || u < 0 || u > 1 || t >= best) continue;
            best = t;
            nearest = from + (direction * t);
        }
        return nearest;
    }

    /// <summary>
    /// The long sides of slots: narrow parts without tracks (not <see cref="IsWide"/>) between two lines, each along at
    /// least <see cref="ImportTolerances.StripSideShare"/> of the part's perimeter, with tracks beyond both. A module never
    /// has such a slot cut into it, so the lines are tracks drawn close together, such as two tracks to a turntable.
    /// </summary>
    private static List<Line> SlotSides(LineNetwork network, List<Line> lines, HashSet<int> boxEdges, bool[] isTrack)
    {
        var lineOf = new Dictionary<int, Line>();
        foreach (var line in lines)
            foreach (var edge in line.Edges) lineOf[edge] = line;
        var index = Enumerable.Range(0, network.Edges.Count).ToDictionary(e => (Math.Min(network.Edges[e].A, network.Edges[e].B), Math.Max(network.Edges[e].A, network.Edges[e].B)));
        int EdgeOf((int From, int To) step) => index[(Math.Min(step.From, step.To), Math.Max(step.From, step.To))];
        var trackMiddles = Enumerable.Range(0, network.Edges.Count).Where(e => isTrack[e]).Select(network.Middle).ToList();
        var faces = new List<(List<int> Face, List<Point>? Polygon, bool HasTracks)>();
        foreach (var face in NetworkAnalysis.Faces(network, e => boxEdges.Contains(e) || lineOf.ContainsKey(e)).Where(face => face.Count >= 3))
        {
            List<Point> polygon = [.. face.Select(n => network.Nodes[n])];
            // Only bounded faces, walked counter-clockwise, are parts of the box; the outside is walked clockwise.
            faces.Add(NetworkAnalysis.SignedArea(polygon) > 0
                ? (face, polygon, trackMiddles.Exists(new Polyline(polygon, isClosed: true).Contains))
                : (face, null, false));
        }
        var faceOfStep = new Dictionary<(int, int), int>();
        for (var i = 0; i < faces.Count; i++)
            foreach (var step in Steps([faces[i].Face])) faceOfStep[step] = i;
        var sides = new List<Line>();
        foreach (var (face, polygon, hasTracks) in faces)
        {
            if (polygon is null || hasTracks || IsWide(polygon)) continue;
            var perimeter = new Polyline(polygon, isClosed: true).Length;
            var longSides = Steps([face])
                .Where(step => lineOf.ContainsKey(EdgeOf(step)))
                .GroupBy(step => lineOf[EdgeOf(step)])
                .Where(g => g.Sum(step => network.Length(EdgeOf(step))) >= perimeter * ImportTolerances.StripSideShare)
                .ToList();
            if (longSides.Count < 2) continue;
            bool HasTracksBeyond(IEnumerable<(int From, int To)> steps) =>
                steps.Any(step => faceOfStep.TryGetValue((step.To, step.From), out var other) && faces[other].HasTracks);
            if (!longSides.TrueForAll(HasTracksBeyond)) continue;
            sides.AddRange(longSides.Select(g => g.Key).Where(line => !sides.Contains(line)));
        }
        return sides;
    }

    /// <summary>
    /// Whether no other line meets <paramref name="line"/> between its ends: dividers end on the edge of a work area, but
    /// nothing ends on a track without turnouts.
    /// </summary>
    private static bool IsBare(LineNetwork network, Line line, List<int> ends)
    {
        var edges = line.Edges.ToHashSet();
        return line.Edges.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B })
            .Where(node => !ends.Contains(node))
            .All(node => network.EndsAt(node).All(end => edges.Contains(LineNetwork.EdgeOf(end))));
    }

    /// <summary>The nodes where a line of <paramref name="edges"/> ends: those with only one of its lines.</summary>
    private static List<int> Terminals(LineNetwork network, IEnumerable<int> edges) =>
        [.. edges.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B }).GroupBy(n => n).Where(g => g.Take(2).Count() == 1).Select(g => g.Key)];

    /// <summary>The points along a line from one end to the other, without corners where it goes straight on; null when it branches.</summary>
    private static List<Point>? Path(LineNetwork network, IReadOnlyList<int> edges)
    {
        var ends = Terminals(network, edges);
        if (ends.Count != 2) return null;
        var remaining = edges.ToHashSet();
        var nodes = new List<int> { ends[0] };
        while (remaining.Count > 0)
        {
            var at = nodes[^1];
            var next = remaining.FirstOrDefault(e => network.Edges[e].A == at || network.Edges[e].B == at, -1);
            if (next < 0) return null;
            remaining.Remove(next);
            nodes.Add(network.Edges[next].A == at ? network.Edges[next].B : network.Edges[next].A);
        }
        var points = nodes.Select(n => network.Nodes[n]).ToList();
        for (var i = points.Count - 2; i > 0; i--)
            if (180 - LineNetwork.Between((points[i - 1] - points[i]).Direction, (points[i + 1] - points[i]).Direction) <= ImportTolerances.StraightAngle) points.RemoveAt(i);
        return points;
    }

    /// <summary>
    /// The tracks as straight lines. A track end within <see cref="ImportTolerances.EdgeDistance"/> of the module's edge is
    /// moved onto it, and one as close to another track's end or to another track is joined to it.
    /// </summary>
    private static List<(Point Start, Point End)> TrackLines(LineNetwork network, List<int> tracks, List<Point> outline)
    {
        var degree = tracks.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B }).GroupBy(n => n).ToDictionary(g => g.Key, g => g.Count());
        var placed = new Dictionary<int, Point>();
        var loose = new List<int>();
        foreach (var node in degree.Where(d => d.Value == 1).Select(d => d.Key))
        {
            var (distance, nearest, _) = NetworkAnalysis.ToEdge(outline, network.Nodes[node]);
            if (distance <= ImportTolerances.EdgeDistance) placed[node] = nearest;
            else loose.Add(node);
        }
        // Track ends that nearly meet are one track: drawn with a small gap, they meet halfway.
        var pairs = loose.SelectMany(a => loose.Where(b => b > a).Select(b => (A: a, B: b, Gap: network.Nodes[a].DistanceTo(network.Nodes[b]))))
            .Where(p => p.Gap <= ImportTolerances.EdgeDistance)
            .OrderBy(p => p.Gap);
        foreach (var (a, b, _) in pairs)
        {
            if (placed.ContainsKey(a) || placed.ContainsKey(b)) continue;
            placed[a] = placed[b] = Point.Lerp(network.Nodes[a], network.Nodes[b], 0.5);
        }
        // A track end that nearly reaches another track joins it there.
        foreach (var node in loose.Where(n => !placed.ContainsKey(n)))
        {
            var point = network.Nodes[node];
            var nearest = tracks.Where(e => network.Edges[e].A != node && network.Edges[e].B != node)
                .Select(e => NetworkAnalysis.ToEdge([network.Line(e).Start, network.Line(e).End], point))
                .Where(x => x.Distance <= ImportTolerances.EdgeDistance)
                .OrderBy(x => x.Distance)
                .Select(x => (Point?)x.Nearest)
                .FirstOrDefault();
            if (nearest is { } at) placed[node] = at;
        }
        Point Placed(int node) => placed.TryGetValue(node, out var point) ? point : network.Nodes[node];
        return [.. tracks.Select(e => (Placed(network.Edges[e].A), Placed(network.Edges[e].B)))];
    }

    private enum LineKind
    {
        Divider,
        WorkAreaEdge,
    }

    private sealed record Line(IReadOnlyList<int> Edges, LineKind Kind);
}
