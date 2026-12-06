namespace Tellurian.Trains.Drawing.Import;

/// <summary>The result of <see cref="ModuleImporter.Import(Stream, string)"/>.</summary>
public sealed record ModuleImportResult
{
    /// <summary>
    /// The imported module: its outline with end plates where tracks reach the edge, its sections, work areas and tracks,
    /// drawn by hand. Its end plates have no end profiles yet. Null when no module could be recognised.
    /// </summary>
    public Module? Module { get; init; }

    /// <summary>What the user should know about the import.</summary>
    public required IReadOnlyList<ImportFinding> Findings { get; init; }

    /// <summary>True when a module was imported.</summary>
    public bool IsImported => Module is not null;
}
