namespace Tellurian.Trains.Drawing.Import.Topology;

/// <summary>What can be read from the shape of a <see cref="LineNetwork"/>: lines that continue each other, and faces.</summary>
internal static class NetworkAnalysis
{
    /// <summary>
    /// The end that each end continues straight into at its node, within <see cref="ImportTolerances.StraightAngle"/>,
    /// as where two lines cross or a line passes a point where another ends; -1 for an end that continues into none.
    /// The straightest pairs at a node are taken first. Only the lines that <paramref name="includes"/> are paired.
    /// </summary>
    public static int[] Partners(LineNetwork network, Func<int, bool> includes) => Partners(network, includes, ImportTolerances.StraightAngle);

    /// <summary>
    /// As <see cref="Partners(LineNetwork, Func{int, bool})"/>, pairing ends that continue each other within
    /// <paramref name="maxDeviation"/> degrees of straight, as a track goes on round a bend.
    /// </summary>
    public static int[] Partners(LineNetwork network, Func<int, bool> includes, double maxDeviation)
    {
        var partners = Enumerable.Repeat(-1, 2 * network.Edges.Count).ToArray();
        for (var node = 0; node < network.Nodes.Count; node++)
        {
            var ends = network.EndsAt(node).Where(e => includes(LineNetwork.EdgeOf(e))).ToList();
            var pairs = new List<(double Deviation, int A, int B)>();
            for (var i = 0; i < ends.Count; i++)
            {
                for (var j = i + 1; j < ends.Count; j++)
                {
                    var deviation = 180 - LineNetwork.Between(network.Direction(ends[i]), network.Direction(ends[j]));
                    if (deviation <= maxDeviation) pairs.Add((deviation, ends[i], ends[j]));
                }
            }
            foreach (var (_, a, b) in pairs.OrderBy(p => p.Deviation))
            {
                if (partners[a] >= 0 || partners[b] >= 0) continue;
                partners[a] = b;
                partners[b] = a;
            }
            if (ends.Count == 4) PairCrossing(network, ends, partners);
        }
        return partners;
    }

    /// <summary>
    /// Pairs the four ends of two lines crossing in a point, each going on through it within
    /// <see cref="ImportTolerances.CrossingBend"/>: the ends opposite each other in their order round the point.
    /// </summary>
    private static void PairCrossing(LineNetwork network, List<int> ends, int[] partners)
    {
        var around = ends.OrderBy(e => network.Direction(e).Normalized.Degrees).ToList();
        for (var i = 0; i < 2; i++)
        {
            var (a, b) = (around[i], around[i + 2]);
            if (partners[a] >= 0 || partners[b] >= 0) continue;
            if (180 - LineNetwork.Between(network.Direction(a), network.Direction(b)) > ImportTolerances.CrossingBend) continue;
            partners[a] = b;
            partners[b] = a;
        }
    }

    /// <summary>
    /// The faces of the network of the lines that <paramref name="includes"/>, as the nodes met walking round each.
    /// Bounded faces are walked counter-clockwise (positive area), the outside of each connected part clockwise.
    /// </summary>
    public static List<List<int>> Faces(LineNetwork network, Func<int, bool> includes)
    {
        // At each node its lines in counter-clockwise order of direction.
        var around = new List<(int End, double Degrees)>[network.Nodes.Count];
        for (var node = 0; node < network.Nodes.Count; node++)
            around[node] = [.. network.EndsAt(node).Where(e => includes(LineNetwork.EdgeOf(e))).Select(e => (e, network.Direction(e).Normalized.Degrees)).OrderBy(x => x.Item2)];
        var visited = new HashSet<int>();
        var faces = new List<List<int>>();
        for (var edge = 0; edge < network.Edges.Count; edge++)
        {
            if (!includes(edge)) continue;
            foreach (var first in new[] { 2 * edge, 2 * edge + 1 })
            {
                if (visited.Contains(first)) continue;
                var face = new List<int>();
                var end = first;
                while (visited.Add(end))
                {
                    face.Add(network.NodeOf(end));
                    // Arriving at the line's other node, turn to the line just clockwise of the one arrived on.
                    var arrival = end ^ 1;
                    var lines = around[network.NodeOf(arrival)];
                    var at = lines.FindIndex(x => x.End == arrival);
                    end = lines[(at - 1 + lines.Count) % lines.Count].End;
                }
                faces.Add(face);
            }
        }
        return faces;
    }

    /// <summary>The simple cycles that a closed walk is made of, splitting it where it passes a node again.</summary>
    public static List<List<int>> SimpleCycles(IReadOnlyList<int> walk)
    {
        var cycles = new List<List<int>>();
        var stack = new List<int>();
        foreach (var node in walk.Append(walk[0]))
        {
            var at = stack.IndexOf(node);
            if (at >= 0)
            {
                if (stack.Count - at >= 3) cycles.Add(stack[at..]);
                stack.RemoveRange(at + 1, stack.Count - at - 1);
                continue;
            }
            stack.Add(node);
        }
        return cycles;
    }

    /// <summary>The area of a polygon, positive when its corners go counter-clockwise.</summary>
    public static double SignedArea(IReadOnlyList<Point> polygon)
    {
        var sum = 0.0;
        for (var i = 0; i < polygon.Count; i++)
        {
            var (a, b) = (polygon[i], polygon[(i + 1) % polygon.Count]);
            sum += a.X * b.Y - b.X * a.Y;
        }
        return sum / 2;
    }

    /// <summary>The distance from <paramref name="point"/> to the edge of <paramref name="polygon"/>, and the nearest point on it.</summary>
    public static (double Distance, Point Nearest, int Edge) ToEdge(IReadOnlyList<Point> polygon, Point point)
    {
        var best = (Distance: double.MaxValue, Nearest: point, Edge: -1);
        for (var i = 0; i < polygon.Count; i++)
        {
            var (a, b) = (polygon[i], polygon[(i + 1) % polygon.Count]);
            var direction = b - a;
            var t = Math.Clamp((point - a).Dot(direction) / direction.LengthSquared, 0, 1);
            var nearest = a + direction * t;
            var distance = nearest.DistanceTo(point);
            if (distance < best.Distance) best = (distance, nearest, i);
        }
        return best;
    }

    /// <summary>The polygon without corners where it goes straight on, within <see cref="ImportTolerances.StraightAngle"/>.</summary>
    public static List<Point> WithoutStraightCorners(IReadOnlyList<Point> polygon)
    {
        var points = polygon.ToList();
        var changed = true;
        while (changed && points.Count > 3)
        {
            changed = false;
            for (var i = 0; i < points.Count && points.Count > 3; i++)
            {
                var (previous, corner, next) = (points[(i - 1 + points.Count) % points.Count], points[i], points[(i + 1) % points.Count]);
                if (corner.DistanceTo(previous) > ImportTolerances.Snap && corner.DistanceTo(next) > ImportTolerances.Snap
                    && 180 - LineNetwork.Between((previous - corner).Direction, (next - corner).Direction) > ImportTolerances.StraightAngle) continue;
                points.RemoveAt(i);
                changed = true;
                break;
            }
        }
        return points;
    }
}
