namespace Tellurian.Trains.Drawing.Import.Topology;

/// <summary>
/// The lines of a drawing as a planar network: line ends within <see cref="ImportTolerances.Snap"/> of each other are one
/// node, and lines are split where they cross, touch or overlap, so that lines meet only at their ends. An end of a line
/// is referred to by its code: twice the line's index, plus one for its second end.
/// </summary>
internal sealed class LineNetwork
{
    private readonly List<Point> _nodes;
    private readonly List<(int A, int B)> _edges;
    private readonly List<int>[] _ends;

    private LineNetwork(List<Point> nodes, List<(int A, int B)> edges)
    {
        _nodes = nodes;
        _edges = edges;
        _ends = [.. nodes.Select(_ => new List<int>())];
        for (var i = 0; i < edges.Count; i++)
        {
            _ends[edges[i].A].Add(2 * i);
            _ends[edges[i].B].Add(2 * i + 1);
        }
    }

    /// <summary>The points where lines meet or end.</summary>
    public IReadOnlyList<Point> Nodes => _nodes;

    /// <summary>The lines, each between two nodes.</summary>
    public IReadOnlyList<(int A, int B)> Edges => _edges;

    /// <summary>The network of <paramref name="lines"/>, snapped and split.</summary>
    public static LineNetwork Build(IEnumerable<(Point Start, Point End)> lines)
    {
        var segments = lines.Where(l => l.Start.DistanceTo(l.End) > ImportTolerances.Snap).ToList();
        var cuts = segments.Select(_ => new List<double>()).ToList();
        var order = Enumerable.Range(0, segments.Count).OrderBy(i => Math.Min(segments[i].Start.X, segments[i].End.X)).ToList();
        for (var oi = 0; oi < order.Count; oi++)
        {
            var i = order[oi];
            var maxX = Math.Max(segments[i].Start.X, segments[i].End.X) + ImportTolerances.Snap;
            for (var oj = oi + 1; oj < order.Count; oj++)
            {
                var j = order[oj];
                if (Math.Min(segments[j].Start.X, segments[j].End.X) > maxX) break;
                Intersect(segments[i], segments[j], cuts[i], cuts[j]);
            }
        }

        var index = new PointIndex();
        var edges = new HashSet<(int, int)>();
        var list = new List<(int A, int B)>();
        for (var i = 0; i < segments.Count; i++)
        {
            var (start, end) = segments[i];
            var points = cuts[i].Order().Select(t => Point.Lerp(start, end, t)).Prepend(start).Append(end).Select(index.Find).ToList();
            for (var k = 0; k + 1 < points.Count; k++)
            {
                var (a, b) = (points[k], points[k + 1]);
                if (a == b || !edges.Add((Math.Min(a, b), Math.Max(a, b)))) continue;
                list.Add((a, b));
            }
        }
        return new LineNetwork(index.Points, list);
    }

    /// <summary>The ends of lines at <paramref name="node"/>.</summary>
    public IReadOnlyList<int> EndsAt(int node) => _ends[node];

    /// <summary>The line of an end.</summary>
    public static int EdgeOf(int end) => end >> 1;

    /// <summary>The node an end is at.</summary>
    public int NodeOf(int end) => (end & 1) == 0 ? _edges[end >> 1].A : _edges[end >> 1].B;

    /// <summary>The node at the line's other end.</summary>
    public int OtherNodeOf(int end) => (end & 1) == 0 ? _edges[end >> 1].B : _edges[end >> 1].A;

    /// <summary>The direction from the end's node along its line.</summary>
    public Angle Direction(int end) => (_nodes[OtherNodeOf(end)] - _nodes[NodeOf(end)]).Direction;

    /// <summary>The length of a line.</summary>
    public double Length(int edge) => _nodes[_edges[edge].A].DistanceTo(_nodes[_edges[edge].B]);

