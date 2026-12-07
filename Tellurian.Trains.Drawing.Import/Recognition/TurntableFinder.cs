using Tellurian.Trains.Drawing.Import.Topology;

namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>
/// Finds turntables in a drawing's lines: circles, drawn as polygons of at least <see cref="ImportTolerances.TurntableCorners"/>
/// corners within <see cref="ImportTolerances.TurntableRoundness"/>, that hold locomotives of the lengths the scale gives
/// (<see cref="ImportOptions"/>), and that a line meets or passes through, as tracks meet a turntable's rim. A letter
/// such as O is a circle that no line meets. A turntable and everything inside it, such as its bridge, are taken out of
/// the lines, so that the tracks to it end on its rim.
/// </summary>
internal static class TurntableFinder
{
    private const double FullTurn = 360;
    private const int MaxSteps = 1000;

    /// <summary>The turntables in <paramref name="network"/>, and the network without them.</summary>
    public static (IReadOnlyList<FoundTurntable> Turntables, LineNetwork Network) Find(LineNetwork network, ImportOptions options)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(options);
        var turntables = new List<FoundTurntable>();
        var rims = new HashSet<int>();
        for (var edge = 0; edge < network.Edges.Count; edge++)
        {
            if (rims.Contains(edge)) continue;
            foreach (var start in new[] { 2 * edge, (2 * edge) + 1 })
            {
                if (Loop(network, start) is not { } loop || loop.Exists(rims.Contains)) continue;
                if (Circle(network, loop, options) is not { } turntable) continue;
                turntables.Add(turntable);
                rims.UnionWith(loop);
                break;
            }
        }
        if (turntables.Count == 0) return ([], network);
        bool IsTurntable(int edge) =>
            rims.Contains(edge) || turntables.Exists(t => network.Middle(edge).DistanceTo(t.Center) < (t.Diameter / 2) - ImportTolerances.EdgeDistance);
        var kept = Enumerable.Range(0, network.Edges.Count).Where(e => !IsTurntable(e)).Select(network.Line);
        return (turntables, LineNetwork.Build(kept));
    }

    /// <summary>
    /// The edges of the loop that walking from the end <paramref name="start"/> along its line gives, turning the same way
    /// at every corner by at most a full turn divided by <see cref="ImportTolerances.TurntableCorners"/>, or going straight
    /// on where the rim is split; null when the walk doesn't come back to where it started after one full turn.
    /// </summary>
    private static List<int>? Loop(LineNetwork network, int start)
    {
        var maxTurn = FullTurn / ImportTolerances.TurntableCorners;
        var edges = new List<int> { LineNetwork.EdgeOf(start) };
        var first = network.NodeOf(start);
        var end = start;
        var turned = 0.0;
        var side = 0;
        for (var step = 0; step < MaxSteps; step++)
        {
            var node = network.OtherNodeOf(end);
            var heading = network.Direction(end);
            if (node == first) return Math.Abs(Math.Abs(turned + Turn(heading, network.Direction(start))) - FullTurn) <= maxTurn ? edges : null;
            var next = network.EndsAt(node)
                .Where(e => LineNetwork.EdgeOf(e) != LineNetwork.EdgeOf(end))
                .Select(e => (End: e, Turn: Turn(heading, network.Direction(e))))
                .Where(c => Math.Abs(c.Turn) <= maxTurn && (Math.Abs(c.Turn) <= ImportTolerances.StraightAngle || side == 0 || Math.Sign(c.Turn) == side))
                .OrderBy(c => Math.Abs(c.Turn))
                .FirstOrDefault((End: -1, Turn: 0.0));
            if (next.End < 0) return null;
            // Straight on where the rim is split, as where a track crosses it; else always round the same way.
            if (Math.Abs(next.Turn) > ImportTolerances.StraightAngle) side = Math.Sign(next.Turn);
            turned += next.Turn;
            edges.Add(LineNetwork.EdgeOf(next.End));
            end = next.End;
        }
        return null;
    }

    /// <summary>The signed turn from <paramref name="heading"/> to <paramref name="onward"/>, degrees from -180 to 180.</summary>
    private static double Turn(Angle heading, Angle onward)
    {
        var turn = (onward - heading).Normalized.Degrees;
        return turn > FullTurn / 2 ? turn - FullTurn : turn;
    }

    /// <summary>The turntable the loop draws; null when it isn't round, has too few corners, is of the wrong size or no line meets it.</summary>
    private static FoundTurntable? Circle(LineNetwork network, List<int> loop, ImportOptions options)
    {
        var edges = loop.ToHashSet();
        var nodes = loop.SelectMany(e => new[] { network.Edges[e].A, network.Edges[e].B }).Distinct().ToList();
        if (nodes.Count < ImportTolerances.TurntableCorners) return null;
        // The middle of the rim's edges weighted by their lengths: the centre however unevenly the rim is split, as where
        // tracks meet it.
        var length = loop.Sum(network.Length);
        var centre = new Point(loop.Sum(e => network.Middle(e).X * network.Length(e)) / length, loop.Sum(e => network.Middle(e).Y * network.Length(e)) / length);
        var radii = nodes.Select(n => network.Nodes[n].DistanceTo(centre)).ToList();
        if ((radii.Max() - radii.Min()) / radii.Average() > ImportTolerances.TurntableRoundness) return null;
        var diameter = 2 * radii.Average();
        if (diameter < options.MinTurntableDiameter || diameter > options.MaxTurntableDiameter) return null;
        var isMet = nodes.Exists(n => network.EndsAt(n).Any(e => !edges.Contains(LineNetwork.EdgeOf(e))));
        return isMet ? new FoundTurntable(centre, diameter) : null;
    }
}
