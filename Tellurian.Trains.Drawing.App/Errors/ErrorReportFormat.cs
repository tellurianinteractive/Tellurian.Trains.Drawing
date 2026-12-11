using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tellurian.Trains.Drawing.App.Errors;

/// <summary>
/// An <see cref="ErrorReport"/> as the user sends it: a file to download, and a new issue on GitHub filled in with what the
/// developers need to find the error. The issue is written in English, for the developers; the user adds what they did.
/// </summary>
public static class ErrorReportFormat
{
    /// <summary>The app's repository on GitHub, where issues are reported.</summary>
    public const string Repository = "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing";

    /// <summary>
    /// The longest address of a new issue: browsers and GitHub take longer ones, but some proxies don't. The error's details
    /// are cut to fit; all of them are in the report file.
    /// </summary>
    public const int MaxIssueAddressLength = 7500;

    /// <summary>The longest title of an issue, characters.</summary>
    public const int MaxTitleLength = 120;

    /// <summary>The name of the report file, from when the error happened, e.g. <c>module-draw-error-2026-12-11-1530.json</c>.</summary>
    public static string FileName(ErrorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return $"module-draw-error-{report.At.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture)}.json";
    }

    /// <summary>
    /// The report file: the report as JSON, with the drawing as a drawing file inside it when <paramref name="includeDrawing"/>
    /// is true and there was one, so it can be saved from the report and opened in the app.
    /// </summary>
    public static string FileContent(ErrorReport report, bool includeDrawing)
    {
        ArgumentNullException.ThrowIfNull(report);
        var node = JsonSerializer.SerializeToNode(report with { Drawing = null }, ErrorReportJsonContext.Default.ErrorReport)!.AsObject();
        if (includeDrawing && report.Drawing is { } drawing)
        {
            try
            {
                node["drawing"] = JsonNode.Parse(drawing);
            }
            catch (JsonException)
            {
                // A drawing that isn't JSON is the kind of thing a report is for: it is sent as text.
                node["drawing"] = drawing;
            }
        }
        else
        {
            node.Remove("drawingName");
        }
        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>The title of the issue: the error's type and message, cut to <see cref="MaxTitleLength"/>.</summary>
    public static string IssueTitle(ErrorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var title = $"{ShortType(report.ErrorType)}: {FirstLine(report.Message)}";
        return title.Length <= MaxTitleLength ? title : string.Concat(title.AsSpan(0, MaxTitleLength - 1), "…");
    }

    /// <summary>
    /// The address of a new issue on GitHub with <see cref="IssueTitle"/> and a description of the error: where and when, in
    /// which version, browser and language, the error's details, cut to fit <see cref="MaxIssueAddressLength"/>, and where
    /// to put the report file and what the user did.
    /// </summary>
    public static string IssueAddress(ErrorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var lines = report.Details.ReplaceLineEndings("\n").Split('\n').ToList();
        var isCut = false;
        while (true)
        {
            var body = IssueBody(report, string.Join('\n', lines), isCut);
            var address = $"{Repository}/issues/new?title={Uri.EscapeDataString(IssueTitle(report))}&body={Uri.EscapeDataString(body)}";
            if (address.Length <= MaxIssueAddressLength || lines.Count == 0) return address;
            // The start is kept: the error and the frames where it happened.
            lines.RemoveAt(lines.Count - 1);
            isCut = true;
        }
    }

    private static string IssueBody(ErrorReport report, string details, bool isCut)
    {
        var body = new StringBuilder();
        body.AppendLine("**What I was doing:**").AppendLine().AppendLine("<!-- Please describe what you did just before the error. -->").AppendLine();
        body.AppendLine($"**Error:** `{ShortType(report.ErrorType)}`: {FirstLine(report.Message)}").AppendLine();
        body.AppendLine("| | |").AppendLine("|---|---|");
        body.AppendLine($"| Version | {report.AppVersion} |");
        body.AppendLine($"| Browser | {report.Browser} |");
        body.AppendLine($"| Language | {report.Language} |");
        body.AppendLine($"| Page | {report.Page} |");
        body.AppendLine($"| Time | {report.At.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)} |");
        if (report.DrawingName is { } name) body.AppendLine($"| Drawing | {name} |");
        body.AppendLine().AppendLine("<details><summary>Details</summary>").AppendLine().AppendLine("```");
        body.AppendLine(isCut ? details + "\n… (all of it is in the report file)" : details);
        body.AppendLine("```").AppendLine().AppendLine("</details>").AppendLine();
        body.AppendLine($"<!-- Please drag the downloaded report file, {FileName(report)}, here. -->");
        return body.ToString();
    }

    private static string ShortType(string type) => type[(type.LastIndexOf('.') + 1)..];

    private static string FirstLine(string text) => text.ReplaceLineEndings("\n").Split('\n')[0].Trim();
}
