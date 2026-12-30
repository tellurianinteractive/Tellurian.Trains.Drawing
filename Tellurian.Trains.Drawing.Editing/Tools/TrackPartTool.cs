using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.Modules;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Tools;

/// <summary>
/// Marks a part of a track (spec MD-8) without changing the document: click where it starts and where it ends on the same
/// track, or drag between the two places. The places snap to the track's points and to where other tracks end on it, and are
/// else whole millimetres along it; without snapping (Alt) they are where the pointer is. The part stays marked until another
/// is, or the tool is cancelled.
/// </summary>
/// <param name="document">The module being edited.</param>
public sealed class TrackPartTool(EditorDocument<ModuleFileContent> document) : ITool
{
    private (int TrackId, double At)? _start;
    private Point _pressedAt;

    /// <summary>The part marked, following the pointer while its end is being chosen.</summary>
    public TrackPart? Part { get; private set; }

    /// <summary>Whether the start is chosen and the end isn't yet.</summary>
    public bool IsMarking => _start is not null;

    /// <summary>Marks the part between two distances along its track, e.g. when they are typed; an impossible one changes nothing.</summary>
    public void Mark(int trackId, double from, double to)
    {
        if (from >= to || TrackParts.Between(Drawing, trackId, from, to) is not { } part) return;
        _start = null;
        Part = part;
    }

    /// <summary>Drops what is marked if the track isn't there any more, or not as long; for when the document has changed.</summary>
    public void Revalidate()
    {
        if (_start is { } start && TrackParts.PathOf(Drawing, start.TrackId) is null) Cancel();
        if (Part is { } part && (TrackParts.PathOf(Drawing, part.TrackId) is not { } path || part.To > path.Length + Tolerance.Length)) Cancel();
    }

    public void PointerDown(ToolPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);
        if (pointer.Button != PointerButton.Primary) return;
        if (_start is not null)
        {
            Finish(pointer);
            return;
        }
        var nearest = Drawing.TrackElements
            .Select(e => (e.Id, Path: TrackParts.PathOf(Drawing, e.Id)))
            .Where(t => t.Path is not null)
            .Select(t => (t.Id, Path: t.Path!, Distance: t.Path!.Project(pointer.World).Pose.Position.DistanceTo(pointer.World)))
            .Where(t => t.Distance <= pointer.Tolerance)
            .OrderBy(t => t.Distance)
            .FirstOrDefault();
        if (nearest.Path is null) return;
        _start = (nearest.Id, DistanceAlong(nearest.Id, nearest.Path, pointer));
        _pressedAt = pointer.World;
        Part = null;
    }

    public void PointerMove(ToolPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);
        if (_start is { } start) Part = PartTo(start, pointer);
    }

    /// <summary>Released away from where it was pressed, it was a drag, which ends the part; else a click follows.</summary>
    public void PointerUp(ToolPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);
        if (_start is not null && pointer.World.DistanceTo(_pressedAt) > pointer.Tolerance) Finish(pointer);
    }

    public bool KeyDown(string key)
    {
        if (key != "Escape" || (_start is null && Part is null)) return false;
        Cancel();
        return true;
    }

    public void Cancel()
    {
        _start = null;
        Part = null;
    }

    private ModuleDrawing Drawing => document.Current.Module.Drawing;

    /// <summary>Ends the part at the pointer; too short a part leaves the start chosen.</summary>
    private void Finish(ToolPointer pointer)
    {
        if (_start is not { } start) return;
        Part = PartTo(start, pointer);
        if (Part is not null) _start = null;
    }

    private TrackPart? PartTo((int TrackId, double At) start, ToolPointer pointer) =>
        TrackParts.PathOf(Drawing, start.TrackId) is { } path
            ? TrackParts.Between(Drawing, start.TrackId, start.At, DistanceAlong(start.TrackId, path, pointer))
            : null;

    private double DistanceAlong(int trackId, SegmentPath path, ToolPointer pointer)
    {
        var at = path.Project(pointer.World).Distance;
        if (pointer.IsSnapSuppressed) return at;
        var ends = Drawing.TrackElements.Where(e => e.Id != trackId).SelectMany(e => e.Routes()).SelectMany(r => new[] { r.Start, r.End })
            .Select(end => (End: end, On: path.Project(end)))
            .Where(p => p.On.Pose.Position.IsCloseTo(p.End, ModuleGeometry.CornerTolerance))
            .Select(p => p.On.Distance);
        var along = 0.0;
        var points = path.Segments.Select(s => along += s.Length).Prepend(0).ToList();
        var places = points.Concat(ends).Where(place => Math.Abs(place - at) <= pointer.Tolerance).ToList();
        return places.Count > 0 ? places.MinBy(place => Math.Abs(place - at)) : Math.Round(at);
    }
}
