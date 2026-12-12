using System.Text.Json;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Settings;

/// <summary>
/// Reads and saves the user's settings in the workbench (IndexedDB in this browser), which survives app updates
/// and closing the browser. Saving also asks the browser to keep the workbench when storage runs low.
/// </summary>
public sealed class SettingsService(IWorkbench workbench)
{
    public const string StorageKey = "settings";

    private UserSettings? _settings;

    /// <summary>Raised after the settings have been saved.</summary>
    public event Action? Changed;

    public async Task<UserSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        if (_settings is not null) return _settings;
        var json = await workbench.GetValueAsync(StorageKey, cancellationToken);
        _settings = json is null ? UserSettings.Empty : JsonSerializer.Deserialize(json, WorkbenchJsonContext.Default.UserSettings) ?? UserSettings.Empty;
        return _settings;
    }

    /// <summary>Saves the settings, with blank texts as not set.</summary>
    public async Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default)
    {
        var cleaned = settings with { UserName = Clean(settings.UserName), Scale = Clean(settings.Scale), ApiKey = Clean(settings.ApiKey) };
        await workbench.SetValueAsync(StorageKey, JsonSerializer.Serialize(cleaned, WorkbenchJsonContext.Default.UserSettings), cancellationToken);
        _settings = cleaned;
        await workbench.RequestPersistenceAsync(cancellationToken);
        Changed?.Invoke();
    }

    /// <summary>The two-letter code of the user's country, or null when none is chosen.</summary>
    public async Task<string?> CountryCodeAsync(CancellationToken cancellationToken = default) =>
        Countries.Find((await GetAsync(cancellationToken)).CountryId)?.Code;

    /// <summary>
    /// The user's Module Registry API key, or null when there is none that the Registry has accepted. Fetching from and
    /// uploading to the Registry need it (AP-8); a user gets one from a country administrator of the Registry.
    /// </summary>
    public async Task<string?> ApiKeyAsync(CancellationToken cancellationToken = default) =>
        await GetAsync(cancellationToken) is { ApiKeyState: ApiKeyState.Valid } settings ? Clean(settings.ApiKey) : null;

    /// <summary>What is known of the API key, as of the settings last read; <see cref="ApiKeyState.None"/> until they have been.</summary>
    public ApiKeyState ApiKeyState => _settings?.ApiKeyState ?? ApiKeyState.None;

    /// <summary>Whether the Module Registry can be used: the settings have an API key that it has accepted. False until they have been read.</summary>
    public bool HasValidApiKey => ApiKeyState == ApiKeyState.Valid;

    /// <summary>Remembers whether the Registry accepted <paramref name="apiKey"/>.</summary>
    public async Task SetApiKeyAcceptedAsync(string apiKey, bool isAccepted, CancellationToken cancellationToken = default)
    {
        var settings = await GetAsync(cancellationToken);
        await SaveAsync(isAccepted
            ? settings with { AcceptedApiKey = apiKey, RejectedApiKey = settings.RejectedApiKey == apiKey ? null : settings.RejectedApiKey }
            : settings with { RejectedApiKey = apiKey, AcceptedApiKey = settings.AcceptedApiKey == apiKey ? null : settings.AcceptedApiKey }, cancellationToken);
    }

    /// <summary>The short name of the user's scale, or null for all scales.</summary>
    public async Task<string?> ScaleAsync(CancellationToken cancellationToken = default) =>
        (await GetAsync(cancellationToken)).Scale;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
