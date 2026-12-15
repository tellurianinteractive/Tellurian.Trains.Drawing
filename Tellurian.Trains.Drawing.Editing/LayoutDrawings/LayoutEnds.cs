using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// The ends that the modules of a layout drawing are joined by. A module imported from a CAD file has end plates where its tracks
/// reach the edge, but no end profiles until the user has given them. It can be joined there all the same, and how the tracks
/// line up is checked instead. In the model a joinable end is a <see cref="ModuleExit"/>, so each such end plate gets one.
/// </summary>
public static class LayoutEnds
{
    /// <summary>The cosine of the largest angle from straight left or right that an end counts as being to that side, 60°.</summary>
    private const double SidewaysCosine = 0.5;

    extension(LayoutDrawingContent layout)
    {
        /// <summary>Gives every module of the layout the ends that its end plates have tracks for. The modules are changed, so this is for a layout just read.</summary>
        public void CompleteEnds()
        {
            foreach (var placed in layout.Modules) placed.Module.CompleteEnds();
        }
    }

    extension(Module module)
    {
        /// <summary>Makes each end plate that tracks reach an end to join by, and tells which are the left and right ends when that isn't known.</summary>
        public void CompleteEnds()
        {
            if (!module.HasDrawing) return;
            var drawing = module.Drawing;
            var added = drawing.EndPlates.Where(p => !drawing.Exits.Any(e => e.PlateId == p.Id)).Select(p => EndOn(drawing, p)).OfType<ModuleExit>().ToList();
            var open = added.Concat(drawing.Exits.Where(e => e.Direction == ExitSide.Undefined)).ToList();
            if (added.Count == 0 && HasBothSides(drawing.Exits)) return;
            // The main ends: those furthest to the left and to the right, the straightest first.
            if (!drawing.Exits.Any(e => e.Direction == ExitSide.Left) && open.MinBy(Sideways) is { } left && (open.Count > 1 || Sideways(left) < 0))
            {
                left.Direction = ExitSide.Left;
                open.Remove(left);
            }
            if (!drawing.Exits.Any(e => e.Direction == ExitSide.Right) && open.MaxBy(Sideways) is { } right)
            {
                right.Direction = ExitSide.Right;
                open.Remove(right);
            }
            foreach (var exit in open.Where(added.Contains))
                exit.Direction = Sideways(exit) >= SidewaysCosine ? ExitSide.Right : Sideways(exit) <= -SidewaysCosine ? ExitSide.Left : exit.Pose.Forward.Y > 0 ? ExitSide.Up : ExitSide.Down;
            foreach (var exit in added.OrderBy(e => open.Contains(e)).ThenBy(e => e.Direction))
            {
                exit.Label = ModuleEnds.FreeLabel(drawing);
                drawing.Exits.Add(exit);
            }
        }

        /// <summary>
        /// A copy of the module with the ends that a layout drawing joins it by (<see cref="CompleteEnds(Module)"/>), so that
        /// the module editor shows every end with the label it is called by in layout drawings.
        /// </summary>
        public Module WithAllEnds()
        {
            var copy = module.Copy();
            copy.CompleteEnds();
            return copy;
        }

        /// <summary>Takes away what <see cref="CompleteEnds(Module)"/> added, for the module editor, where the user gives the plates their end profiles.</summary>
        public void RemoveAddedEnds()
        {
            if (!module.HasDrawing) return;
            var drawing = module.Drawing;
            drawing.Exits = [.. drawing.Exits.Where(e => e.EndProfile is not null || e.PlateId is not int id || drawing.EndPlate(id) is not { IsInternal: false })];
        }
    }

    private static bool HasBothSides(IEnumerable<ModuleExit> exits) =>
        exits.Any(e => e.Direction == ExitSide.Left) && exits.Any(e => e.Direction == ExitSide.Right);

    /// <summary>How much an end faces right, from -1, straight left, to 1.</summary>
    private static double Sideways(ModuleExit exit) => exit.Pose.Forward.X;

    /// <summary>The end at <paramref name="plate"/>; null when no track reaches it.</summary>
    private static ModuleExit? EndOn(ModuleDrawing drawing, ModuleEndPlate plate)
    {
        var exit = new ModuleExit { Label = string.Empty, PlateId = plate.Id, Pose = plate.Pose };
        return TrackAlignment.TracksAt(drawing, exit, profile: null).Count == 0 ? null : exit;
    }
}

/// <summary>Why a module can't be put somewhere in a layout drawing.</summary>
public enum PlacingObstacle
{
    /// <summary>No track reaches an end of the module <see cref="PlacingProblem.ModuleId"/>.</summary>
    NoEnds,

    /// <summary>Everything the module could be joined to is taken.</summary>
    NoFreeEnd,

    /// <summary>The module has one end only, and would be between two others.</summary>
    OneEnd,

    /// <summary>The place is in what follows the module itself.</summary>
    OwnBranch,

    /// <summary>It would be joined by the ends for branches on both modules.</summary>
    TwoBranchEnds,
}

/// <summary>Why a module can't be put somewhere, and which module that is due to.</summary>
public sealed record PlacingProblem(PlacingObstacle Obstacle, int ModuleId)
{
    /// <summary>Why <paramref name="moduleId"/> can't be joined to <paramref name="neighbours"/>, the modules on either side of the place.</summary>
    public static PlacingProblem Of(LayoutDrawing plan, int moduleId, params IReadOnlyList<int> neighbours)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(neighbours);
        var joints = LayoutJoints.Of(plan.Layout);
        foreach (var id in neighbours.Prepend(moduleId))
            if (joints.Exits(id).Count == 0) return new(PlacingObstacle.NoEnds, id);
        if (neighbours.Count > 1 && joints.Exits(moduleId).Count == 1) return new(PlacingObstacle.OneEnd, moduleId);
        var attachments = LayoutAttachments.Of(plan);
        if (neighbours.Any(n => attachments.Follows(n, moduleId))) return new(PlacingObstacle.OwnBranch, moduleId);
        if (neighbours is [var only] && joints.FreeExits(only).Count == 0) return new(PlacingObstacle.NoFreeEnd, only);
        return new(PlacingObstacle.TwoBranchEnds, moduleId);
    }
}
