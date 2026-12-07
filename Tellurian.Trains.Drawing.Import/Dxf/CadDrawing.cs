namespace Tellurian.Trains.Drawing.Import.Dxf;

/// <summary>The lines of a CAD drawing in plan, in millimetres, as read from a file.</summary>
internal sealed record CadDrawing
{
    /// <summary>The lines, with arcs and polylines as straight lines and blocks inserted where they are placed.</summary>
    public required IReadOnlyList<CadLine> Lines { get; init; }

    /// <summary>
    /// The same lines with arcs and circles as they are drawn, for drawings whose curves matter, such as end profiles;
    /// empty when the reader doesn't keep them.
    /// </summary>
    public IReadOnlyList<CadShape> Shapes { get; init; } = [];

    /// <summary>The kinds of entities that were left out, such as text and dimensions, with how many of each.</summary>
    public IReadOnlyDictionary<string, int> IgnoredEntities { get; init; } = new Dictionary<string, int>(StringComparer.Ordinal);

    /// <summary>Whether the file states its units; when it doesn't, they are taken to be millimetres.</summary>
    public bool HasUnits { get; init; }

    /// <summary>The CAD version the file was written as, e.g. "AC1014"; null when it doesn't say.</summary>
    public string? Version { get; init; }
}
