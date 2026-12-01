using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.EndProfiles;

/// <summary>The side of an end profile, as seen from outside the module: the end view's left (negative X) or right.</summary>
public enum ProfileSide
{
    Left,
    Right,
}

/// <summary>
/// Makes an end profile symmetric (EP-7): its centre line is put in the middle of its plate, and the plate's upper edge,
/// the tracks and the screw holes of one side are mirrored to the other, which loses what it had. Used for a profile
/// that is drawn off its centre line or is uneven by a millimetre or two, e.g. one traced from a drawing.
/// </summary>
public static class EndProfileSymmetry
{
    private const int Bisections = 60;

    /// <summary>
    /// <paramref name="profile"/> made symmetric about the middle of its plate, from the side <paramref name="keep"/>;
    /// null when it has no plate. A track or screw hole on the centre line is kept once.
    /// </summary>
    public static EndProfile? Symmetric(EndProfile profile, ProfileSide keep, double tolerance = Tolerance.Length)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (PlateShape.From(profile) is not { } plate) return null;
        var shift = -(plate.Left + plate.Right) / 2;
        if (plate.Moved(new Vector(shift, 0)) is not { } centred || SymmetricPlate(centred, keep) is not { } symmetric) return null;

        bool IsKept(double x) => keep == ProfileSide.Left ? x < -tolerance : x > tolerance;
        bool IsOnCentre(double x) => Math.Abs(x) <= tolerance;

        var tracks = profile.Tracks.Select(t => t.With(edited => edited.Offset += shift)).ToList();
        var keptTracks = tracks.Where(t => IsKept(t.Offset)).ToList();
        List<EndProfileTrack> newTracks = [.. tracks.Where(t => IsOnCentre(t.Offset)).Select(t => t.With(edited => edited.Offset = 0)),
            .. keptTracks, .. keptTracks.Select(t => t.MirroredX().With(edited => edited.Label = null))];

        var holes = profile.ScrewHoles.Select(h => h with { Center = new(h.Center.X + shift, h.Center.Y) }).ToList();
        var keptHoles = holes.Where(h => IsKept(h.Center.X)).ToList();
        List<ScrewHole> newHoles = [.. holes.Where(h => IsOnCentre(h.Center.X)).Select(h => h with { Center = new(0, h.Center.Y) }),
            .. keptHoles, .. keptHoles.Select(h => h.MirroredX())];

        return profile.With(edited =>
        {
            edited.Plate = symmetric;
            edited.Outline = symmetric.Outline();
            edited.GroundLine = symmetric.GroundLine();
            edited.Tracks = [.. newTracks.OrderBy(t => t.Offset)];
            edited.ScrewHoles = newHoles;
        });
    }

    /// <summary>
    /// The plate of <paramref name="centred"/>, whose middle is on the centre line, with the upper edge of side
    /// <paramref name="keep"/> and its mirror image; null if that isn't a valid plate.
    /// </summary>
    private static PlateShape? SymmetricPlate(PlateShape centred, ProfileSide keep)
    {
        var edge = centred.Edge;
        var atCentre = DistanceAtCentre(edge);
        var half = keep == ProfileSide.Left ? edge.Between(0, atCentre) : edge.Between(atCentre, edge.Length);
        var mirrored = half.Reversed().MirroredX();
        var whole = keep == ProfileSide.Left ? [.. half.Segments, .. mirrored.Segments] : mirrored.Segments.Concat(half.Segments).ToList();
        var segments = whole.Where(s => s.Length > Tolerance.Length).ToList();
        if (segments.Count == 0) return null;
        return PlateShape.TryCreate(segments[0].Start,
            segments.Select(s => s is ArcSegment arc ? PlateSegment.Arc(arc.Center, arc.End) : PlateSegment.Line(s.End)),
            centred.Bottom);
    }

    /// <summary>The distance along the upper edge, which runs from left to right, where it first reaches the centre line.</summary>
    private static double DistanceAtCentre(SegmentPath edge)
    {
        double low = 0, high = edge.Length;
        for (var i = 0; i < Bisections; i++)
        {
            var middle = (low + high) / 2;
            if (edge.PoseAt(middle).Position.X < 0) low = middle;
            else high = middle;
        }
        return high;
    }
}
