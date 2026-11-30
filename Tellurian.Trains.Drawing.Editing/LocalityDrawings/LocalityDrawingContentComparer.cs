using System.Text.Json;

namespace Tellurian.Trains.Drawing.Editing.LocalityDrawings;

/// <summary>
/// Compares localities by what they contain, as written to a file: the shared model's <see cref="LocalityDrawing"/> is a mutable class
/// that every edit copies, so two equal drawings are two objects, and a command that changes nothing adds no undo step.
/// </summary>
public sealed class LocalityDrawingContentComparer : IEqualityComparer<LocalityDrawing>
{
    /// <summary>The comparer.</summary>
    public static LocalityDrawingContentComparer Comparer { get; } = new();

    /// <inheritdoc/>
    public bool Equals(LocalityDrawing? x, LocalityDrawing? y) =>
        ReferenceEquals(x, y) || (x is not null && y is not null && Json(x) == Json(y));

    /// <inheritdoc/>
    public int GetHashCode(LocalityDrawing obj) => Json(obj).GetHashCode(StringComparison.Ordinal);

    private static string Json(LocalityDrawing locality) => JsonSerializer.Serialize(locality, DrawingJsonContext.Default.LocalityDrawing);
}
