using System.Text.Json.Serialization;

namespace Tellurian.Trains.Drawing.App.Errors;

/// <summary>
/// What is known of an error the app caught instead of stopping (<see cref="ErrorReports"/>), so the user can report it as
/// an issue: where and when it happened, in which version and browser, the error with its stack, and the drawing that was
/// open, as it was last saved automatically.
/// </summary>
public sealed record ErrorReport
{
    /// <summary>When the error happened.</summary>
    public required DateTimeOffset At { get; init; }

    /// <summary>The app's version (<c>AppVersion.Current</c>).</summary>
    public required string AppVersion { get; init; }

    /// <summary>The browser, as the app recognised it, e.g. <c>Edge</c>.</summary>
    public required string Browser { get; init; }

    /// <summary>The UI language's culture, e.g. <c>sv-SE</c>.</summary>
    public required string Language { get; init; }

    /// <summary>The page's address, relative to the app.</summary>
    public required string Page { get; init; }

    /// <summary>The full name of the error's type, e.g. <c>System.ArgumentException</c>.</summary>
    public required string ErrorType { get; init; }

    /// <summary>The error's message.</summary>
    public required string Message { get; init; }

    /// <summary>The error and its inner errors with their stacks, as .NET writes them.</summary>
    public required string Details { get; init; }

    /// <summary>The name of the drawing that was open; null when none was.</summary>
    public string? DrawingName { get; init; }

    /// <summary>The drawing that was open, as a drawing file (JSON), as last saved automatically; null when none was.</summary>
    public string? Drawing { get; init; }
}

/// <summary>Source-generated JSON metadata for <see cref="ErrorReport"/>; trim and AOT safe.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, WriteIndented = true)]
[JsonSerializable(typeof(ErrorReport))]
internal sealed partial class ErrorReportJsonContext : JsonSerializerContext;
