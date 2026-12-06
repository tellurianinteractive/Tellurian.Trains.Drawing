using Tellurian.Trains.Drawing.Import.Topology;

namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>
/// Takes text and other closed shapes out of a drawing's lines, so that the module's outline, dividers and tracks remain.
/// Text is drawn as the outlines of its letters, each a closed shape. Where letters are drawn over tracks, the drawing
/// either has the track pass through them, or has the track hidden behind them; hidden tracks are joined again first,
/// so that every letter becomes a shape of its own that the tracks pass through. Then every closed shape that lines
/// pass straight through, or that stands alone, is taken out, except the largest part of the drawing, its frame.
/// </summary>
internal static class TextRemoval
{
    /// <summary>The lines of <paramref name="network"/> without text and other closed shapes.</summary>
    public static CleanedLines Clean(LineNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        var partners = NetworkAnalysis.Partners(network, _ => true);
        var joins = Joins(network, partners);
        var joined = LineNetwork.Build([
            .. network.Edges.Select((_, i) => network.Line(i)),
            .. joins.Select(j => (network.Nodes[network.NodeOf(j.A)], network.Nodes[network.NodeOf(j.B)]))]);
        var joinedPartners = NetworkAnalysis.Partners(joined, _ => true);
        foreach (var (a, b) in joins)
        {
            var (from, to) = (network.Nodes[network.NodeOf(a)], network.Nodes[network.NodeOf(b)]);
            Continue(joined, joinedPartners, from, network.Direction(a), (to - from).Direction);
            Continue(joined, joinedPartners, to, network.Direction(b), (from - to).Direction);
        }
        var shapes = ClosedShapes(joined, joinedPartners);
        var removed = shapes.SelectMany(s => s).ToHashSet();
        var kept = Enumerable.Range(0, joined.Edges.Count).Where(e => !removed.Contains(e)).Select(joined.Line);
        return new CleanedLines(LineNetwork.Build(kept), shapes.Count, joins.Count, [.. shapes.Select(s => Turntable(joined, s)).OfType<Point>()]);
    }

    /// <summary>
    /// The pairs of line ends between which a track is hidden behind text: each end stops where it touches other lines
    /// without going on, and the other lies ahead of it, in line with it and facing it, within <see cref="ImportTolerances.TextGap"/>.
    /// An end stops at a point where only it doesn't continue straight (a letter's straight edge), or where three lines
    /// meet of which none continue each other (a letter's corner). The closest pairs are taken first.
    /// </summary>
    private static List<(int A, int B)> Joins(LineNetwork network, int[] partners)
    {
        var stops = new List<(int End, Point At, Angle Heading)>();
        for (var node = 0; node < network.Nodes.Count; node++)
        {
            var ends = network.EndsAt(node);
            var alone = ends.Where(e => partners[e] < 0).ToList();
            if (!(alone.Count == 1 && ends.Count >= 3) && alone.Count != 3) continue;
            stops.AddRange(alone.Select(e => (e, network.Nodes[node], network.Direction(e) + Angle.Half)));
        }
        var candidates = new List<(double Gap, int A, int B)>();
        for (var i = 0; i < stops.Count; i++)
        {
            for (var j = 0; j < stops.Count; j++)
            {
                var (a, b) = (stops[i], stops[j]);
                var gap = a.At.DistanceTo(b.At);
                if (i == j || gap <= ImportTolerances.Snap || gap > ImportTolerances.TextGap) continue;
                if (LineNetwork.Between((b.At - a.At).Direction, a.Heading) > ImportTolerances.TextGapAngle) continue;
                if (180 - LineNetwork.Between(a.Heading, b.Heading) > ImportTolerances.TextGapAngle) continue;
                candidates.Add((gap, i, j));
            }
        }
        var used = new HashSet<int>();
        var joins = new List<(int A, int B)>();
        foreach (var (_, i, j) in candidates.OrderBy(c => c.Gap))
        {
            if (used.Contains(i) || used.Contains(j)) continue;
            used.Add(i);
            used.Add(j);
            joins.Add((stops[i].End, stops[j].End));
        }
        return joins;
    }

