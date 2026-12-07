namespace Tellurian.Trains.Drawing.Import.EndProfiles;

/// <summary>A closed chain of lines and arcs of a drawing, each starting where the one before ends.</summary>
/// <param name="Segments">The lines and arcs in order round the loop.</param>
internal sealed record ShapeLoop(IReadOnlyList<Segment> Segments)
{
    /// <summary>The loop as a polygon, its arcs drawn with straight lines.</summary>
    public Polyline Polygon { get; } = Tessellated(Segments);

    /// <summary>The area the loop encloses.</summary>
    public double Area => Math.Abs(Polygon.SignedArea);

    /// <summary>The extent of the loop, arcs included.</summary>
    public BoundingBox Bounds => Segments.Aggregate(BoundingBox.Empty, (box, s) => box.Union(s.Bounds));

    private static Polyline Tessellated(IReadOnlyList<Segment> segments)
    {
        var points = new List<Point>();
        foreach (var segment in segments) segment.AppendTessellation(points, ImportTolerances.ArcChord);
        return new Polyline(points, isClosed: true);
    }
}
