using System.Runtime.CompilerServices;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// A module's floating label in a layout drawing (HP-9): a frame with its name, upright in the locality, of the size the
/// layout drawing gives, and a line from it to the module.
/// </summary>
/// <param name="ModuleId">The placed module.</param>
/// <param name="Text">The name, and the line under it.</param>
/// <param name="Box">The frame, in the locality's coordinates.</param>
/// <param name="Anchor">Where the line from the frame meets the module: the middle of its track, or else of its outline.</param>
/// <param name="TitleSize">The height of the name, mm; the line under it is smaller.</param>
/// <param name="IsPlacedByHand">Whether the planner has put it where it is.</param>
/// <param name="Overlaps">Whether it covers a module, an obstacle, a wall or another label: no free place was found, or it was put there.</param>
public sealed record SceneLabel(int ModuleId, ModuleNameText Text, BoundingBox Box, Point Anchor, double TitleSize, bool IsPlacedByHand, bool Overlaps)
{
    /// <summary>The height of the line under the name, mm.</summary>
    public double SubtitleSize => TitleSize * ModuleNameLabel.SubtitlePerTitleSize;

    /// <summary>The centre of the name.</summary>
    public Point Title => Text.Subtitle is null
        ? Box.Center
        : new(Box.Center.X, Box.Max.Y - TitleSize * LayoutLabels.PaddingPerTitleSize - TitleSize / 2);

    /// <summary>The centre of the line under the name; null when there is none.</summary>
    public Point? Subtitle => Text.Subtitle is null ? null : new(Box.Center.X, Box.Min.Y + TitleSize * LayoutLabels.PaddingPerTitleSize + SubtitleSize / 2);

    /// <summary>The label moved by <paramref name="offset"/>, as while it is dragged.</summary>
    public SceneLabel MovedBy(Vector offset) => this with { Box = new(Box.Min + offset, Box.Max + offset) };
}

/// <summary>
/// Where the modules' names are written in a layout drawing (HP-9). A name is written on its module when it can be read
/// there: inside the module and at least <see cref="ReadableTitleSize"/> high. Otherwise, or when the planner chooses, it
/// is written in a floating label (<see cref="SceneLabel"/>) of the layout drawing's label size. A label the planner hasn't
/// put anywhere is placed beside its module, at the nearest place where it covers no module, operator space, obstacle,
/// no-go zone or other label and is inside the walls; those put by hand are placed first, as they are.
/// </summary>
public static class LayoutLabels
{
    /// <summary>The smallest height of a name on a module that can be read among the other modules, mm.</summary>
    public const double ReadableTitleSize = 40;

    /// <summary>Half the sleeper length of a track without a known gauge, mm.</summary>
    public const double DefaultTrackHalfWidth = 20;

    /// <summary>The space between the frame and the text, relative to the name's height.</summary>
    public const double PaddingPerTitleSize = 0.3;

    /// <summary>How many directions around a module a label is tried in.</summary>
    private const int Directions = 16;

    /// <summary>How many steps away from a module a label is tried at, each as long as the label is high.</summary>
    private const int Rings = 40;

    /// <summary>
    /// What is worked out once per module: a layout drawing is edited by commands that share the modules that don't change,
    /// and the scene is worked out anew after each.
    /// </summary>
    private static readonly ConditionalWeakTable<Module, Remembered> Memory = new();

    private sealed class Remembered
    {
        public OnModuleAt? OnModule { get; set; }
        public Point? Anchor { get; set; }
        public bool HasAnchor { get; set; }
    }

    private sealed record OnModuleAt(Angle Rotation, ModuleNamePlacement? Placement);

