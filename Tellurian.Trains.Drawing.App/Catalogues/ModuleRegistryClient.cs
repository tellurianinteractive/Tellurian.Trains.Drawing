using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>
/// The Module Registry's API, on another origin, which allows this app's (CORS):
/// <list type="bullet">
/// <item>its catalogue (CA-5), the module standards and end profiles, and the meeting venues of the user's country, as a catalogue file, imported as any catalogue file
/// is (CA-3), with the user's API key (AP-8);</item>
/// <item>saving an end profile drawing (EX-11), with the user's API key (AP-8), for users who may manage end profiles;</item>
/// <item>saving the locality drawing of a meeting venue (EX-11), with the user's API key, for users who may edit the locality;</item>
/// <item>the meeting layouts with registered modules, and all modules of one with their drawings (HP-2), for any user with an API key;</item>
/// <item>saving the drawing of a module (EX-11), and what a module without one can be drawn from, for users who may edit the module.</item>
/// </list>
/// A browser doesn't tell why a request failed (CORS, server down, offline and so on all give the same error), so
/// the client works it out when one does (<see cref="ModuleRegistryFailure"/>).
/// </summary>
/// <param name="http">The client for the Registry's origin.</param>
/// <param name="isOnline">Whether the browser has a network connection; assumed when not given.</param>
public class ModuleRegistryClient(HttpClient http, Func<Task<bool>>? isOnline = null)
{
    /// <summary>The Registry's API.</summary>
    public const string ApiUrl = "https://moduleregistry.azurewebsites.net/api";

    /// <summary>The Registry's catalogue, <c>GET /api/catalogue</c>, with the optional filters <c>scale</c> and <c>country</c>.</summary>
    public const string CatalogueUrl = ApiUrl + "/catalogue";

    /// <summary>
    /// The Registry's start page, for finding out whether it answers at all. Not under <see cref="ApiUrl"/>: a call there
    /// without an API key counts towards blocking the user's address.
    /// The Registry lets only its own pages read it (Cross-Origin-Resource-Policy), so a blocked answer can look as if the Registry
    /// were unreachable; the text of <see cref="ModuleRegistryFailure.Unreachable"/> covers both.
    /// </summary>
    public const string SiteUrl = "https://moduleregistry.azurewebsites.net/";

    /// <summary>Raised with the API key when the Registry answers that it isn't valid, so that it isn't sent again.</summary>
    public event Func<string, Task>? KeyRejected;

    /// <summary>
    /// Asks the Registry for something small that every user may have, to find out whether it accepts <paramref name="apiKey"/>:
    /// the owners in a country that doesn't exist, which are only the user.
    /// </summary>
    /// <exception cref="ModuleRegistryException">It doesn't accept the key (<see cref="KeyRejected"/> is raised too), or couldn't be reached.</exception>
    public virtual async Task CheckKeyAsync(string apiKey, CancellationToken cancellationToken = default) =>
        _ = await GetAsync(new($"{ApiUrl}/modules/owners?country=none"), RegistryJsonContext.Default.ListRegistryModuleOwner, apiKey, cancellationToken);

    /// <summary>The header with the user's API key.</summary>
    public const string ApiKeyHeader = "X-API-Key";

    /// <summary>
    /// The name the fetched catalogue goes by in import problems: a catalogue file's, so an answer that isn't a
    /// catalogue file is reported rather than skipped.
    /// </summary>
    public const string SourceName = "Module Registry.catalogue.json";

    /// <summary>The address to fetch, limited to <paramref name="scale"/> (a short name) and <paramref name="country"/> (two letters) when given.</summary>
    public static Uri Address(string? scale, string? country)
    {
        var query = new[] { ("scale", scale), ("country", country) }
            .Where(q => !string.IsNullOrWhiteSpace(q.Item2))
            .Select(q => $"{q.Item1}={Uri.EscapeDataString(q.Item2!.Trim())}")
            .ToList();
        return new(query.Count == 0 ? CatalogueUrl : $"{CatalogueUrl}?{string.Join('&', query)}");
    }

    /// <summary>Where the drawing of the Registry's end profile <paramref name="endProfileId"/> is saved: <c>POST /api/endprofiles/{id}/drawing</c>.</summary>
    public static Uri EndProfileDrawingAddress(int endProfileId) => new($"{ApiUrl}/endprofiles/{endProfileId}/drawing");

    /// <summary>Where the drawing of the Registry's locality <paramref name="localityId"/> is saved: <c>POST /api/localities/{id}/drawing</c>.</summary>
    public static Uri LocalityDrawingAddress(int localityId) => new($"{ApiUrl}/localities/{localityId}/drawing");