    /// <summary>The middle of a line.</summary>
    public Point Middle(int edge) => Point.Lerp(_nodes[_edges[edge].A], _nodes[_edges[edge].B], 0.5);

    /// <summary>The ends of a line.</summary>
    public (Point Start, Point End) Line(int edge) => (_nodes[_edges[edge].A], _nodes[_edges[edge].B]);

    /// <summary>The angle between two directions, 0–180 degrees.</summary>
    public static double Between(Angle a, Angle b)
    {
        var difference = Math.Abs((a.Degrees - b.Degrees) % 360);
        return difference > 180 ? 360 - difference : difference;
    }

    /// <summary>
    /// Adds the points where <paramref name="s"/> and <paramref name="t"/> cross or touch to the cuts of each, as the
    /// fraction of its length from its start, where they are inside it.
    /// </summary>
    private static void Intersect((Point Start, Point End) s, (Point Start, Point End) t, List<double> cutsS, List<double> cutsT)
    {
        var (r, q) = (s.End - s.Start, t.End - t.Start);
        var (lengthS, lengthT) = (r.Length, q.Length);
        var cross = r.Cross(q);
        var isOnOneLine = DistanceToLine(t.Start, s) <= ImportTolerances.Snap && DistanceToLine(t.End, s) <= ImportTolerances.Snap;
        if (!isOnOneLine)
        {
            // Lines that are parallel without being on one line don't meet.
            if (Math.Abs(cross) / (lengthS * lengthT) <= Tolerance.Angle) return;
            var w = t.Start - s.Start;
            var (a, b) = (w.Cross(q) / cross, w.Cross(r) / cross);
            var (marginS, marginT) = (ImportTolerances.Snap / lengthS, ImportTolerances.Snap / lengthT);
            if (a < -marginS || a > 1 + marginS || b < -marginT || b > 1 + marginT) return;
            AddCut(cutsS, a, marginS);
            AddCut(cutsT, b, marginT);
            return;
        }
        // Overlapping lines on one line are cut at each other's ends.
        foreach (var point in new[] { t.Start, t.End }) AddCut(cutsS, (point - s.Start).Dot(r) / (lengthS * lengthS), ImportTolerances.Snap / lengthS);
        foreach (var point in new[] { s.Start, s.End }) AddCut(cutsT, (point - t.Start).Dot(q) / (lengthT * lengthT), ImportTolerances.Snap / lengthT);
    }

    private static void AddCut(List<double> cuts, double at, double margin)
    {
        if (at > margin && at < 1 - margin) cuts.Add(at);
    }

    private static double DistanceToLine(Point point, (Point Start, Point End) line)
    {
        var direction = (line.End - line.Start).Normalized;
        return Math.Abs((point - line.Start).Cross(direction));
    }

    /// <summary>Finds the node of a point, making one when no node is within <see cref="ImportTolerances.Snap"/>.</summary>
    private sealed class PointIndex
    {
        private readonly Dictionary<(long, long), List<int>> _cells = [];

        public List<Point> Points { get; } = [];

        public int Find(Point point)
        {
            var (cx, cy) = Cell(point);
            for (var dx = -1L; dx <= 1; dx++)
            {
                for (var dy = -1L; dy <= 1; dy++)
                {
                    if (!_cells.TryGetValue((cx + dx, cy + dy), out var nodes)) continue;
                    foreach (var node in nodes)
                        if (Points[node].DistanceTo(point) <= ImportTolerances.Snap) return node;
                }
            }
            Points.Add(point);
            if (!_cells.TryGetValue((cx, cy), out var cell)) _cells[(cx, cy)] = cell = [];
            cell.Add(Points.Count - 1);
            return Points.Count - 1;
        }

        private static (long, long) Cell(Point point) =>
            ((long)Math.Floor(point.X / ImportTolerances.Snap), (long)Math.Floor(point.Y / ImportTolerances.Snap));
    }
}
