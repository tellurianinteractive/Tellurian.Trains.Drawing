using System.Runtime.CompilerServices;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// How two module ends fit when they are joined (HP-11), worked out by the shared model once for each pair of ends, since the
/// end profiles take a while to compare and the modules aren't changed while they are placed.
/// </summary>
public static class LayoutFit
{
    private static readonly ConditionalWeakTable<Module, ConditionalWeakTable<Module, Dictionary<string, JointCheck?>>> Known = [];

    /// <summary>
    /// The joint between two ends as the shared model works it out, without what is decided for it and with the step in
    /// height of the drawings only; null when a module isn't there.
    /// </summary>
    public static JointCheck? Check(LayoutDrawingContent layout, ExitReference first, ExitReference second)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (layout.FindModule(first.ModuleId) is not { } a || layout.FindModule(second.ModuleId) is not { } b) return null;
        // By the modules as objects: a changed module is another one.
        var known = Known.GetOrCreateValue(a.Module).GetOrCreateValue(b.Module);
        var key = $"{first}|{second}|{layout.RailSystem}|{layout.PermitsTwoRailCompatibleModules}|{layout.FitTolerances}";
        if (known.TryGetValue(key, out var check)) return check;
        return known[key] = Work(layout, a, first, b, second);
    }

    /// <summary>
    /// The free ends of the module <paramref name="moduleId"/>, the one that fits best against <paramref name="target"/> first. Of
    /// those that fit equally well, the one that lets the module lie as it is drawn comes first.
    /// </summary>
    public static IReadOnlyList<ExitReference> EndsByFit(LayoutDrawingContent layout, ExitReference target, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(target);
        var opposite = target.Side == ExitSide.Left ? ExitPlace.Right : ExitPlace.Left;
        return [.. LayoutJoints.Of(layout).FreeExits(moduleId)
            .OrderBy(e => Rank(Check(layout, target, e)?.Marker ?? JointMarker.Unknown))
            .ThenByDescending(e => e.Place == opposite)
            .ThenByDescending(e => e.Number == 1 && e.Side is ExitSide.Left or ExitSide.Right)];
    }

    private static int Rank(JointMarker marker) => marker switch
    {
        JointMarker.Fits => 0,
        JointMarker.TracksAligned => 1,
        JointMarker.FitsWithMismatch => 2,
        JointMarker.FitsWithClamps => 3,
        JointMarker.Unknown => 4,
        _ => 5,
    };

    /// <summary>
    /// The joint in a layout of its own with only the two modules. It is made a closing one, since such a joint can be between any
    /// two ends.
    /// </summary>
    private static JointCheck? Work(LayoutDrawingContent layout, PlacedModule a, ExitReference first, PlacedModule b, ExitReference second)
    {
        var entry = new LineEntry { ModuleId = a.Id, IsTurned = first.Place == ExitPlace.Left };
        if (entry.Exit != first.Place) entry.ContinuesFrom = first.Place;
        var pair = new LayoutDrawingContent
        {
            PreferredStandard = layout.PreferredStandard,
            Modules = a.Id == b.Id ? [a] : [a, b],
            Lines = [new() { Id = 1, Entries = [entry], EndAt = second }],
            EndProfiles = layout.EndProfiles,
            Overrides = layout.Overrides,
            FitTolerances = layout.FitTolerances,
            RailSystem = layout.RailSystem,
            PermitsTwoRailCompatibleModules = layout.PermitsTwoRailCompatibleModules,
        };
        if (a.Id != b.Id) pair.Lines.Add(new() { Id = 2, Entries = [new() { ModuleId = b.Id }] });
        return pair.JointChecks().FirstOrDefault();
    }
}
