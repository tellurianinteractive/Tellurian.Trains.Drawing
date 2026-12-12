using Tellurian.Trains.Drawing.App.Settings;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>
/// Finds out whether the Module Registry accepts the API key in the settings (AP-8), and remembers it with the key, so that
/// the Registry is asked once per key. The Registry blocks an address for a week after two calls without a valid key within
/// a week, so a text that can't be a key is never sent, and a key it has rejected isn't sent again unless the user asks.
/// </summary>
public sealed class ApiKeyChecker : IDisposable
{
    private readonly SettingsService _settings;
    private readonly ModuleRegistryClient _registry;
    private Task<ApiKeyCheck>? _running;
    private bool _checkedAtStart;

    /// <summary>Creates the checker, which also notices when the Registry rejects the key in any other call.</summary>
    public ApiKeyChecker(SettingsService settings, ModuleRegistryClient registry)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(registry);
        _settings = settings;
        _registry = registry;
        registry.KeyRejected += OnKeyRejectedAsync;
    }

    /// <summary>Checks a key that hasn't been checked, once when the app starts: one entered before keys were checked, or while offline.</summary>
    public async Task CheckAtStartAsync(CancellationToken cancellationToken = default)
    {
        if (_checkedAtStart) return;
        _checkedAtStart = true;
        await CheckAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Asks the Registry about the key if it isn't known whether it is valid; a rejected one only with
    /// <paramref name="again"/>, e.g. when its user has been given API access since.
    /// </summary>
    public Task<ApiKeyCheck> CheckAsync(bool again = false, CancellationToken cancellationToken = default) =>
        _running is { IsCompleted: false } running ? running : _running = AskAsync(again, cancellationToken);

    private async Task<ApiKeyCheck> AskAsync(bool again, CancellationToken cancellationToken)
    {
        var settings = await _settings.GetAsync(cancellationToken);
        var state = settings.ApiKeyState;
        if (settings.ApiKey is not { } apiKey || !(state == ApiKeyState.NotChecked || again && state == ApiKeyState.Rejected)) return new(state);
        try
        {
            await _registry.CheckKeyAsync(apiKey, cancellationToken);
            await _settings.SetApiKeyAcceptedAsync(apiKey, isAccepted: true, cancellationToken);
            return new(ApiKeyState.Valid);
        }
        catch (ModuleRegistryException ex)
        {
            // A rejected key has been remembered by KeyRejected; anything else tells nothing about the key.
            return new((await _settings.GetAsync(cancellationToken)).ApiKeyState, ex);
        }
    }

    private Task OnKeyRejectedAsync(string apiKey) => _settings.SetApiKeyAcceptedAsync(apiKey, isAccepted: false);

    /// <inheritdoc/>
    public void Dispose() => _registry.KeyRejected -= OnKeyRejectedAsync;
}

/// <summary>What was found out about the API key, and why it couldn't be when the Registry didn't say.</summary>
public sealed record ApiKeyCheck(ApiKeyState State, ModuleRegistryException? Problem = null);
