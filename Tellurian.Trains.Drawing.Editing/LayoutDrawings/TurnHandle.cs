using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>The handle that a connected group is turned by (HP-5): it stands out from the group's anchor module, around whose middle the group turns.</summary>
/// <param name="Module">The anchor module.</param>
/// <param name="Centre">What the group turns around: the middle of the anchor module.</param>
/// <param name="Grip">Where the handle is dragged.</param>
public sealed record TurnHandle(SceneModule Module, Point Centre, Point Grip)
{
    /// <summary>How far out from the module's side the grip is, in parts of the tolerance: further out than the mark of a free end.</summary>
    private const double GripOffset = 3;

    /// <summary>The angles that a turned module is held to, degrees, since most stand along the walls or at an even angle to them.</summary>
    private const double HoldStep = 15;

    /// <summary>How near to such an angle it is held, degrees.</summary>
    private const double HoldWithin = 3;

    /// <summary>The handles of the groups of <paramref name="plan"/> that can be turned, i.e. that aren't locked, for marks pointed at within <paramref name="tolerance"/> mm.</summary>
    public static IEnumerable<TurnHandle> Of(LayoutDrawing plan, LayoutScene scene, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        foreach (var anchor in plan.Anchors.Where(a => !a.IsLocked))
        {
            if (scene.Find(anchor.ModuleId) is not { Outline: { } outline } module) continue;
            var centre = outline.Bounds.Center;
            // Out from a long side, since the module's neighbours are at its ends.
            var outwards = Vector.FromAngle(module.Placement.Rotation + Angle.Quarter);
            var side = outline.Points.Max(p => (p - centre).Dot(outwards));
            yield return new(module, centre, centre + outwards * (side + GripOffset * tolerance));
        }
    }

    /// <summary>The movement of the group when the handle is dragged from <paramref name="from"/> to <paramref name="to"/>: to a whole degree, held to every 15°.</summary>
    public Transform Turn(Point from, Point to)
    {
        var wanted = (Module.Placement.Rotation + (to - Centre).Direction - (from - Centre).Direction).Signed.Degrees;
        var held = Math.Round(wanted / HoldStep) * HoldStep;
        var heading = new Angle(Math.Abs(wanted - held) <= HoldWithin ? held : Math.Round(wanted));
        var angle = (heading - Module.Placement.Rotation).Signed;
        return new Transform(Angle.Zero, -Centre.AsVector).Then(new(angle, Centre.AsVector));
    }
}
