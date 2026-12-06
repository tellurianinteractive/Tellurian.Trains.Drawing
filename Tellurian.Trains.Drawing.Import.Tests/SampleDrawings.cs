namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>The module drawings in <c>TestData/</c>, embedded in the test assembly, and their imports.</summary>
internal static class SampleDrawings
{
    public const string Munkerod = "Munkerod.dxf";
    public const string Trangvik = "Trangvik.dxf";
    public const string Rotebro = "Rotebro.dxf";
    public const string RotebroKombiterminal = "RotebroKombiterminal.dxf";
    public const string Kristineberg = "Kristineberg.dxf";
    public const string KristinebergVastra = "KristinebergVastra.dxf";

    private static readonly Dictionary<string, Lazy<ModuleImportResult>> Imports = new[]
    {
        Munkerod, Trangvik, Rotebro, RotebroKombiterminal, Kristineberg, KristinebergVastra,
    }.ToDictionary(name => name, name => new Lazy<ModuleImportResult>(() =>
    {
        using var stream = Open(name);
        return ModuleImporter.Import(stream, Path.GetFileNameWithoutExtension(name));
    }), StringComparer.Ordinal);

    /// <summary>The import of the drawing, made once.</summary>
    public static ModuleImportResult Import(string name) => Imports[name].Value;

    /// <summary>The imported module, which the drawing must give.</summary>
    public static Module Module(string name) => Import(name).Module ?? throw new AssertFailedException($"{name} gave no module: {string.Join(' ', Import(name).Findings)}");

    /// <summary>The embedded file.</summary>
    public static Stream Open(string name) =>
        typeof(SampleDrawings).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"The embedded resource {name} is missing.");
}
