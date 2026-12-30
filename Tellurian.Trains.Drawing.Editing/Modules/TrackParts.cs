using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// Divides a track where the user says, also where nothing meets it (spec MD-8): the marked part becomes a track element of
/// its own, joined end to end with what is left on either side of it.
/// </summary>
public static class TrackParts
{
    /// <summary>The shortest part, and the shortest piece left beside one, mm; anything shorter is taken into the part.</summary>
    public const double MinLength = 1;

    /// <summary>The centre line of track <paramref name="trackId"/>, of lines or arcs; null when it is no such track.</summary>
    public static SegmentPath? PathOf(ModuleDrawing drawing, int trackId)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing.TrackElements.FirstOrDefault(e => e.Id == trackId) is FlexTrack track ? track.Path.ToPath() : null;
    }

    /// <summary>
    /// The part between two distances along track <paramref name="trackId"/>, in either order, kept on the track and reaching
    /// its end where less than <see cref="MinLength"/> would be left; null when there is no such track or the part is too short.
    /// </summary>
    public static TrackPart? Between(ModuleDrawing drawing, int trackId, double a, double b)
    {
        if (PathOf(drawing, trackId) is not { } path) return null;
        var from = Math.Clamp(Math.Min(a, b), 0, path.Length);
        var to = Math.Clamp(Math.Max(a, b), 0, path.Length);
        if (from < MinLength) from = 0;
        if (path.Length - to < MinLength) to = path.Length;
        return to - from < MinLength ? null : new(trackId, from, to);
    }

    /// <summary>
    /// <paramref name="drawing"/> with the track divided at the ends of <paramref name="part"/>. The part keeps the track's id
    /// and gets <paramref name="stationTrackId"/>; what is left keeps the station track it had, unless that is the part's, as
    /// it is then outside it. Null when the part isn't on a track.
    /// </summary>
    internal static ModuleDrawing? Divided(ModuleDrawing drawing, TrackPart part, int? stationTrackId)
    {
        if (Between(drawing, part.TrackId, part.From, part.To) is not { } within || PathOf(drawing, part.TrackId) is not { } path) return null;
        var track = (FlexTrack)drawing.TrackElements.First(e => e.Id == part.TrackId);
        var (hasBefore, hasAfter) = (within.From > 0, within.To < path.Length);

        FlexTrack Piece(double from, double to, bool isPart) => track.With(piece =>
        {
            if (hasBefore || hasAfter)
            {
                piece.Path = PathDrawing.From(path.Between(from, to));
                piece.IsGenerated = false;
                piece.IsFutureExtension = track.IsFutureExtension && (from <= 0 || to >= path.Length);
            }
            if (isPart) piece.StationTrackId = stationTrackId;
            else
            {
                piece.Id = 0;
                if (piece.StationTrackId == stationTrackId) piece.StationTrackId = null;
            }
        });

        var pieces = new List<TrackElement>();
        if (hasBefore) pieces.Add(Piece(0, within.From, isPart: false));
        pieces.Add(Piece(within.From, within.To, isPart: true));
        if (hasAfter) pieces.Add(Piece(within.To, path.Length, isPart: false));
        return drawing.With(edited =>
        {
            edited.TrackElements = [.. edited.TrackElements.SelectMany(e => e.Id == track.Id ? pieces : [e])];
            edited.NumberTrackElements();
        });
    }
}
