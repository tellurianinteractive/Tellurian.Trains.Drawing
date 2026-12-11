using System.Globalization;
using System.Text.Json;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Storage;

namespace Tellurian.Trains.Drawing.App.Errors;

/// <summary>
/// The report of the last error the app caught instead of stopping (<see cref="ReportingErrorBoundary"/>), kept in the
/// workbench so it can still be reported after a reload, until the user deletes it.
/// </summary>
public sealed class ErrorReports(IWorkbench workbench, BrowserEnvironment browser, TimeProvider time)
{
    /// <summary>The workbench key of the last report.</summary>
    public const string StorageKey = "errorReport";

    private bool _loaded;

    /// <summary>The last report; null when there is none.</summary>
    public ErrorReport? Last { get; private set; }

    /// <summary>Raised when <see cref="Last"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Reads the last report from the workbench, once.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            if (await workbench.GetValueAsync(StorageKey, cancellationToken) is not { } json) return;
            Last ??= JsonSerializer.Deserialize(json, ErrorReportJsonContext.Default.ErrorReport);
            Changed?.Invoke();
        }
        catch (Exception e) when (e is JsonException or StorageException)
        {
            // A report that can't be read is left: the next error replaces it.
        }
    }

    /// <summary>
    /// Makes the report of <paramref name="exception"/>, which happened on the page at <paramref name="page"/> (relative to the
    /// app), with the drawing open there, and keeps it as <see cref="Last"/> and in the workbench.
    /// </summary>
    public async Task<ErrorReport> RecordAsync(Exception exception, string page, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(page);
        var draft = DraftId(page) is { } id ? await TryGetDraftAsync(id, cancellationToken) : null;
        var report = new ErrorReport
        {
            At = time.GetLocalNow(),
            AppVersion = Layout.AppVersion.Current,
            Browser = browser.Capabilities.Browser ?? "Unknown",
            Language = CultureInfo.CurrentUICulture.Name,
            Page = page,
            ErrorType = exception.GetType().FullName ?? exception.GetType().Name,
            Message = exception.Message,
            Details = exception.ToString(),
            DrawingName = draft?.Name,
            Drawing = draft?.Json,
        };
        Last = report;
        _loaded = true;
        Changed?.Invoke();
        try
        {
            await workbench.SetValueAsync(StorageKey, JsonSerializer.Serialize(report, ErrorReportJsonContext.Default.ErrorReport), cancellationToken);
        }
        catch (StorageException)
        {
            // It is still reported from memory.
        }
        return report;
    }

    /// <summary>Deletes the last report, when the user has reported it or doesn't want to.</summary>
    public async Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        Last = null;
        Changed?.Invoke();
        try
        {
            await workbench.SetValueAsync(StorageKey, "null", cancellationToken);
        }
        catch (StorageException)
        {
            // Gone from memory; the next error replaces it in the workbench.
        }
    }

    /// <summary>The draft open on the page at <paramref name="page"/>, <c>drawing/{id}</c>; null on other pages.</summary>
    public static Guid? DraftId(string page)
    {
        ArgumentNullException.ThrowIfNull(page);
        var path = page.Split('?', '#')[0].Trim('/');
        return path.StartsWith("drawing/", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(path["drawing/".Length..], out var id) ? id : null;
    }

    private async Task<Draft?> TryGetDraftAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await workbench.GetDraftAsync(id, cancellationToken);
        }
        catch (StorageException)
        {
            return null;
        }
    }
}
