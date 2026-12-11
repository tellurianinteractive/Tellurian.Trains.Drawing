using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Tellurian.Trains.Drawing.App.Errors;

/// <summary>
/// Catches an error of the page inside it instead of letting the app stop, and records its report
/// (<see cref="ErrorReports.RecordAsync"/>) with the page and its drawing, before its <c>ErrorContent</c> is shown.
/// </summary>
public sealed class ReportingErrorBoundary : ErrorBoundary
{
    [Inject] private ErrorReports Reports { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    /// <inheritdoc/>
    protected override async Task OnErrorAsync(Exception exception)
    {
        await base.OnErrorAsync(exception);
        await Reports.RecordAsync(exception, Navigation.ToBaseRelativePath(Navigation.Uri));
    }
}
