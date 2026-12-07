using Tellurian.Trains.Drawing.Import.Dxf;

namespace Tellurian.Trains.Drawing.Import.EndProfiles;

/// <summary>Chains the lines and arcs of a drawing into closed loops, such as the outline of an end plate.</summary>
internal static class ShapeLoops
{
    /// <summary>
    /// The closed loops the shapes form, joining ends within <see cref="ImportTolerances.Snap"/>, and how many chains don't
    /// close. Circles are left out: they are closed shapes of their own.
    /// </summary>
    public static (IReadOnlyList<ShapeLoop> Loops, int OpenChains) Find(IEnumerable<CadShape> shapes)
    {
        var unused = shapes.Where(s => !s.IsCircle).Select(s => s.Geometry).ToList();
        var loops = new List<ShapeLoop>();
        var open = 0;
        while (unused.Count > 0)
        {
            var chain = new LinkedList<Segment>();
            chain.AddLast(unused[0]);
            unused.RemoveAt(0);
            while (Next(unused, chain.Last!.Value.End, forwards: true) is { } next) chain.AddLast(next);
            // A chain that started in the middle goes on backwards from its start.
            while (!IsClosed(chain) && Next(unused, chain.First!.Value.Start, forwards: false) is { } previous) chain.AddFirst(previous);
            if (IsClosed(chain)) loops.Add(new ShapeLoop([.. chain]));
            else open++;
        }
        return (loops, open);
    }

    private static bool IsClosed(LinkedList<Segment> chain) =>
        chain.Count > 1 && chain.Last!.Value.End.IsCloseTo(chain.First!.Value.Start, ImportTolerances.Snap);

    /// <summary>
    /// An unused shape with an end at <paramref name="point"/>, taken from <paramref name="unused"/> and turned to continue
    /// the chain: starting there when going <paramref name="forwards"/>, else ending there.
    /// </summary>
    private static Segment? Next(List<Segment> unused, Point point, bool forwards)
    {
        for (var i = 0; i < unused.Count; i++)
        {
            var segment = unused[i];
            var (near, far) = forwards ? (segment.Start, segment.End) : (segment.End, segment.Start);
            if (!near.IsCloseTo(point, ImportTolerances.Snap) && !far.IsCloseTo(point, ImportTolerances.Snap)) continue;
            unused.RemoveAt(i);
            return near.IsCloseTo(point, ImportTolerances.Snap) ? segment : segment.Reversed();
        }
        return null;
    }
}
