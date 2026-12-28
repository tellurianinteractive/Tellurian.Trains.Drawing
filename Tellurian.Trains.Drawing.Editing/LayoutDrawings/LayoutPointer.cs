using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Drawing.Editing.LocalityDrawings;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// What is chosen in a layout drawing and what the pointer does in it: a click chooses a free end (where the next module is
/// joined), a joint or a module, and a drag of any of them, or of the mark of the anchor, moves the whole connected group (HP-5),
/// which snaps to a free end of another group and is joined to it when released. A drag of the group's handle turns it.
/// A click with Ctrl (Cmd) or Shift chooses several modules (HP-6). A drag of a module's floating label moves the label (HP-9). A click on a walking path outside the modules chooses it (HP-18), and one on a zone
/// where there is nothing else chooses the zone, and a drag of it moves it. A corner of the chosen zone is chosen by a click and moved by a drag.
/// </summary>
public sealed class LayoutPointer
{
    private SceneModule? _pressed;
    private Point _from;
    private TurnHandle? _handle;
    private (SceneLabel Label, SceneModule Module)? _label;
    private ZoneReference? _pressedZone;
    private (int Corner, Point Position)? _pressedCorner;

    /// <summary>The module that a range of modules is chosen from: the one last chosen by itself.</summary>
    private int? _rangeFrom;

    /// <summary>The chosen module, placed or not; null also when several are chosen.</summary>
    public int? ModuleId => ModuleIds is [var only] ? only : null;

    /// <summary>The chosen modules (HP-6): a single one, placed or not, or several placed ones.</summary>
    public IReadOnlyList<int> ModuleIds { get; private set; } = [];

    /// <summary>Whether the module groups are shown, so that one can be chosen by its name.</summary>
    public bool ShowsModuleGroups { get; set; } = true;

    /// <summary>The chosen walking path; nothing else is chosen with it.</summary>
    public int? WalkingPathId { get; private set; }

    /// <summary>The chosen zone; nothing else is chosen with it.</summary>
    public ZoneReference? Zone
    {
        get;
        private set
        {
            field = value;
            ZoneCorner = null;
        }
    }

    /// <summary>The chosen corner of the chosen zone, by its index.</summary>
    public int? ZoneCorner { get; private set; }

    /// <summary>The zone being dragged, or reshaped by one of its corners; null when none is.</summary>
    public ZoneReference? MovingZone { get; private set; }

    /// <summary>How far the dragged zone is moved now.</summary>
    public Vector ZoneOffset { get; private set; } = Vector.Zero;

    /// <summary>The area of the dragged zone as it is now; null when none is dragged.</summary>
    public PathDrawing? MovingZoneArea { get; private set; }

    /// <summary>The chosen free end, where the next module is joined.</summary>
    public ExitReference? FreeEnd { get; private set; }

    /// <summary>An end of the chosen joint, where a module can be inserted.</summary>
    public ExitReference? Joint { get; private set; }

    /// <summary>The main line of the group being dragged or turned; null when none is.</summary>
    public int? MovingGroup { get; private set; }

    /// <summary>How the dragged group is moved now.</summary>
    public Transform Movement { get; private set; } = Transform.Identity;

    /// <summary>The handle that a group is being turned by; null when none is.</summary>
    public TurnHandle? Turning => MovingGroup is null ? null : _handle;

    /// <summary>The module whose floating label is being dragged; null when none is.</summary>
    public int? MovingLabel { get; private set; }

    /// <summary>How far the dragged label is moved now.</summary>
    public Vector LabelOffset { get; private set; } = Vector.Zero;

    /// <summary>The ends that the dragged group is joined by when it is released here.</summary>
    public LayoutSnap? Snap { get; private set; }

    /// <summary>How far from the middle of an end its mark is, so that the marks of two ends that meet don't cover each other, in parts of the tolerance.</summary>
    public const double EndMarkOffset = 1;

    /// <summary>How far a corner is dragged before it moves, in parts of the tolerance: less than other things, since a corner is often moved only a little.</summary>
    private const double CornerDragThreshold = 0.25;

    /// <summary>Where the mark of a free end is, for marks of <paramref name="size"/> mm.</summary>
    public static Point MarkOf(SceneEnd end, double size)
    {
        ArgumentNullException.ThrowIfNull(end);
        return end.Pose.Position + end.Pose.Forward * (size * EndMarkOffset);
    }

