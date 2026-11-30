using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>
/// The order catalogue entries are listed and offered in everywhere (decided 2026-11-30): by scale, then standard, then
/// end profile or locality. Scales go by size, the largest first (0 before H0 before N), by their ratio in the suite's
/// list of scales (<c>Scale.Scales</c>); scales not in it come last, by name. Names are compared in the user's language,
/// without regard to case. An end profile is sorted under the first of its standards by name; profiles without a
/// standard come after those with one in the same scale.
/// </summary>
public static class CatalogueOrder
{
    private static readonly StringComparer Names = StringComparer.CurrentCultureIgnoreCase;

    /// <summary>Scales by size, the largest first; one with a name the suite doesn't know last.</summary>
    public static IEnumerable<Scale> InCatalogueOrder(this IEnumerable<Scale> scales) =>
        scales.OrderBy(s => ScaleSize(s.ShortName)).ThenBy(s => s.ShortName, Names);

    /// <summary>Standards by scale and short name.</summary>
    public static IEnumerable<ModuleStandard> InCatalogueOrder(this IEnumerable<ModuleStandard> standards) =>
        standards.OrderBy(s => ScaleSize(s.ScaleName)).ThenBy(s => s.ScaleName ?? string.Empty, Names).ThenBy(s => s.ShortName, Names);

    /// <summary>End profiles by scale, standard and designation.</summary>
    public static IEnumerable<EndProfile> InCatalogueOrder(this IEnumerable<EndProfile> profiles) =>
        profiles.OrderBy(p => ScaleSize(p.Scale)).ThenBy(p => p.Scale, Names).ThenBy(p => p.Standards.Count == 0).ThenBy(StandardName, Names).ThenBy(p => p.Designation, Names);

    /// <summary>Add-ons by the scale and short name of their base standard, then their own short name.</summary>
    public static IEnumerable<StandardAddOn> InCatalogueOrder(this IEnumerable<StandardAddOn> addOns, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        return addOns
            .OrderBy(a => ScaleSize(catalogue.FindStandard(a.BaseStandardId)?.ScaleName))
            .ThenBy(a => catalogue.FindStandard(a.BaseStandardId)?.ScaleName ?? string.Empty, Names)
            .ThenBy(a => catalogue.FindStandard(a.BaseStandardId)?.ShortName ?? string.Empty, Names)
            .ThenBy(a => a.ShortName, Names);
    }

    /// <summary>Overrides in the order of their first end profile, then their second.</summary>
    public static IEnumerable<EndProfileCompatibilityOverride> InCatalogueOrder(this IEnumerable<EndProfileCompatibilityOverride> overrides, Catalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        var rank = catalogue.EndProfiles.InCatalogueOrder().Select((p, i) => (p.Id, i)).ToDictionary(x => x.Id, x => x.i);
        int Rank(Guid id) => rank.TryGetValue(id, out var i) ? i : int.MaxValue;
        return overrides.OrderBy(o => Rank(o.FirstEndProfileId)).ThenBy(o => Rank(o.SecondEndProfileId));
    }

    /// <summary>Imported end profiles in the order of their profiles.</summary>
    public static IEnumerable<EndProfileImportItem> InCatalogueOrder(this IEnumerable<EndProfileImportItem> items)
    {
        var list = items.ToList();
        var rank = list.Select(i => i.Imported).InCatalogueOrder().Select((p, i) => (p, i)).ToDictionary(x => (object)x.p, x => x.i, ReferenceEqualityComparer.Instance);
        return list.OrderBy(i => rank[i.Imported]);
    }

    /// <summary>Localities by country and name; they have neither scale nor standard.</summary>
    public static IEnumerable<CatalogueLocality> InCatalogueOrder(this IEnumerable<CatalogueLocality> localities) =>
        localities.OrderBy(l => l.Country ?? string.Empty, Names).ThenBy(l => l.Name, Names);

    /// <summary>
    /// The ratio's denominator of the known scale with the short name, which is smaller the larger the scale; the
    /// smallest when several known scales share the name (0 is 1:45 and 1:48). Unknown and missing scales come last.
    /// </summary>
    private static decimal ScaleSize(string? shortName) =>
        Scale.Scales.Where(s => s.Denominator is not null && string.Equals(s.ShortName, shortName?.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Denominator!.Value).DefaultIfEmpty(decimal.MaxValue).Min();

    private static string StandardName(EndProfile profile) =>
        profile.Standards.Select(s => s.Name).Order(Names).FirstOrDefault() ?? string.Empty;
}
