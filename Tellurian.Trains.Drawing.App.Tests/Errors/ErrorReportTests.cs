using System.Text.Json.Nodes;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tellurian.Trains.Drawing.App.Documents;
using Tellurian.Trains.Drawing.App.Files;
using Tellurian.Trains.Drawing.App.Tests.Fakes;
using Tellurian.Trains.Drawing.App.Errors;
using Tellurian.Trains.Drawing.App.Layout;

namespace Tellurian.Trains.Drawing.App.Tests.Errors;

/// <summary>
/// An error the app catches instead of stopping: its report, kept until deleted, downloaded as a file with the drawing
/// when the user agrees, and sent as a new issue on GitHub filled in with the error.
/// </summary>
[TestClass]
public sealed class ErrorReportTests
{
    private const string DrawingJson = """{"format":"tellurian-drawing","kind":"Module"}""";

    private static ErrorReport Report(string details = "System.ArgumentException: A line segment must have a length.\n   at LineSegment..ctor()", string? drawing = DrawingJson) => new()
    {
        At = new DateTimeOffset(2026, 12, 11, 15, 30, 0, TimeSpan.FromHours(1)),
        AppVersion = "0.17.0",
        Browser = "Edge",
        Language = "sv-SE",
        Page = "drawing/9b6c1c4e-0000-4000-8000-000000000001",
        ErrorType = "System.ArgumentException",
        Message = "A line segment must have a length. (Parameter 'end')",
        Details = details,
        DrawingName = drawing is null ? null : "483 Munkeröd",
        Drawing = drawing,
    };

    [TestMethod]
    public void TheIssueIsFilledInWithTheError()
    {
        var address = ErrorReportFormat.IssueAddress(Report());

        StringAssert.StartsWith(address, ErrorReportFormat.Repository + "/issues/new?title=", StringComparison.Ordinal);
        var body = Uri.UnescapeDataString(address[(address.IndexOf("&body=", StringComparison.Ordinal) + "&body=".Length)..]);
        Assert.Contains("ArgumentException", Uri.UnescapeDataString(address));
        Assert.Contains("| Version | 0.17.0 |", body);
        Assert.Contains("| Browser | Edge |", body);
        Assert.Contains("| Drawing | 483 Munkeröd |", body);
        Assert.Contains("at LineSegment..ctor()", body);
        Assert.Contains("module-draw-error-2026-12-11-1530.json", body);
    }

    [TestMethod]
    public void LongDetailsAreCutToFitTheAddressKeepingTheirStart()
    {
        var details = string.Join('\n', Enumerable.Range(1, 2000).Select(i => $"   at Frame{i}.Method()"));

        var address = ErrorReportFormat.IssueAddress(Report(details));

        Assert.IsLessThanOrEqualTo(ErrorReportFormat.MaxIssueAddressLength, address.Length);
        var body = Uri.UnescapeDataString(address);
        Assert.Contains("Frame1.Method()", body);
        Assert.DoesNotContain("Frame2000.Method()", body);
        Assert.Contains("all of it is in the report file", body);
    }

    [TestMethod]
    public void TheTitleIsTheErrorCutToItsLength()
    {
        var title = ErrorReportFormat.IssueTitle(Report() with { Message = new string('x', 500) });

        Assert.HasCount(ErrorReportFormat.MaxTitleLength, title);
        StringAssert.StartsWith(title, "ArgumentException: ", StringComparison.Ordinal);
    }

    [TestMethod]
    public void TheReportFileHasTheDrawingOnlyWhenTheUserAgrees()
    {
        var withDrawing = JsonNode.Parse(ErrorReportFormat.FileContent(Report(), includeDrawing: true))!;
        var without = JsonNode.Parse(ErrorReportFormat.FileContent(Report(), includeDrawing: false))!;

        Assert.AreEqual("Module", withDrawing["drawing"]!["kind"]!.GetValue<string>(), "The drawing is a drawing file inside the report.");
        Assert.AreEqual("483 Munkeröd", withDrawing["drawingName"]!.GetValue<string>());
        Assert.IsNull(without["drawing"]);
        Assert.IsNull(without["drawingName"]);
        Assert.AreEqual("0.17.0", without["appVersion"]!.GetValue<string>());
    }

    [TestMethod]
    public void TheDraftIsKnownFromTheDrawingPagesAddress()
    {
        var id = Guid.NewGuid();

        Assert.AreEqual(id, ErrorReports.DraftId($"drawing/{id}"));
        Assert.AreEqual(id, ErrorReports.DraftId($"/drawing/{id}?x=1"));
        Assert.IsNull(ErrorReports.DraftId("catalogue"));
        Assert.IsNull(ErrorReports.DraftId(""));
    }

    [TestMethod]
    public async Task AnErrorOnADrawingPageIsReportedWithItsDrawingAndKeptUntilDeleted()
    {
        using var context = new AppTestContext();
        var draft = await context.Services.GetRequiredService<DrawingDocuments>().CreateAsync(TestDrawings.EndProfile());
        var reports = context.Services.GetRequiredService<ErrorReports>();

        var report = await reports.RecordAsync(new InvalidOperationException("Broken"), $"drawing/{draft.Id}");

        Assert.AreEqual(draft.Name, report.DrawingName);
        Assert.AreEqual(draft.Json, report.Drawing);
        Assert.AreEqual(AppVersion.Current, report.AppVersion);
        Assert.Contains("Broken", report.Details);
        var later = new ErrorReports(context.Workbench, context.Services.GetRequiredService<BrowserEnvironment>(), context.Time);
        await later.LoadAsync();
        Assert.AreEqual(report.Details, later.Last?.Details, "Kept for after a reload.");

        await later.DeleteAsync();
        var afterDelete = new ErrorReports(context.Workbench, context.Services.GetRequiredService<BrowserEnvironment>(), context.Time);
        await afterDelete.LoadAsync();
        Assert.IsNull(afterDelete.Last);
    }

    [TestMethod]
    public void AnErrorOfThePageIsShownWithAReportInsteadOfStoppingTheApp()
    {
        using var context = new AppTestContext();
        var layout = context.Render<MainLayout>(p => p.Add(x => x.Body, (RenderFragment)(b =>
        {
            b.OpenComponent<FailingPage>(0);
            b.CloseComponent();
        })));

        layout.WaitForElement("#error-panel");
        Assert.AreEqual("InvalidOperationException: The page broke.", ErrorReportFormat.IssueTitle(context.Services.GetRequiredService<ErrorReports>().Last!));

        layout.Find("#error-panel-report").Click();

        Assert.AreEqual("InvalidOperationException: The page broke.", layout.Find("#error-report-error").TextContent);
        StringAssert.StartsWith(layout.Find("#error-report-issue").GetAttribute("href"), ErrorReportFormat.Repository, StringComparison.Ordinal);
        Assert.IsNotNull(layout.Find("#error-report-button"), "The header offers the report until it is deleted.");

        layout.Find("#error-report-delete").Click();

        Assert.IsEmpty(layout.FindAll("#error-report-button"));
        Assert.IsEmpty(layout.FindAll(".error-report"));
    }

    /// <summary>A page that fails as it is shown.</summary>
    private sealed class FailingPage : ComponentBase
    {
        protected override void OnInitialized() => throw new InvalidOperationException("The page broke.");
    }
}
