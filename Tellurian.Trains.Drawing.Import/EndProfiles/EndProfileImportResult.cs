namespace Tellurian.Trains.Drawing.Import.EndProfiles;

/// <summary>The result of <see cref="EndProfileDxfImporter.Import(Stream, string, EndProfileImportOptions?)"/>.</summary>
public sealed record EndProfileImportResult
{
    /// <summary>
    /// The imported end profile: its plate, tracks and screw holes, without standards. Null when no end plate could be
    /// recognised.
    /// </summary>
    public EndProfile? EndProfile { get; init; }

    /// <summary>What the user should know about the import.</summary>
    public required IReadOnlyList<ImportFinding> Findings { get; init; }

    /// <summary>True when an end profile was imported.</summary>
    public bool IsImported => EndProfile is not null;
}
