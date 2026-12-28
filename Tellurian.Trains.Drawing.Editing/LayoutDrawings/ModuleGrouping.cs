using Tellurian.Trains.Drawing.Editing.Commands;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// Module groups (HP-25): modules that follow each other in a line, under a name, which are moved and turned around as one piece
/// (<see cref="LayoutPlanCommands"/>). To change their order, a group is dissolved first.
/// </summary>
public static class ModuleGrouping
{
    /// <summary>The fewest modules in a group; one that gets fewer is dissolved.</summary>
    public const int FewestModules = 2;

    /// <summary>Whether <paramref name="moduleIds"/> can be made a group: they follow each other in a line, and none is in a group.</summary>
    public static bool CanGroup(LayoutDrawingContent layout, IReadOnlyList<int> moduleIds)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return ModuleSequence.Of(layout, moduleIds) is { ModuleIds.Count: >= FewestModules } sequence && sequence.ModuleIds.All(m => layout.ModuleGroupOf(m) is null);
    }

    /// <summary>The group that has exactly the modules <paramref name="moduleIds"/>; null when none has.</summary>
    public static ModuleGroup? GroupOfExactly(LayoutDrawingContent layout, IReadOnlyCollection<int> moduleIds)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(moduleIds);
        return moduleIds.Count > 0 && layout.ModuleGroupOf(moduleIds.First()) is { } group && group.ModuleIds.ToHashSet().SetEquals(moduleIds) ? group : null;
    }

    /// <summary>The modules <paramref name="moduleIds"/> and all others of the groups they are in; in the order of their line when they follow each other.</summary>
    public static IReadOnlyList<int> WithGroups(LayoutDrawingContent layout, IReadOnlyList<int> moduleIds)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(moduleIds);
        List<int> all = [.. moduleIds.Concat(moduleIds.SelectMany(m => layout.ModuleGroupOf(m)?.ModuleIds ?? [])).Distinct()];
        return ModuleSequence.Of(layout, all)?.ModuleIds ?? all;
    }

    /// <summary>
    /// Where <paramref name="moduleIds"/> are put when they are to be put at <paramref name="index"/> in <paramref name="line"/>: there, unless they are
    /// of a group and would be put inside another one, which they are then put after.
    /// </summary>
    internal static int PlaceFor(LayoutDrawingContent layout, IReadOnlyList<int> moduleIds, Line line, int index)
    {
        if (index <= 0 || index >= line.Entries.Count || moduleIds.All(m => layout.ModuleGroupOf(m) is null)) return index;
        var around = layout.ModuleGroupOf(line.Entries[index - 1].ModuleId);
        if (around is null || around != layout.ModuleGroupOf(line.Entries[index].ModuleId) || moduleIds.Any(around.ModuleIds.Contains)) return index;
        return ModuleSequence.Of(layout, around.ModuleIds)?.End ?? index;
    }

    /// <summary>Makes modules that follow each other a group called <paramref name="name"/>.</summary>
    public static IEditCommand<LayoutDrawing> Group(IReadOnlyList<int> moduleIds, string name) => new EditCommand<LayoutDrawing>("Group modules", plan =>
    {
        if (string.IsNullOrWhiteSpace(name) || !CanGroup(plan.Layout, moduleIds)) return plan;
        var edited = plan.EditedPlan();
        edited.Layout.Add(new ModuleGroup { Name = name.Trim(), ModuleIds = [.. ModuleSequence.Of(plan.Layout, moduleIds)!.ModuleIds] });
        return edited;
    });

    /// <summary>Gives a group another name.</summary>
    public static IEditCommand<LayoutDrawing> Rename(int groupId, string? name) => new EditCommand<LayoutDrawing>("Rename group", plan =>
    {
        if (string.IsNullOrWhiteSpace(name) || plan.Layout.FindModuleGroup(groupId) is not { } group || string.Equals(group.Name, name.Trim(), StringComparison.Ordinal)) return plan;
        var edited = plan.EditedPlan();
        edited.Layout.FindModuleGroup(groupId)!.Name = name.Trim();
        return edited;
    });

    /// <summary>Dissolves a group; its modules stay where they are.</summary>
    public static IEditCommand<LayoutDrawing> Ungroup(int groupId) => new EditCommand<LayoutDrawing>("Ungroup modules", plan =>
    {
        if (plan.Layout.FindModuleGroup(groupId) is null) return plan;
        var edited = plan.EditedPlan();
        edited.Layout.ModuleGroups = [.. edited.Layout.ModuleGroups.Where(g => g.Id != groupId)];
        return edited;
    });

    /// <summary>
    /// Makes the groups what they can be after a change of the lines, or in a file that another program has changed: each is modules that
    /// follow each other in one line, in its order. Of a group that is divided the largest part is left, and one with fewer than
    /// <see cref="FewestModules"/> is dissolved.
    /// </summary>
    /// <param name="layout">The layout, whose groups are changed.</param>
    /// <param name="takesInBetween">Whether modules in no group that have come between those of one become part of it, as when they are put there.</param>
    /// <returns>Whether anything was changed.</returns>
    public static bool Restore(LayoutDrawingContent layout, bool takesInBetween = false)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (layout.ModuleGroups.Count == 0) return false;
        // A module is in one group at most: the first that has it.
        var groupOf = new Dictionary<int, ModuleGroup>();
        foreach (var group in layout.ModuleGroups)
            foreach (var module in group.ModuleIds) groupOf.TryAdd(module, group);
        var restored = new List<ModuleGroup>();
        var isChanged = false;
        foreach (var group in layout.ModuleGroups)
        {
            var modules = layout.Lines.SelectMany(l => Parts(l, group)).MaxBy(p => p.Count(m => groupOf.GetValueOrDefault(m) == group)) ?? [];
            if (!modules.SequenceEqual(group.ModuleIds)) isChanged = true;
            if (modules.Count < FewestModules) isChanged = true;
            else restored.Add(group.With(g => g.ModuleIds = modules));
        }
        if (isChanged) layout.ModuleGroups = restored;
        return isChanged;

        IEnumerable<List<int>> Parts(Line line, ModuleGroup group)
        {
            var part = new List<int>();
            var between = new List<int>();
            foreach (var module in line.Entries.Select(e => e.ModuleId))
            {
                var owner = groupOf.GetValueOrDefault(module);
                if (owner == group)
                {
                    part.AddRange(between);
                    part.Add(module);
                    between.Clear();
                }
                else if (owner is null && takesInBetween)
                {
                    if (part.Count > 0) between.Add(module);
                }
                else
                {
                    if (part.Count > 0) yield return part;
                    part = [];
                    between.Clear();
                }
            }
            if (part.Count > 0) yield return part;
        }
    }
}
