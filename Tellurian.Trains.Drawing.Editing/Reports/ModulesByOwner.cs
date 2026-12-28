using Tellurian.Trains.Drawing.Editing.LayoutDrawings;

namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>
/// The modules placed in a layout drawing, grouped by owner (RP-2). A module with several owners is listed once, under all
/// their names. A module without owners' names is grouped by its prefix, which tells whose it is; those with neither come last.
/// </summary>
public static class ModulesByOwner
{
    private const string OwnerSeparator = ", ";

    /// <summary>The owners by name, each with its placed modules by the name that <paramref name="nameOf"/> gives.</summary>
    public static IReadOnlyList<OwnerModules> Of(LayoutDrawing plan, LayoutScene scene, Func<Module, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(nameOf);
        var placed = scene.Connections.Members.ToHashSet();
        return [.. plan.Layout.Modules
            .Where(m => placed.Contains(m.Id))
            .GroupBy(m => Key(m.Module), StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new OwnerModules(OwnerOf(g.First().Module), [.. g
                .Select(m => new ReportedModule(nameOf(m.Module), m.Module.Standard?.ShortName, ModuleTrackPath.Of(m.Module.Drawing)?.Length))
                .OrderBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase)]))
            .OrderBy(o => o.Owner is null)
            .ThenBy(o => o.Owner, StringComparer.CurrentCultureIgnoreCase)];
    }

    private static string? OwnerOf(Module module) =>
        Names(module) is { Length: > 0 } names ? string.Join(OwnerSeparator, names)
        : string.IsNullOrWhiteSpace(module.Prefix) ? null
        : module.Prefix.Trim();

    /// <summary>The same for the same owners, in whatever order they are written.</summary>
    private static string Key(Module module) =>
        Names(module) is { Length: > 0 } names ? string.Join(OwnerSeparator, names.Order(StringComparer.CurrentCultureIgnoreCase))
        : OwnerOf(module) ?? string.Empty;

    private static string[] Names(Module module) =>
        module.ModuleOwners?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
}