    /// <summary>Where the drawing of the Registry's module <paramref name="moduleId"/> is saved: <c>POST /api/modules/{id}/drawing</c>.</summary>
    public static Uri ModuleDrawingAddress(int moduleId) => new($"{ApiUrl}/modules/{moduleId}/drawing");

    /// <summary>The measures and exits that the Registry's module <paramref name="moduleId"/> can be drawn from: <c>GET /api/modules/{id}/autodraw</c>.</summary>
    public static Uri AutoDrawAddress(int moduleId) => new($"{ApiUrl}/modules/{moduleId}/autodraw");

    /// <summary>The meeting layouts with registered modules, <c>GET /api/layouts</c>, limited to <paramref name="scale"/> (a short name) when given.</summary>
    public static Uri LayoutsAddress(string? scale) =>
        new(string.IsNullOrWhiteSpace(scale) ? $"{ApiUrl}/layouts" : $"{ApiUrl}/layouts?scale={Uri.EscapeDataString(scale.Trim())}");

    /// <summary>All modules registered for the meeting layout <paramref name="layoutId"/>: <c>GET /api/layouts/{id}/modules</c>.</summary>
    public static Uri LayoutModulesAddress(int layoutId) => new($"{ApiUrl}/layouts/{layoutId}/modules");

    /// <summary>The meeting layouts with registered modules, from when registration opens until the meeting has ended.</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, didn't accept the API key or didn't answer with layouts.</exception>
    public virtual async Task<IReadOnlyList<RegistryLayout>> LayoutsAsync(string? scale, string apiKey, CancellationToken cancellationToken = default) =>
        await GetAsync(LayoutsAddress(scale), RegistryJsonContext.Default.ListRegistryLayout, apiKey, cancellationToken) ?? [];

    /// <summary>All modules registered for the meeting layout <paramref name="layoutId"/>, also those without a drawing; null when there is no such layout (any more).</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, didn't accept the API key or didn't answer with modules.</exception>
    public virtual Task<RegistryLayoutModules?> LayoutModulesAsync(int layoutId, string apiKey, CancellationToken cancellationToken = default) =>
        GetAsync(LayoutModulesAddress(layoutId), RegistryJsonContext.Default.RegistryLayoutModules, apiKey, cancellationToken);

    /// <summary>
    /// Whose modules the user may edit, <c>GET /api/modules/owners</c>: the user first, then those the Registry gives the user, with
    /// modules in <paramref name="scale"/> when given; administrators find others by <paramref name="query"/>.
    /// </summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, didn't accept the API key or didn't answer with owners.</exception>
    public virtual async Task<IReadOnlyList<RegistryModuleOwner>> ModuleOwnersAsync(string? query, string? scale, string apiKey, CancellationToken cancellationToken = default) =>
        await GetAsync(WithQuery($"{ApiUrl}/modules/owners", ("query", query), ("scale", scale)), RegistryJsonContext.Default.ListRegistryModuleOwner, apiKey, cancellationToken) ?? [];

    /// <summary>The modules of <paramref name="owner"/> that the user may edit, in <paramref name="scale"/> when given: <c>GET /api/modules</c>.</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, didn't accept the API key or didn't answer with modules.</exception>
    public virtual async Task<IReadOnlyList<RegistryModule>> ModulesAsync(RegistryModuleOwner owner, string? scale, string apiKey, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        var id = owner.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return await GetAsync(WithQuery($"{ApiUrl}/modules", (owner.IsGroup ? "groupId" : "personId", id), ("scale", scale)), RegistryJsonContext.Default.ListRegistryModule, apiKey, cancellationToken) ?? [];
    }

    /// <summary>The drawing of the Registry's module <paramref name="moduleId"/>, with what the Registry owns written into it: <c>GET /api/modules/{id}/drawing</c>; null when it has none.</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, or the user may not edit the module.</exception>
    /// <exception cref="DrawingFileException">The answer isn't a module file that this version of the app reads.</exception>
    public virtual async Task<ModuleFileContent?> ModuleDrawingAsync(int moduleId, string apiKey, CancellationToken cancellationToken = default) =>
        await GetAsync(ModuleDrawingAddress(moduleId), RegistryJsonContext.Default.JsonDocument, apiKey, cancellationToken) is { } file
            ? DrawingFileSerializer.DeserializeModule(file.RootElement.GetRawText())
            : null;