    /// <summary>
    /// Where the name of <paramref name="module"/> is written on it: along its track, upright as the module is turned in
    /// the locality; null when it has no name.
    /// </summary>
    public static ModuleNamePlacement? OnModule(SceneModule module, Func<Guid, EndProfile?> endProfiles)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(endProfiles);
        var placed = module.Placed.Module;
        var remembered = Memory.GetOrCreateValue(placed);
        var rotation = module.Placement.Rotation;
        if (remembered.OnModule is { } known && known.Rotation == rotation) return known.Placement;
        var placement = Place(placed, rotation, endProfiles);
        remembered.OnModule = new(rotation, placement);
        return placement;
    }

    private static ModuleNamePlacement? Place(Module module, Angle rotation, Func<Guid, EndProfile?> endProfiles)
    {
        if (ModuleNameLabel.Text(module) is not { } text) return null;
        var drawing = module.Drawing;
        var gauge = drawing.Exits.Select(e => e.EndProfileFrom(endProfiles)?.Tracks.FirstOrDefault()?.WidestGauge).FirstOrDefault(g => g is not null);
        return ModuleNameLabel.Place(drawing, text, rotation, gauge is { } g ? TrackCrossSection.SleeperLength(g) / 2 : DefaultTrackHalfWidth);
    }

    /// <summary>Whether the name of a module, written on it as <paramref name="onModule"/> says, is written in a floating label instead.</summary>
    public static bool Floats(PlacedModule placed, ModuleNamePlacement onModule)
    {
        ArgumentNullException.ThrowIfNull(placed);
        return placed.LabelPlacement switch
        {
            ModuleLabelPlacement.OnModule => false,
            ModuleLabelPlacement.Floating => true,
            _ => !onModule.IsInside || onModule.TitleSize < ReadableTitleSize,
        };
    }

    /// <summary>How large the name of a module group is, relative to those of the modules.</summary>
    public const double GroupTitlePerLabelSize = 1.5;

    /// <summary>The floating labels of <paramref name="modules"/>, placed.</summary>
    public static IReadOnlyList<SceneLabel> Of(LayoutDrawing plan, IReadOnlyList<SceneModule> modules) => WithGroups(plan, modules).Labels;

    /// <summary>The floating labels of <paramref name="modules"/>, and the module groups (HP-25), each with its name in a label beside it, placed after the others.</summary>
    public static (IReadOnlyList<SceneLabel> Labels, IReadOnlyList<SceneModuleGroup> Groups) WithGroups(LayoutDrawing plan, IReadOnlyList<SceneModule> modules)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(modules);
        var size = plan.Settings.LabelSize > 0 ? plan.Settings.LabelSize : LayoutDrawingSettings.DefaultLabelSize;
        var floating = modules
            .Select(m => (Module: m, OnModule: OnModule(m, plan.Layout.FindEndProfile)))
            .Where(m => m.OnModule is { } on && Floats(m.Module.Placed, on))
            .Select(m => m.Module)
            .ToList();
        var groups = plan.Layout.ModuleGroups
            .Select(g => (Group: g, Modules: (IReadOnlyList<SceneModule>)[.. g.ModuleIds.Select(id => modules.FirstOrDefault(m => m.Id == id)).OfType<SceneModule>()]))
            .Where(g => g.Modules.Count > 0)
            .ToList();
        if (floating.Count == 0 && groups.Count == 0) return ([], []);

        var obstacles = Obstacles(plan, modules);
        var walls = plan.Locality.Outline.Tessellate(Tolerance.AreaChord);
        var labels = new List<SceneLabel>();
        var groupLabels = new List<SceneLabel>();
        bool IsFree(BoundingBox box) => IsInside(box, walls) && !obstacles.Any(o => Overlaps(box, o)) && !labels.Concat(groupLabels).Any(l => l.Box.Intersects(box));
        SceneLabel Placed(int moduleId, ModuleNameText text, double titleSize, Point anchor, BoundingBox beside)
        {
            var (width, height) = Extent(text, titleSize);
            var candidates = Candidates(beside, width, height).Select(c => Box(c, width, height));
            var free = candidates.Cast<BoundingBox?>().FirstOrDefault(b => IsFree(b!.Value));
            return new(moduleId, text, free ?? candidates.First(), anchor, titleSize, IsPlacedByHand: false, Overlaps: free is null);
        }
        // Those put by hand first, as they are, so that the others are placed around them.
        foreach (var module in floating.OrderBy(m => m.Placed.LabelPosition is null))
        {
            var text = ModuleNameLabel.Text(module.Placed.Module)!;
            var anchor = AnchorOf(module);
            if (module.Placed.LabelPosition is { } byHand)
            {
                var (width, height) = Extent(text, size);
                var box = Box(module.Placement.Apply(byHand), width, height);
                labels.Add(new(module.Id, text, box, anchor, size, IsPlacedByHand: true, Overlaps: !IsFree(box)));
                continue;
            }
            labels.Add(Placed(module.Id, text, size, anchor, module.Outline?.Bounds ?? new BoundingBox(anchor, anchor)));
        }
        foreach (var group in groups)
        {
            // Beside its middle module, since a long or curved group has much else inside its bounds.
            var middle = group.Modules[group.Modules.Count / 2];
            var anchor = AnchorOf(middle);
            groupLabels.Add(Placed(middle.Id, new(group.Group.Name, null), size * GroupTitlePerLabelSize, anchor, middle.Outline?.Bounds ?? new BoundingBox(anchor, anchor)));
        }
        return (labels, [.. groups.Zip(groupLabels, (g, label) => new SceneModuleGroup(g.Group, g.Modules, label))]);
    }

    private static BoundingBox Box(Point centre, double width, double height) =>
        new(new(centre.X - width / 2, centre.Y - height / 2), new(centre.X + width / 2, centre.Y + height / 2));

    /// <summary>The width and height of the frame of a label with <paramref name="text"/>, with a name <paramref name="size"/> mm high.</summary>
    public static (double Width, double Height) Extent(ModuleNameText text, double size)
    {
        ArgumentNullException.ThrowIfNull(text);
        var padding = size * PaddingPerTitleSize;
        var subtitle = size * ModuleNameLabel.SubtitlePerTitleSize;
        var width = Math.Max(text.Title.Length * size, (text.Subtitle?.Length ?? 0) * subtitle) * ModuleNameLabel.CharacterWidthPerSize;
        var height = size + (text.Subtitle is null ? 0 : size * ModuleNameLabel.MarginPerTitleSize + subtitle);
        return (width + 2 * padding, height + 2 * padding);
    }

    /// <summary>Where the line from a module's label meets the module, in the locality's coordinates.</summary>
    public static Point AnchorOf(SceneModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        var remembered = Memory.GetOrCreateValue(module.Placed.Module);
        if (!remembered.HasAnchor)
        {
            remembered.Anchor = ModuleTrackPath.Of(module.Placed.Module.Drawing) is { } path ? path.PoseAt(path.Length / 2).Position : null;
            remembered.HasAnchor = true;
        }
        if (remembered.Anchor is { } middle) return module.Placement.Apply(middle);
        return module.Outline?.Centroid ?? module.Placement.Apply(Point.Origin);
    }

    /// <summary>
    /// The centres to try, nearest first: rings around the module's bounds, the
    /// first just clear of them and each further one a label's height further out.
    /// </summary>
    private static IEnumerable<Point> Candidates(BoundingBox bounds, double width, double height)
    {
        for (var ring = 0; ring < Rings; ring++)
        {
            var (across, along) = (bounds.Width / 2 + width / 2 + ring * height, bounds.Height / 2 + height / 2 + ring * height);
            for (var d = 0; d < Directions; d++)
            {
                // Above first, then alternately to either side of it, so that labels tend to be above their modules.
                var step = (d + 1) / 2 * (d % 2 == 0 ? -1 : 1);
                var direction = Vector.FromAngle(new(90 + step * 360.0 / Directions));
                yield return bounds.Center + new Vector(direction.X * across, direction.Y * along);
            }
        }
    }

    /// <summary>What a label must not cover: the modules, their operator spaces, and the locality's obstacles and no-go zones.</summary>
    private static List<Polyline> Obstacles(LayoutDrawing plan, IReadOnlyList<SceneModule> modules) =>
    [
        .. modules.Select(m => m.Outline).OfType<Polyline>(),
        .. modules.SelectMany(m => m.Placed.Module.Drawing.OperatorSpaces.Select(s => s.Area.Tessellate(Tolerance.AreaChord).Placed(m.Placement))),
        .. plan.Locality.Obstacles.Select(o => o.Area.Tessellate(Tolerance.AreaChord)),
        .. plan.Locality.NoGoZones.Select(z => z.Area.Tessellate(Tolerance.AreaChord)),
    ];

    private static Polyline Frame(BoundingBox box) =>
        new([box.Min, new(box.Max.X, box.Min.Y), box.Max, new(box.Min.X, box.Max.Y)], isClosed: true);

    /// <summary>Whether <paramref name="box"/> is inside the walls; with no walls drawn, it is.</summary>
    private static bool IsInside(BoundingBox box, Polyline walls) =>
        walls.Points.Count < 3 || (Frame(box).Points.All(walls.Contains) && !Measure.Intersects(Frame(box), walls));

    /// <summary>Whether <paramref name="box"/> and <paramref name="shape"/> cover each other anywhere.</summary>
    public static bool Overlaps(BoundingBox box, Polyline shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (!box.Intersects(shape.Bounds)) return false;
        var frame = Frame(box);
        return shape.Points.Any(box.Contains) || frame.Points.Any(shape.Contains) || Measure.Intersects(frame, shape);
    }
}
