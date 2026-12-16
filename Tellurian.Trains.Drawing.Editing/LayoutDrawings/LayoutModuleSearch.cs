using System.Globalization;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// Finds modules in the collection of a layout drawing by what is typed: every word must be found in what the module is
/// called, its designation, name, package, owners or the name or signature of its operation location, in any case and
/// with or without accents, so that "salsborg" finds "HLin 0001 Salsborg förgrening".
/// </summary>
public static class LayoutModuleSearch
{
    private const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>Whether <paramref name="module"/> is found by <paramref name="text"/>; every module is when nothing is typed.</summary>
    public static bool Matches(Module module, string? text)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (string.IsNullOrWhiteSpace(text)) return true;
        string?[] fields = [module.Title, module.Designation, module.Name, module.PackageLabel, module.ModuleOwners, module.OperationLocation?.Name, module.OperationLocation?.Signature];
        var compare = CultureInfo.InvariantCulture.CompareInfo;
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .All(word => fields.Any(field => field is not null && compare.IndexOf(field, word, Loose) >= 0));
    }
}
