using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LocalityDrawings;

/// <summary>
/// Places and sizes the area of an obstacle or no-go zone by typed measures (HA-9). A position is that of a reference point
/// of the area, its centre or one of its corners, e.g. the corner that was measured from the walls; the reference point stays
/// where it is when the area is resized or turned. Corners keep their numbers.
/// </summary>
public static class AreaMeasures
{
    /// <summary>The reference point that is the centre of a rectangle or circle; others are the index of a corner.</summary>
    public const int Centre = -1;

    /// <summary>The smallest width, depth or diameter that can be typed, mm.</summary>
    public const double MinimumSize = 1;

    /// <summary>Where the reference point <paramref name="reference"/> of <paramref name="area"/> is.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The area has no such corner, or no centre, being neither a rectangle nor a circle.</exception>
    public static Point PositionOf(PathDrawing area, int reference)
    {
        ArgumentNullException.ThrowIfNull(area);
        if (reference == Centre)
        {
            if (TryGetCircle(area, out var centre, out _) || area.TryGetRectangle(out centre, out _, out _, out _)) return centre;
            throw new ArgumentOutOfRangeException(nameof(reference), reference, "Only a rectangle or a circle has a centre.");
        }
        var corners = PathCorners.From(area).Corners;
        ArgumentOutOfRangeException.ThrowIfNegative(reference);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(reference, corners.Count);
        return corners[reference];
    }

    /// <summary>The corners of <paramref name="area"/> by their numbers; none for a circle.</summary>
    public static IReadOnlyList<Point> CornersOf(PathDrawing area) => TryGetCircle(area, out _, out _) ? [] : PathCorners.From(area).Corners;

    /// <summary>
    /// The area with corner <paramref name="corner"/> dragged to <paramref name="position"/>. A rectangle keeps its opposite corner
    /// and its rotation, so it stays a rectangle; null if it would be narrower than <see cref="LocalityDrawingHandles.MinimumSize"/>,
    /// or if there is no such corner.
    /// </summary>
    public static PathDrawing? WithCornerAt(PathDrawing area, int corner, Point position)
    {
        ArgumentNullException.ThrowIfNull(area);
        var corners = PathCorners.From(area);
        if (corner < 0 || corner >= corners.Corners.Count) return null;
        if (!corners.TryGetRectangle(out _, out _, out _, out _)) return corners.WithCorner(corner, position)?.ToDrawing();
        // Along the first side and across it as drawn, so that the corners keep their numbers.
        var opposite = corners.Corners[(corner + 2) % 4];
        var diagonal = position - opposite;
        var first = (corners.Corners[1] - corners.Corners[0]).Normalized;
        var second = (corners.Corners[3] - corners.Corners[0]).Normalized;
        var along = first * diagonal.Dot(first);
        var across = second * diagonal.Dot(second);
        if (along.Length < LocalityDrawingHandles.MinimumSize || across.Length < LocalityDrawingHandles.MinimumSize) return null;
        // The next corner is along the first side from an even corner, and across it from an odd one.
        var isEven = corner % 2 == 0;
        var changed = new Point[4];
        changed[corner] = opposite + along + across;
        changed[(corner + 1) % 4] = opposite + (isEven ? across : along);
        changed[(corner + 2) % 4] = opposite;
        changed[(corner + 3) % 4] = opposite + (isEven ? along : across);
        return new PathCorners([.. changed], [0, 0, 0, 0], isClosed: true).ToDrawing();
    }

    /// <summary>The whole area moved so that its reference point is at <paramref name="position"/>.</summary>
    public static PathDrawing MovedTo(PathDrawing area, int reference, Point position) =>
        PathDrawing.From(area.ToPath().Transformed(new Transform(Angle.Zero, position - PositionOf(area, reference))));

    /// <summary>A rectangle with a new width and depth, the reference point staying where it is; null when the area isn't a rectangle or a size is too small.</summary>
    public static PathDrawing? Resized(PathDrawing area, int reference, double width, double depth)
    {
        ArgumentNullException.ThrowIfNull(area);
        if (width < MinimumSize || depth < MinimumSize || !area.TryGetRectangle(out _, out _, out _, out _)) return null;
        var corners = PathCorners.From(area).Corners;
        // Along the first side and across it as drawn, so that a rectangle drawn clockwise keeps the numbers of its corners.
        return Rectangle(PositionOf(area, reference), reference, (corners[1] - corners[0]).Normalized * width, (corners[3] - corners[0]).Normalized * depth);
    }

    /// <summary>A rectangle turned so that its first side has <paramref name="rotation"/> from the X axis, around the reference point; null when the area isn't a rectangle.</summary>
    public static PathDrawing? Turned(PathDrawing area, int reference, Angle rotation)
    {
        ArgumentNullException.ThrowIfNull(area);
        if (!area.TryGetRectangle(out _, out var width, out var depth, out _)) return null;
        var corners = PathCorners.From(area).Corners;
        var along = Vector.FromAngle(rotation);
        var isClockwise = (corners[3] - corners[0]).Dot((corners[1] - corners[0]).LeftNormal) < 0;
        return Rectangle(PositionOf(area, reference), reference, along * width, along.LeftNormal * (isClockwise ? -depth : depth));
    }

    /// <summary>The centre and diameter if <paramref name="area"/> is a circle.</summary>
    public static bool TryGetCircle(PathDrawing area, out Point centre, out double diameter) =>
        new Obstacle { Area = area }.TryGetCircle(out centre, out diameter);

    private static PathDrawing Rectangle(Point position, int reference, Vector along, Vector across)
    {
        var first = reference switch
        {
            Centre => position - along * 0.5 - across * 0.5,
            0 => position,
            1 => position - along,
            2 => position - along - across,
            _ => position - across,
        };
        return new PathCorners([first, first + along, first + along + across, first + across], [0, 0, 0, 0], isClosed: true).ToDrawing();
    }
}
