using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>
/// A module in the Module Registry that the API key's user may edit (<c>GET /api/modules</c>), with what tells whether
/// its SketchUp drawing can be converted. Only the fields the converter uses.
/// </summary>
internal sealed record RegistryModule(int Id, string Name, string? ConfigurationLabel, string Scale, string Standard, bool IsStation, bool HasDrawing, bool HasSkpDrawing)
{
    /// <summary>The name the files of the module are given: the id first, so that names may repeat.</summary>
    public string FileName
    {
        get
        {
            var name = ConfigurationLabel is { Length: > 0 } label ? $"{Id} {Name} {label}" : $"{Id} {Name}";
            var invalid = Path.GetInvalidFileNameChars();
            return string.Concat(name.Trim().Select(c => invalid.Contains(c) ? '_' : c));
        }
    }
}

/// <summary>A problem the Registry answered with: its <c>key</c> is the resource key of the reason, its title the English text.</summary>
internal sealed record RegistryProblem(string? Title, string? Key);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(List<RegistryModule>))]
[JsonSerializable(typeof(RegistryProblem))]
internal sealed partial class RegistryJson : JsonSerializerContext;

/// <summary>How an upload went: success, or the HTTP status and the Registry's reason.</summary>
internal sealed record RegistryUploadResult(bool IsSaved, HttpStatusCode Status, string? Reason);

/// <summary>A failure to talk to the Registry: not reached, the API key not accepted, or an unexpected answer.</summary>
internal sealed class RegistryException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Module Draw's module endpoints of the Module Registry, for the user of an API key: the modules the user may edit, a
/// module's SketchUp drawing and the data it is auto-drawn from, and saving a module drawing (decided 2026-12-05).
/// </summary>
internal sealed class RegistryClient(HttpClient http, Uri apiUrl, string apiKey)
{
    public const string DefaultApiUrl = "https://moduleregistry.azurewebsites.net/api/";
    public const string ApiKeyHeader = "X-API-Key";

    /// <summary>The environment variable with the user's API key: never given on the command line, where others may see it.</summary>
    public const string ApiKeyVariable = "MODULE_REGISTRY_API_KEY";

    /// <summary>The API key in <see cref="ApiKeyVariable"/>, of the process or else the user's (set with <c>setx</c> after the console was opened).</summary>
    public static string? ApiKeyFromEnvironment() =>
        Environment.GetEnvironmentVariable(ApiKeyVariable) is { Length: > 0 } key ? key
        : OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable(ApiKeyVariable, EnvironmentVariableTarget.User) is { Length: > 0 } userKey ? userKey
        : null;

    /// <summary>The modules of the person or group, or else of the API key's user, that the user may edit.</summary>
    public async Task<IReadOnlyList<RegistryModule>> ModulesAsync(int? personId, int? groupId, CancellationToken cancellationToken = default)
    {
        var query = personId is int person ? $"?personId={person}" : groupId is int group ? $"?groupId={group}" : "";
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, new Uri(apiUrl, $"modules{query}")), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return ReadModules(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    /// <summary>The modules in <paramref name="json"/>, a list in the format of <c>GET /api/modules</c>.</summary>
    /// <exception cref="RegistryException">It isn't such a list.</exception>
    public static IReadOnlyList<RegistryModule> ReadModules(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, RegistryJson.Default.ListRegistryModule) ?? [];
        }
        catch (JsonException ex)
        {
            throw new RegistryException($"The list of modules couldn't be read: {ex.Message}", ex);
        }
    }

    /// <summary>The SketchUp drawing of the module <paramref name="moduleId"/>.</summary>
    public async Task<byte[]> SkpAsync(int moduleId, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, new Uri(apiUrl, $"modules/{moduleId}/skp")), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    /// <summary>The data the module <paramref name="moduleId"/> is auto-drawn from: its standard, measures, exits and flags.</summary>
    public async Task<AutoDrawParameters> AutoDrawParametersAsync(int moduleId, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, new Uri(apiUrl, $"modules/{moduleId}/autodraw")), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return JsonSerializer.Deserialize(json, DrawingJsonContext.Default.AutoDrawParameters)
                ?? throw new RegistryException($"The Registry gave no auto-draw data for module {moduleId}.");
        }
        catch (JsonException ex)
        {
            throw new RegistryException($"The auto-draw data of module {moduleId} couldn't be read: {ex.Message}", ex);
        }
    }

    /// <summary>Saves the module file <paramref name="json"/> as the drawing of the module <paramref name="moduleId"/>.</summary>
    public async Task<RegistryUploadResult> UploadAsync(int moduleId, string json, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(apiUrl, $"modules/{moduleId}/drawing"))
        {
            Content = new StringContent(json, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
        };
        using var response = await SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode
            ? new(true, response.StatusCode, null)
            : new(false, response.StatusCode, await ReasonAsync(response, cancellationToken));
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            request.Headers.Add(ApiKeyHeader, apiKey);
            try
            {
                return await http.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                throw new RegistryException($"The Registry at {apiUrl} couldn't be reached: {ex.Message}", ex);
            }
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var reason = await ReasonAsync(response, cancellationToken);
        throw new RegistryException(response.StatusCode == HttpStatusCode.Unauthorized
            ? $"The Registry didn't accept the API key in {ApiKeyVariable}."
            : $"The Registry answered {(int)response.StatusCode} {response.ReasonPhrase}{(reason is null ? "" : $": {reason}")}");
    }

    private static async Task<string?> ReasonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (text.Length == 0) return null;
        try
        {
            return JsonSerializer.Deserialize(text, RegistryJson.Default.RegistryProblem) is { } problem ? problem.Title ?? problem.Key : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
