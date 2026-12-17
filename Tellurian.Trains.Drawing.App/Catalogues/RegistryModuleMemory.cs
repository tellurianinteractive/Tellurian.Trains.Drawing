using System.Security.Cryptography;
using System.Text;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>
/// What the app remembers of the Module Registry's modules between visits: whose modules the user last chose to work with,
/// and the modules last fetched for each owner, shown at once while they are fetched again. It belongs to one API key, so
/// that another user's key starts afresh.
/// </summary>
/// <param name="KeyFingerprint">A hash of the API key it was fetched with; never the key itself.</param>
/// <param name="Owner">The owner last chosen; null when none has been.</param>
/// <param name="Modules">The modules last fetched, most recently fetched first.</param>
public sealed record RegistryModuleMemory(string KeyFingerprint, RegistryModuleOwner? Owner, IReadOnlyList<RegistryOwnerModules> Modules)
{
    /// <summary>The most owners whose modules are remembered.</summary>
    public const int MaxOwners = 20;

    /// <summary>Nothing remembered for the API key <paramref name="apiKey"/>.</summary>
    public static RegistryModuleMemory For(string apiKey) => new(Fingerprint(apiKey), null, []);

    /// <summary>Whether this was remembered with <paramref name="apiKey"/>.</summary>
    public bool IsFor(string apiKey) => KeyFingerprint == Fingerprint(apiKey);

    /// <summary>With <paramref name="owner"/> as the owner last chosen.</summary>
    public RegistryModuleMemory WithOwner(RegistryModuleOwner owner) => this with { Owner = owner };

    /// <summary>The modules last fetched of <paramref name="owner"/> in <paramref name="scale"/>; null when none have been.</summary>
    public IReadOnlyList<RegistryChoice>? ModulesOf(RegistryModuleOwner owner, string? scale) =>
        Modules.FirstOrDefault(m => m.Is(owner, scale))?.Modules;

    /// <summary>With <paramref name="modules"/> as those last fetched of <paramref name="owner"/> in <paramref name="scale"/>.</summary>
    public RegistryModuleMemory WithModules(RegistryModuleOwner owner, string? scale, IReadOnlyList<RegistryChoice> modules) => this with
    {
        Modules = [new(owner.Kind, owner.Id, scale, modules), .. Modules.Where(m => !m.Is(owner, scale)).Take(MaxOwners - 1)],
    };

    /// <summary>With the module <paramref name="moduleId"/> having a drawing, wherever it is remembered.</summary>
    public RegistryModuleMemory WithDrawingOf(int moduleId) => this with
    {
        Modules = [.. Modules.Select(m => m with { Modules = [.. m.Modules.Select(c => c.Id == moduleId ? c with { HasDrawing = true } : c)] })],
    };

    private static string Fingerprint(string apiKey) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey.Trim())));
}

/// <summary>The modules of one owner in one scale, as last fetched.</summary>
/// <param name="OwnerKind">Whether the owner is a person or a group.</param>
/// <param name="OwnerId">The owner's id in the Registry.</param>
/// <param name="Scale">The scale; null for all scales.</param>
/// <param name="Modules">The modules.</param>
public sealed record RegistryOwnerModules(string OwnerKind, int OwnerId, string? Scale, IReadOnlyList<RegistryChoice> Modules)
{
    /// <summary>Whether these are the modules of <paramref name="owner"/> in <paramref name="scale"/>.</summary>
    public bool Is(RegistryModuleOwner owner, string? scale) =>
        owner.Id == OwnerId && string.Equals(owner.Kind, OwnerKind, StringComparison.OrdinalIgnoreCase) && string.Equals(scale, Scale, StringComparison.OrdinalIgnoreCase);
}
