using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>A layout at a meeting with registered modules, as the Module Registry's API gives it (<c>GET /api/layouts</c>); only what the app uses.</summary>
/// <param name="Id">The layout's id, for getting its modules.</param>
/// <param name="MeetingName">The meeting's name.</param>
/// <param name="Name">The layout's own name, when it has one.</param>
/// <param name="City">Where the meeting is.</param>
/// <param name="Venue">The name of the meeting venue.</param>
/// <param name="VenueLocalityId">The id of the venue in the catalogue, when it is a registered meeting venue.</param>
/// <param name="StartDate">The meeting's first day.</param>
/// <param name="EndDate">The meeting's last day.</param>
/// <param name="Standard">The short name of the layout's preferred standard.</param>
/// <param name="IsOpenForRegistration">Registration is open, so modules may still be added or withdrawn.</param>
/// <param name="NumberOfModules">How many modules are registered.</param>
/// <param name="NumberOfDrawings">How many of them have a drawing.</param>
public sealed record RegistryLayout(
    int Id,
    string MeetingName,
    string? Name,
    string? City,
    string? Venue,
    Guid? VenueLocalityId,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Standard,
    bool IsOpenForRegistration,
    int NumberOfModules,
    int NumberOfDrawings);

/// <summary>All modules registered for a meeting layout (<c>GET /api/layouts/{id}/modules</c>).</summary>
public sealed record RegistryLayoutModules(RegistryLayout Layout, IReadOnlyList<RegistryLayoutModule> Modules);

/// <summary>A module registered for a meeting layout.</summary>
/// <param name="ModuleId">The module's id in the Registry.</param>
/// <param name="File">The module file, with the station and its tracks when it is one; without a drawing when the module has none.</param>
/// <param name="ResponsiblePerson">The name of the participant the module is registered on, who brings it; null when the Registry doesn't tell.</param>
public sealed record RegistryLayoutModule(int ModuleId, JsonElement File, string? ResponsiblePerson = null);

/// <summary>Whose modules the user may give drawings (<c>GET /api/modules/owners</c>).</summary>
/// <param name="Kind">A person or a group.</param>
/// <param name="Id">The id of the person or group in the Registry.</param>
/// <param name="Name">The name.</param>
public sealed record RegistryModuleOwner(string Kind, int Id, string Name)
{
    /// <summary>Whether it is a group; otherwise a person.</summary>
    [JsonIgnore]
    public bool IsGroup => string.Equals(Kind, "group", StringComparison.OrdinalIgnoreCase);
}

/// <summary>A module that the user may edit in the Registry (<c>GET /api/modules</c>); only what the app uses.</summary>
public sealed record RegistryModule(int Id, string? Name, string? ConfigurationLabel, string? Scale, bool HasDrawing);

/// <summary>Source-generated JSON metadata for the Registry's answers; trim and AOT safe.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(List<RegistryLayout>))]
[JsonSerializable(typeof(RegistryLayoutModules))]
[JsonSerializable(typeof(List<RegistryModuleOwner>))]
[JsonSerializable(typeof(List<RegistryModule>))]
[JsonSerializable(typeof(JsonDocument))]
[JsonSerializable(typeof(RegistryModuleMemory))]
internal sealed partial class RegistryJsonContext : JsonSerializerContext;
