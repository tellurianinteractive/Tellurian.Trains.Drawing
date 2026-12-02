using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// Track joints (spec MD-6): the points where the ends of track parts meet. A joint isn't stored; it is where part ends are
/// within <see cref="ModuleGeometry.CornerTolerance"/> of each other. Moving a joint moves every part end there, so the
/// tracks joined there follow. Parts are straight lines (the user draws only straight lines); a part with arcs, such as a
/// generated curved track, isn't moved.
/// </summary>
public static class TrackJoints
{
    /// <summary>
    /// <paramref name="drawing"/> with the track joint at <paramref name="from"/> moved to <paramref name="to"/>: every end of
    /// a straight track part there moved, the rest of each part as it was.
    /// </summary>
    public static ModuleDrawing Moved(ModuleDrawing drawing, Point from, Point to)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        var changed = false;
        var elements = drawing.TrackElements.Select(element =>
        {
            if (element is not FlexTrack track || Moved(track, from, to) is not { } moved) return element;
            changed = true;
            return moved;
        }).ToList();
        return changed ? drawing.With(edited => edited.TrackElements = elements) : drawing;
    }

    /// <summary>The track part with its end at <paramref name="from"/> moved to <paramref name="to"/>; null when it has no end there or isn't straight lines.</summary>
    private static FlexTrack? Moved(FlexTrack track, Point from, Point to)
    {
        var segments = track.Path.ToPath().Segments;
        if (segments.Count == 0 || segments.Any(s => s is not LineSegment)) return null;
        List<Point> points = [segments[0].Start, .. segments.Select(s => s.End)];
        var atStart = points[0].IsCloseTo(from, ModuleGeometry.CornerTolerance);
        var atEnd = points[^1].IsCloseTo(from, ModuleGeometry.CornerTolerance);
        if (!atStart && !atEnd) return null;
        if (atStart) points[0] = to;
        if (atEnd) points[^1] = to;
        return track.With(edited => edited.Path = PathDrawing.Polyline(points));
    }
}