    private static Uri WithQuery(string address, params (string Name, string? Value)[] parameters)
    {
        var query = string.Join('&', parameters.Where(p => !string.IsNullOrWhiteSpace(p.Value)).Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value!.Trim())}"));
        return new(query.Length == 0 ? address : $"{address}?{query}");
    }

    /// <summary>The measures and exits that the Registry's module <paramref name="moduleId"/> can be drawn from; null when there is no such module.</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, or the user may not edit the module.</exception>
    public virtual Task<AutoDrawParameters?> AutoDrawParametersAsync(int moduleId, string apiKey, CancellationToken cancellationToken = default) =>
        GetAsync(AutoDrawAddress(moduleId), DrawingJsonContext.Default.AutoDrawParameters, apiKey, cancellationToken);

    /// <summary>
    /// Saves a module file (<paramref name="json"/>) as the drawing of the Registry's module <paramref name="moduleId"/>, for
    /// the user of <paramref name="apiKey"/>. The Registry writes what it owns, such as the owners, into the drawing, so what
    /// it has afterwards is to be read from it again.
    /// </summary>
    /// <returns>How it went; the Registry refuses a drawing whose revision isn't higher than the one it has.</returns>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached.</exception>
    public virtual Task<DrawingUploadResult> UploadModuleDrawingAsync(int moduleId, string json, string apiKey, CancellationToken cancellationToken = default) =>
        UploadDrawingAsync(ModuleDrawingAddress(moduleId), json, apiKey, cancellationToken);

    /// <summary>The answer at <paramref name="address"/>; null when the Registry has nothing there (404).</summary>
    private async Task<T?> GetAsync<T>(Uri address, JsonTypeInfo<T> typeInfo, string apiKey, CancellationToken cancellationToken) where T : class
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Add(ApiKeyHeader, apiKey);
        using var response = await SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        EnsureSuccess(response);
        try
        {
            return JsonSerializer.Deserialize(await response.Content.ReadAsStringAsync(cancellationToken), typeInfo);
        }
        catch (JsonException ex)
        {
            throw new ModuleRegistryException(ModuleRegistryFailure.ErrorAnswer, ex.Message, ex);
        }
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw new ModuleRegistryException(ModuleRegistryFailure.NotAllowed, $"{(int)response.StatusCode} {response.ReasonPhrase}");
        if (!response.IsSuccessStatusCode) throw new ModuleRegistryException(ModuleRegistryFailure.ErrorAnswer, $"{(int)response.StatusCode} {response.ReasonPhrase}");
    }

    /// <summary>The catalogue file's text, fetched for the user of <paramref name="apiKey"/>.</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, didn't accept the API key or didn't answer with the catalogue.</exception>
    public virtual async Task<string> FetchAsync(string? scale, string? country, string apiKey, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, Address(scale, country));
        request.Headers.Add(ApiKeyHeader, apiKey);
        using var response = await SendAsync(request, cancellationToken);
        EnsureSuccess(response);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Saves an end profile file (<paramref name="json"/>) as the drawing of the Registry's end profile
    /// <paramref name="endProfileId"/>, for the user of <paramref name="apiKey"/>.
    /// </summary>
    /// <returns>How it went; the Registry refuses a drawing whose revision isn't higher than the one it has.</returns>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached.</exception>
    public virtual Task<DrawingUploadResult> UploadEndProfileDrawingAsync(int endProfileId, string json, string apiKey, CancellationToken cancellationToken = default) =>
        UploadDrawingAsync(EndProfileDrawingAddress(endProfileId), json, apiKey, cancellationToken);

    /// <summary>
    /// Saves a locality drawing file (<paramref name="json"/>) as the drawing of the Registry's meeting venue
    /// <paramref name="localityId"/>, for the user of <paramref name="apiKey"/>.
    /// </summary>
    /// <returns>How it went; the Registry refuses a drawing whose revision isn't higher than the one it has.</returns>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached.</exception>
    public virtual Task<DrawingUploadResult> UploadLocalityDrawingAsync(int localityId, string json, string apiKey, CancellationToken cancellationToken = default) =>
        UploadDrawingAsync(LocalityDrawingAddress(localityId), json, apiKey, cancellationToken);

    private async Task<DrawingUploadResult> UploadDrawingAsync(Uri address, string json, string apiKey, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, address)
        {
            Content = new StringContent(json, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
        };
        request.Headers.Add(ApiKeyHeader, apiKey);
        using var response = await SendAsync(request, cancellationToken);
        var status = response.StatusCode switch
        {
            HttpStatusCode.OK => DrawingUploadStatus.Saved,
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => DrawingUploadStatus.NotAllowed,
            HttpStatusCode.NotFound => DrawingUploadStatus.NotFound,
            HttpStatusCode.Conflict => DrawingUploadStatus.Conflict,
            HttpStatusCode.RequestEntityTooLarge => DrawingUploadStatus.TooLarge,
            _ => DrawingUploadStatus.Refused,
        };
        return new(status, status == DrawingUploadStatus.Saved ? null : await ProblemTitleAsync(response, cancellationToken) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            try
            {
                var response = await http.SendAsync(request, cancellationToken);
                // Only 401 is about the key: 403 also tells that the user may not do something, or that the address is blocked.
                if (response.StatusCode == HttpStatusCode.Unauthorized && KeyRejected is { } rejected && request.Headers.TryGetValues(ApiKeyHeader, out var keys))
                    await rejected(keys.Single());
                return response;
            }
            catch (HttpRequestException ex)
            {
                throw new ModuleRegistryException(await DiagnoseAsync(cancellationToken), ex.Message, ex);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new ModuleRegistryException(ModuleRegistryFailure.TimedOut, ex.Message, ex);
            }
        }
    }

    /// <summary>
    /// Why a request got no answer the app could read. Offline when the browser says so. Otherwise a request in
    /// <c>no-cors</c> mode, whose answer the app may not read, tells whether the Registry answers at all: if it does,
    /// the browser blocked the answer to the real request, because the Registry doesn't allow this app's address.
    /// </summary>
    private async Task<ModuleRegistryFailure> DiagnoseAsync(CancellationToken cancellationToken)
    {
        if (!await IsOnlineAsync()) return ModuleRegistryFailure.Offline;
        using var probe = new HttpRequestMessage(HttpMethod.Head, SiteUrl);
        probe.SetBrowserRequestMode(BrowserRequestMode.NoCors);
        try
        {
            using var _ = await http.SendAsync(probe, cancellationToken);
            return ModuleRegistryFailure.Blocked;
        }
        catch (HttpRequestException)
        {
            return ModuleRegistryFailure.Unreachable;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ModuleRegistryFailure.Unreachable;
        }
    }

    private async Task<bool> IsOnlineAsync()
    {
        if (isOnline is null) return true;
        try
        {
            return await isOnline();
        }
        catch (Exception ex) when (ex is Microsoft.JSInterop.JSException or InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>The title of a problem details answer, in English, if the answer is one.</summary>
    private static async Task<string?> ProblemTitleAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String
                ? title.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>How saving an end profile, locality or module drawing in the Module Registry went.</summary>
public enum DrawingUploadStatus
{
    Saved,
    /// <summary>The API key is missing or wrong, or its user may not manage end profiles, or edit the locality or module.</summary>
    NotAllowed,
    /// <summary>The Registry has no end profile, meeting venue or module with the id.</summary>
    NotFound,
    /// <summary>The Registry has a drawing with the same or a higher revision, perhaps saved by someone else.</summary>
    Conflict,
    TooLarge,
    /// <summary>The Registry didn't accept the file, e.g. it refers to another end profile, locality or module.</summary>
    Refused,
    /// <summary>Not sent: the end profile or locality has no Registry id in its external references.</summary>
    NotInRegistry,
    /// <summary>Not sent: there is no API key in the settings.</summary>
    NoApiKey,
}

/// <summary>The status, and the Registry's explanation when it didn't save the drawing.</summary>
public sealed record DrawingUploadResult(DrawingUploadStatus Status, string? Message = null);

/// <summary>Why the app got no usable answer from the Module Registry.</summary>
public enum ModuleRegistryFailure
{
    /// <summary>The browser has no network connection.</summary>
    Offline,
    /// <summary>
    /// The Registry answered, but the browser didn't let the app read the answer: the Registry doesn't allow requests
    /// from this app's address (CORS). Expected when the app runs on the developer's own computer.
    /// </summary>
    Blocked,
    /// <summary>The Registry doesn't answer: it is down, or its address can't be found, or something blocks the way.</summary>
    Unreachable,
    /// <summary>The Registry didn't answer in time.</summary>
    TimedOut,
    /// <summary>The Registry answered with an error status; the message has it.</summary>
    ErrorAnswer,
    /// <summary>The Registry didn't accept the API key: it is wrong, or its user has no API access.</summary>
    NotAllowed,
    /// <summary>Not sent: there is no API key in the settings.</summary>
    NoApiKey,
}

/// <summary>The Module Registry couldn't be reached or didn't answer as expected.</summary>
public sealed class ModuleRegistryException(ModuleRegistryFailure failure, string message, Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>Why.</summary>
    public ModuleRegistryFailure Failure { get; } = failure;

    /// <summary>The key of the text that explains the failure; it takes the message as its argument.</summary>
    public string TextKey => $"RegistryError_{Failure}";
}
