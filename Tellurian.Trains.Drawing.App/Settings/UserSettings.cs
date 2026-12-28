namespace Tellurian.Trains.Drawing.App.Settings;

/// <summary>The user's settings, kept in this browser's workbench. Never written to drawing or catalogue files.</summary>
public sealed record UserSettings
{
    public static UserSettings Empty { get; } = new();

    /// <summary>The name recorded in the revision log of the drawings the user saves.</summary>
    public string? UserName { get; init; }

    /// <summary>The Module Registry id of the country the user works in; standards for other countries aren't offered.</summary>
    public int? CountryId { get; init; }

    /// <summary>
    /// The short name of the scale the user works in, e.g. H0; standards and end profiles of other scales aren't
    /// offered (AP-9), and Module Registry API calls ask for this scale. Null for all scales.
    /// </summary>
    public string? Scale { get; init; }

    /// <summary>The user's key for the Module Registry API.</summary>
    public string? ApiKey { get; init; }

    /// <summary>The API key that the Registry last accepted; kept with the key, so that another key isn't taken for checked.</summary>
    public string? AcceptedApiKey { get; init; }

    /// <summary>The API key that the Registry last rejected.</summary>
    public string? RejectedApiKey { get; init; }

    /// <summary>Whether the names of the end profiles are written at the modules' ends in layout drawings, after their letters.</summary>
    public bool ShowsEndProfiles { get; init; } = true;

    /// <summary>Whether module groups are marked in layout drawings, with their names.</summary>
    public bool ShowsModuleGroups { get; init; } = true;

    /// <summary>What is known of <see cref="ApiKey"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ApiKeyState ApiKeyState =>
        string.IsNullOrWhiteSpace(ApiKey) ? ApiKeyState.None
        : ApiKey == AcceptedApiKey ? ApiKeyState.Valid
        : ApiKey == RejectedApiKey ? ApiKeyState.Rejected
        : Guid.TryParse(ApiKey, out _) ? ApiKeyState.NotChecked
        : ApiKeyState.Malformed;
}
