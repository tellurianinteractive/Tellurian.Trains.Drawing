using Tellurian.Trains.Drawing.Editing.LayoutDrawings;

namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>
/// The modules placed in a layout drawing, grouped by the person who brings them to the meeting (RP-2), who isn't always an
/// owner: a group can own a module, but never be responsible for it. Those that nobody is given for come last.
/// </summary>
public static class ModulesByPerson
{
    /// <summary>The persons by name, each with the placed modules they bring by the name that <paramref name="nameOf"/> gives.</summary>
    public static IReadOnlyList<PersonModules> Of(LayoutDrawing plan, LayoutScene scene, Func<Module, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(nameOf);
        var placed = scene.Connections.Members.ToHashSet();
        return [.. plan.Layout.Modules
            .Where(m => placed.Contains(m.Id))
            .GroupBy(m => PersonOf(m) ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new PersonModules(PersonOf(g.First()), [.. g
                .Select(m => new ReportedModule(nameOf(m.Module), OwnersOf(m.Module), m.Module.Standard?.ShortName, ModuleTrackPath.Of(m.Module.Drawing)?.Length))
                .OrderBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase)]))
            .OrderBy(p => p.Person is null)
            .ThenBy(p => p.Person, StringComparer.CurrentCultureIgnoreCase)];
    }

    private static string? PersonOf(PlacedModule module) => TextOrNull(module.ResponsiblePerson);

    /// <summary>The owners' names, or else the prefix, which tells whose the module is.</summary>
    private static string? OwnersOf(Module module) => TextOrNull(module.ModuleOwners) ?? TextOrNull(module.Prefix);

    private static string? TextOrNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
