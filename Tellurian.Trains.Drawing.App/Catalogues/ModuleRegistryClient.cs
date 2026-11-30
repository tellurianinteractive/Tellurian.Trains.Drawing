using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Tellurian.Trains.Drawing.App.Catalogues;

/// <summary>
/// The Module Registry's API, on another origin, which allows this app's (CORS):
/// <list type="bullet">
/// <item>its catalogue (CA-5), the module standards and end profiles, and the meeting venues of the user's country, as a catalogue file, imported as any catalogue file
/// is (CA-3), with the user's API key (AP-8);</item>
/// <item>saving an end profile drawing (EX-11), with the user's API key (AP-8), for users who may manage end profiles;</item>
/// <item>saving the locality drawing of a meeting venue (EX-11), with the user's API key, for users who may edit the locality.</item>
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

    /// <summary>The catalogue file's text, fetched for the user of <paramref name="apiKey"/>.</summary>
    /// <exception cref="ModuleRegistryException">The Registry couldn't be reached, didn't accept the API key or didn't answer with the catalogue.</exception>
    public virtual async Task<string> FetchAsync(string? scale, string? country, string apiKey, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, Address(scale, country));
        request.Headers.Add(ApiKeyHeader, apiKey);
        using var response = await SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw new ModuleRegistryException(ModuleRegistryFailure.NotAllowed, $"{(int)response.StatusCode} {response.ReasonPhrase}");
        if (!response.IsSuccessStatusCode) throw new ModuleRegistryException(ModuleRegistryFailure.ErrorAnswer, $"{(int)response.StatusCode} {response.ReasonPhrase}");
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
                return await http.SendAsync(request, cancellationToken);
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
        using var probe = new HttpRequestMessage(HttpMethod.Head, CatalogueUrl);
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

/// <summary>How saving an end profile or locality drawing in the Module Registry went.</summary>
public enum DrawingUploadStatus
{
    Saved,
    /// <summary>The API key is missing or wrong, or its user may not manage end profiles or edit the locality.</summary>
    NotAllowed,
    /// <summary>The Registry has no end profile, or meeting venue, with the id.</summary>
    NotFound,
    /// <summary>The Registry has a drawing with the same or a higher revision, perhaps saved by someone else.</summary>
    Conflict,
    TooLarge,
    /// <summary>The Registry didn't accept the file, e.g. it refers to another end profile or locality.</summary>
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
