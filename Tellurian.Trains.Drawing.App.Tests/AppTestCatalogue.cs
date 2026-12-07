namespace Tellurian.Trains.Drawing.App.Tests;

/// <summary>
/// The user's catalogue in the app tests: the Module Registry's test catalogue (<see cref="TestCatalogue"/>) with two
/// add-ons on the Swedish standard MMM-2R, since the Registry's catalogue has none and the catalogue pages list
/// add-ons below their standard and only in the user's country.
/// </summary>
internal static class AppTestCatalogue
{
    /// <summary>The standard the add-ons add to, used only in Sweden.</summary>
    public const string AddOnBase = "MMM-2R";

    private static readonly Lazy<Catalogue> Catalogue = new(Create);

    /// <summary>The catalogue.</summary>
    public static Catalogue Instance => Catalogue.Value;

    /// <summary>The text of the catalogue file, as the user's imported catalogue or a file to import.</summary>
    public static string Json => DrawingFileSerializer.Serialize(Instance);

    private static Catalogue Create()
    {
        var registry = TestCatalogue.Instance;
        var baseStandard = registry.Standards.Single(s => string.Equals(s.ShortName, AddOnBase, StringComparison.Ordinal)).Id!.Value;
        return registry with
        {
            AddOns =
            [
                new() { Id = new("5b6f0c1e-2a41-4d8e-9c3a-0f1d2e3a4c01"), ShortName = "MMM-Summer", BaseStandardId = baseStandard, Description = "Summer landscape on MMM-2R modules." },
                new() { Id = new("5b6f0c1e-2a41-4d8e-9c3a-0f1d2e3a4c02"), ShortName = "MMM-Modern", BaseStandardId = baseStandard, Description = "Modern-era requirements on MMM-2R modules." },
            ],
        };
    }
}
