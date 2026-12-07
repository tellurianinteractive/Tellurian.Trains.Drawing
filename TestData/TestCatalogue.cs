namespace Tellurian.Trains.Drawing.TestData;

/// <summary>
/// The catalogue for tests: the one downloaded from the Module Registry (<c>ModulesRegistry.catalogue.json</c>), with its
/// standards and the end profiles drawn there (B96L, F96L, 2E99S, 1A00H, 2A00H and MMM's 1F/1S/2F/2S profiles). The app
/// has no catalogue of its own; users import one. What a test needs beyond it, such as add-ons, overrides, three-rail
/// or N end profiles, the test makes itself. Read from the resource embedded in each test project that links this file.
/// </summary>
internal static class TestCatalogue
{
    private const string ResourceName = "ModulesRegistry.catalogue.json";

    /// <summary>The single-track FREMO H0 end profile drawn in the Registry, short name "B96".</summary>
    public const string FremoSingleTrack = "B96L";

    /// <summary>A second single-track FREMO H0 end profile drawn in the Registry.</summary>
    public const string FremoSingleTrackFlat = "F96L";

    /// <summary>The double-track FREMO H0 end profile drawn in the Registry, tracks 46 mm apart.</summary>
    public const string FremoDoubleTrack = "2E99S";

    /// <summary>The FREMO H0 standard.</summary>
    public const string FremoH0 = "FREMO/H0-RE";

    private static readonly Lazy<Catalogue> Catalogue = new(Load);

    /// <summary>The catalogue.</summary>
    public static Catalogue Instance => Catalogue.Value;

    /// <summary>The text of the catalogue file, e.g. to import it in a test.</summary>
    public static string Json
    {
        get
        {
            using var stream = Stream();
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }

    /// <summary>The end profile with <paramref name="designation"/> in scale H0.</summary>
    public static EndProfile H0(string designation) =>
        Instance.FindEndProfile(designation, "H0") ?? throw new InvalidOperationException($"{designation} isn't in the test catalogue.");

    private static Catalogue Load()
    {
        using var stream = Stream();
        return DrawingFileSerializer.DeserializeCatalogue(stream);
    }

    private static Stream Stream() =>
        typeof(TestCatalogue).Assembly.GetManifestResourceStream(ResourceName)
        ?? throw new InvalidOperationException($"The embedded resource {ResourceName} is missing.");
}
