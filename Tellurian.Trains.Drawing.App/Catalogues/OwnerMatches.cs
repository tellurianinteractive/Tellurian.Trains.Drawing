namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>Which owners match what the user has typed, while the Registry is asked and when it has answered.</summary>
public static class OwnerMatches
{
    /// <summary>
    /// The owners in <paramref name="own"/>, those given without a search, whose name has every word of <paramref name="text"/>, and
    /// those only in <paramref name="found"/>, which the Registry found by it, also by what isn't in the name, such as a
    /// group's short name. The Registry always answers with the user's own too, so these are narrowed here.
    /// </summary>
    public static IReadOnlyList<RegistryModuleOwner> Of(IReadOnlyList<RegistryModuleOwner> own, string? text, IReadOnlyList<RegistryModuleOwner>? found = null)
    {
        ArgumentNullException.ThrowIfNull(own);
        var words = (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return [.. own.Where(o => words.All(w => o.Name.Contains(w, StringComparison.CurrentCultureIgnoreCase))).Concat((found ?? []).Except(own)).Distinct()];
    }
}