    /// <summary>
    /// Makes the line leaving <paramref name="at"/> in <paramref name="track"/> continue into the join leaving it in
    /// <paramref name="join"/>, in place of whatever each continued into before.
    /// </summary>
    private static void Continue(LineNetwork network, int[] partners, Point at, Angle track, Angle join)
    {
        var node = Enumerable.Range(0, network.Nodes.Count).MinBy(n => network.Nodes[n].DistanceTo(at));
        var ends = network.EndsAt(node);
        var trackEnd = ends.Where(e => LineNetwork.Between(network.Direction(e), track) <= ImportTolerances.StraightAngle).DefaultIfEmpty(-1).First();
        var joinEnd = ends.Where(e => LineNetwork.Between(network.Direction(e), join) <= ImportTolerances.StraightAngle).DefaultIfEmpty(-1).First();
        if (trackEnd < 0 || joinEnd < 0 || trackEnd == joinEnd) return;
        foreach (var end in new[] { trackEnd, joinEnd })
            if (partners[end] >= 0) partners[partners[end]] = -1;
        partners[trackEnd] = joinEnd;
        partners[joinEnd] = trackEnd;
    }

    /// <summary>
    /// The closed shapes: the parts of the network, followed straight through points where lines cross, that are closed
    /// loops. The part with the largest extent is the drawing's frame and is never one.
    /// </summary>
    private static List<List<int>> ClosedShapes(LineNetwork network, int[] partners)
    {
        // Ends join their line's other end, the end they continue straight into, and every other end at their node
        // that continues into none.
        var groups = new DisjointSet(2 * network.Edges.Count);
        var alone = new int[network.Nodes.Count];
        for (var edge = 0; edge < network.Edges.Count; edge++) groups.Join(2 * edge, 2 * edge + 1);
        for (var node = 0; node < network.Nodes.Count; node++)
        {
            var ends = network.EndsAt(node);
            var single = ends.Where(e => partners[e] < 0).ToList();
            alone[node] = single.Count;
            foreach (var end in single.Skip(1)) groups.Join(end, single[0]);
            foreach (var end in ends.Where(e => partners[e] >= 0)) groups.Join(end, partners[end]);
        }
        var parts = Enumerable.Range(0, network.Edges.Count).GroupBy(e => groups.Find(2 * e)).Select(g => g.ToList()).ToList();
        if (parts.Count == 0) return [];
        var frame = parts.MaxBy(part => Extent(network, part));
        // Closed: every end goes on, straight into another line or round a corner into the only other line there.
        bool IsClosed(List<int> part) => part.TrueForAll(edge => new[] { 2 * edge, 2 * edge + 1 }.All(end => partners[end] >= 0 || alone[network.NodeOf(end)] == 2));
        // Free: no other line ends on it, as lines end on the outline of a part of the module; lines may pass through it.
        bool IsFree(List<int> part)
        {
            var edges = part.ToHashSet();
            return part.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B })
                .All(node => network.EndsAt(node).All(end => edges.Contains(LineNetwork.EdgeOf(end)) || partners[end] >= 0));
        }
        return [.. parts.Where(part => !ReferenceEquals(part, frame) && IsClosed(part) && IsFree(part))];
    }

    private static double Extent(LineNetwork network, List<int> edges)
    {
        var box = BoundingBox.FromPoints(edges.SelectMany(e => new[] { network.Line(e).Start, network.Line(e).End }));
        return box.Width + box.Height;
    }

    /// <summary>
    /// The centre of a shape that may be a turntable: a circle drawn with at least <see cref="ImportTolerances.TurntableCorners"/>
    /// corners that a line passes through; null for any other shape.
    /// </summary>
    private static Point? Turntable(LineNetwork network, List<int> shape)
    {
        var edges = shape.ToHashSet();
        var nodes = shape.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B }).Distinct().ToList();
        if (nodes.Count < ImportTolerances.TurntableCorners) return null;
        var centre = new Point(nodes.Average(n => network.Nodes[n].X), nodes.Average(n => network.Nodes[n].Y));
        var radii = nodes.Select(n => network.Nodes[n].DistanceTo(centre)).ToList();
        if ((radii.Max() - radii.Min()) / radii.Average() > ImportTolerances.TurntableRoundness) return null;
        var isCrossed = nodes.Exists(n => network.EndsAt(n).Any(e => !edges.Contains(LineNetwork.EdgeOf(e))));
        return isCrossed ? centre : null;
    }
}
