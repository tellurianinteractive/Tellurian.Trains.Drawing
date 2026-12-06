using Tellurian.Trains.Models.Drawings.Json;

namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>The catalogue downloaded from the Module Registry (<c>TestData/ModulesRegistry.catalogue.json</c>).</summary>
internal static class RegistryCatalogue
{
    private const string ResourceName = "ModulesRegistry.catalogue.json";

    private static readonly Lazy<Catalogue> Catalogue = new(() =>
    {
        using var stream = typeof(RegistryCatalogue).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded resource {ResourceName} is missing.");
        return DrawingFileSerializer.DeserializeCatalogue(stream);
    });

    public static Catalogue Instance => Catalogue.Value;

    /// <summary>The end profile with <paramref name="designation"/> in scale H0.</summary>
    public static EndProfile H0(string designation) =>
        Instance.FindEndProfile(designation, "H0") ?? throw new AssertFailedException($"{designation} isn't in the catalogue.");
}