    /// <summary>Where the mark of a group's anchor module is: a little inside the corner that is uppermost to the left, where no joint mark is.</summary>
    public static Point? AnchorMarkOf(SceneModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return module.Outline is { } outline ? Point.Lerp(outline.Points.MinBy(p => p.X - p.Y), outline.Centroid, 0.06) : null;
    }

    /// <summary>Chooses a module, e.g. in the list; null chooses nothing.</summary>
    public void SelectModule(int? moduleId)
    {
        _rangeFrom = moduleId;
        Choose(moduleId is int id ? [id] : []);
    }

    /// <summary>Chooses exactly <paramref name="moduleIds"/>, e.g. those that were chosen when the drawing was left.</summary>
    public void SelectModules(IReadOnlyList<int> moduleIds)
    {
        ArgumentNullException.ThrowIfNull(moduleIds);
        _rangeFrom = moduleIds.Count > 0 ? moduleIds[^1] : null;
        Choose(moduleIds);
    }

    /// <summary>Chooses a placed module besides those chosen, or no longer when it is one of them (Ctrl or Cmd and a click).</summary>
    public void ToggleModule(LayoutDrawing plan, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Layout.FindEntry(moduleId) is null) return;
        SelectSeveral(ModuleIds.Contains(moduleId) ? ModuleIds.Where(m => m != moduleId) : ModuleIds.Append(moduleId), plan);
        _rangeFrom = moduleId;
    }

    /// <summary>
    /// Chooses the modules from the one last chosen to <paramref name="moduleId"/> in their line (Shift and a click). One in another line is
    /// chosen besides those chosen.
    /// </summary>
    public void SelectModulesTo(LayoutDrawing plan, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Layout.LineOf(moduleId) is not { } line) return;
        var to = line.Entries.FindIndex(e => e.ModuleId == moduleId);
        var from = line.Entries.FindIndex(e => e.ModuleId == _rangeFrom);
        if (from >= 0)
        {
            SelectSeveral(line.Entries.Skip(Math.Min(from, to)).Take(Math.Abs(to - from) + 1).Select(e => e.ModuleId), plan);
            return;
        }
        SelectSeveral(ModuleIds.Append(moduleId), plan);
        _rangeFrom = moduleId;
    }

    /// <summary>Chooses those of <paramref name="moduleIds"/> that are placed, and no free end, since that is for one module to be joined.</summary>
    private void SelectSeveral(IEnumerable<int> moduleIds, LayoutDrawing plan)
    {
        FreeEnd = null;
        Choose([.. moduleIds.Distinct().Where(m => plan.Layout.FindEntry(m) is not null)]);
    }

    private void Choose(IReadOnlyList<int> moduleIds)
    {
        ModuleIds = moduleIds;
        Joint = null;
        if (moduleIds.Count == 0) return;
        WalkingPathId = null;
        Zone = null;
    }

    /// <summary>Chooses a walking path, and nothing else; null chooses nothing.</summary>
    public void SelectWalkingPath(int? id)
    {
        EndDrag();
        WalkingPathId = id;
        Zone = null;
        ModuleIds = [];
        FreeEnd = null;
        Joint = null;
    }

    /// <summary>Chooses a zone, and nothing else; null chooses nothing.</summary>
    public void SelectZone(ZoneReference? zone)
    {
        EndDrag();
        Zone = zone;
        WalkingPathId = null;
        ModuleIds = [];
        FreeEnd = null;
        Joint = null;
    }

    /// <summary>Chooses a corner of the chosen zone, e.g. in the list of its corners; null chooses none.</summary>
    public void SelectZoneCorner(int? corner) => ZoneCorner = Zone is null ? null : corner;

    /// <summary>Chooses a free end; its module isn't chosen, so that the one to be joined can be.</summary>
    public void SelectFreeEnd(ExitReference? exit)
    {
        FreeEnd = exit;
        Joint = null;
        if (exit is null) return;
        if (ModuleIds.Count > 1) ModuleIds = [];
        WalkingPathId = null;
        Zone = null;
    }

    /// <summary>Chooses the joint of <paramref name="exit"/>.</summary>
    public void SelectJoint(ExitReference? exit)
    {
        Joint = exit;
        if (exit is null) return;
        FreeEnd = null;
        ModuleIds = [];
        WalkingPathId = null;
        Zone = null;
    }

    /// <summary>Chooses nothing, and puts a dragged group back.</summary>
    public void Cancel()
    {
        EndDrag();
        ModuleIds = [];
        FreeEnd = null;
        Joint = null;
        WalkingPathId = null;
        Zone = null;
    }

    /// <summary>Lets go of what isn't there any more in <paramref name="scene"/>, e.g. after undo.</summary>
    public void Refresh(LayoutDrawing plan, LayoutScene scene)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        // Several chosen modules are placed ones; a single one stays chosen when it is taken out.
        ModuleIds = [.. ModuleIds.Where(m => ModuleIds.Count > 1 ? plan.Layout.FindEntry(m) is not null : plan.Layout.FindModule(m) is not null)];
        if (scene.FindFreeEnd(FreeEnd) is null) FreeEnd = null;
        if (scene.FindJoint(Joint) is null) Joint = null;
        if (plan.FindWalkingPath(WalkingPathId) is null) WalkingPathId = null;
        if (plan.FindZone(Zone) is not { } zone) Zone = null;
        else if (ZoneCorner >= AreaMeasures.CornersOf(zone.Area).Count) ZoneCorner = null;
    }

    /// <summary>
    /// A press at <paramref name="point"/> with a key that chooses several modules held down: with Shift a range (<see cref="SelectModulesTo"/>), else one more
    /// or less (<see cref="ToggleModule"/>). Nothing is dragged by it, and the marks on the modules aren't in its way; where no module is, nothing changes.
    /// </summary>
    public void DownForSeveral(LayoutDrawing plan, LayoutScene scene, Point point, bool isRange)
    {
        ArgumentNullException.ThrowIfNull(scene);
        EndDrag();
        if ((scene.LabelAt(point)?.ModuleId ?? scene.ModuleAt(point)?.Id) is not int id) return;
        if (isRange) SelectModulesTo(plan, id);
        else ToggleModule(plan, id);
    }

    /// <summary>A press at <paramref name="point"/>: marks within <paramref name="tolerance"/> mm come before the modules under them, and the corners of the chosen zone before all.</summary>
    public void Down(LayoutDrawing plan, LayoutScene scene, Point point, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        EndDrag();
        if (plan.FindZone(Zone) is { } chosen && CornerAt(chosen.Area, point, tolerance) is { } corner)
        {
            ZoneCorner = corner.Corner;
            _pressedZone = chosen.Reference;
            _pressedCorner = corner;
            _from = point;
            return;
        }
        var end = scene.FreeEnds.Select(e => (Mark: (object)e, Distance: MarkOf(e, tolerance).DistanceTo(point)));
        var joint = scene.Joints.Select(j => (Mark: (object)j, Distance: j.Pose.Position.DistanceTo(point)));
        var anchor = plan.Anchors.Select(a => scene.Find(a.ModuleId)).OfType<SceneModule>().Where(m => m.Outline is not null)
            .Select(m => (Mark: (object)m, Distance: AnchorMarkOf(m)!.Value.DistanceTo(point)));
        var handle = TurnHandle.Of(plan, scene, tolerance).Select(h => (Mark: (object)h, Distance: h.Grip.DistanceTo(point)));
        _from = point;
        switch (end.Concat(joint).Concat(handle).Concat(anchor).Where(m => m.Distance <= tolerance).OrderBy(m => m.Distance).Select(m => m.Mark).FirstOrDefault())
        {
            case SceneEnd free:
                SelectFreeEnd(free.Exit);
                _pressed = scene.Find(free.Exit.ModuleId);
                return;
            case SceneJoint joined:
                SelectJoint(joined.Check.First);
                _pressed = scene.Find(joined.Check.First.ModuleId);
                return;
            case TurnHandle turned:
                SelectModule(turned.Module.Id);
                _pressed = turned.Module;
                _handle = turned;
                return;
            case SceneModule placedBy:
                SelectModule(placedBy.Id);
                _pressed = placedBy;
                return;
        }
        if (scene.LabelAt(point) is { } label && scene.Find(label.ModuleId) is { } labelled)
        {
            SelectModule(label.ModuleId);
            _label = (label, labelled);
            return;
        }
        if (ShowsModuleGroups && scene.ModuleGroupAt(point) is { } group)
        {
            SelectModules([.. group.Modules.Select(m => m.Id)]);
            return;
        }
        if (plan.WalkingPathAt(scene, point, tolerance) is { } path)
        {
            SelectWalkingPath(path.Id);
            return;
        }
        if (scene.ModuleAt(point) is not { } module)
        {
            Cancel();
            if (plan.ZoneAt(point) is not { } zone) return;
            SelectZone(zone.Reference);
            _pressedZone = zone.Reference;
            return;
        }
        SelectModule(module.Id);
        _pressed = module;
    }

    /// <summary>The pointer is moved to <paramref name="point"/>; with a module or a mark pressed, its group follows, or turns by its handle, when it has moved more than <paramref name="tolerance"/> mm.</summary>
    /// <returns>Whether there is something else to show.</returns>
    public bool Move(LayoutDrawing plan, LayoutScene scene, Point point, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        if (_pressedZone is { } pressedZone)
        {
            var dragged = point - _from;
            if (MovingZone is null && dragged.Length <= (_pressedCorner is null ? tolerance : tolerance * CornerDragThreshold)) return false;
            if (plan.FindZone(pressedZone) is not { } zone) return false;
            if (_pressedCorner is { } corner)
            {
                // Where the zone would be too narrow, it stays as it last was.
                if (AreaMeasures.WithCornerAt(zone.Area, corner.Corner, corner.Position + dragged) is not { } reshaped) return false;
                MovingZoneArea = reshaped;
            }
            else
            {
                ZoneOffset = dragged;
                MovingZoneArea = ZoneCommands.Moved(zone.Area, dragged);
            }
            MovingZone = pressedZone;
            return true;
        }
        if (_label is { } label)
        {
            var moved = point - _from;
            if (MovingLabel is null && moved.Length <= tolerance) return false;
            MovingLabel = label.Label.ModuleId;
            LabelOffset = moved;
            return true;
        }
        if (_pressed is null) return false;
        var offset = point - _from;
        if (MovingGroup is null && (offset.Length <= tolerance || LayoutPlanCommands.AnchorOf(plan, _pressed.Id) is not { IsLocked: false })) return false;
        MovingGroup = _pressed.Group;
        if (_handle is { } handle)
        {
            Movement = handle.Turn(_from, point);
            return true;
        }
        Snap = scene.Snap(_pressed.Group, offset, 2 * tolerance);
        Movement = Snap?.Movement ?? new Transform(Angle.Zero, offset);
        return true;
    }

    /// <summary>The pointer is released: the command that makes the drag, or null when nothing was dragged.</summary>
    public IEditCommand<LayoutDrawing>? Up()
    {
        var command = MovingZone is { } reshaped && _pressedCorner is not null && MovingZoneArea is { } area ? ZoneCommands.SetArea(reshaped, area)
            : MovingZone is { } zone ? ZoneCommands.Move(zone, ZoneOffset)
            : _label is { } label ? (MovingLabel is null ? null : LayoutPlanCommands.PlaceLabel(label.Label.ModuleId, label.Module.Placement.Inverse().Apply(label.Label.Box.Center + LabelOffset)))
            : _pressed is null || MovingGroup is null ? null
            : _handle is { } handle ? LayoutPlanCommands.TurnGroup(_pressed.Id, Movement.Rotation, handle.Centre)
            : Snap is { } snap ? LayoutPlanCommands.Join(snap.Moving, snap.Stationary)
            : LayoutPlanCommands.MoveGroup(_pressed.Id, Movement.Translation);
        EndDrag();
        return command;
    }

    /// <summary>The corner of <paramref name="area"/> nearest <paramref name="point"/>, within <paramref name="tolerance"/> mm; null when there is none.</summary>
    private static (int Corner, Point Position)? CornerAt(PathDrawing area, Point point, double tolerance) =>
        AreaMeasures.CornersOf(area).Select((position, i) => ((int Corner, Point Position)?)(i, position))
            .Where(c => c!.Value.Position.DistanceTo(point) <= tolerance)
            .MinBy(c => c!.Value.Position.DistanceTo(point));

    private void EndDrag()
    {
        _pressed = null;
        _handle = null;
        _label = null;
        _pressedZone = null;
        _pressedCorner = null;
        MovingZone = null;
        ZoneOffset = Vector.Zero;
        MovingZoneArea = null;
        MovingLabel = null;
        LabelOffset = Vector.Zero;
        MovingGroup = null;
        Movement = Transform.Identity;
        Snap = null;
    }
}
