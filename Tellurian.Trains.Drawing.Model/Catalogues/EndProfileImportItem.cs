using Tellurian.Trains.Drawing.Model.EndProfiles;

namespace Tellurian.Trains.Drawing.Model.Catalogues;

/// <summary>An imported end profile, the existing profile it matches (if any), and what differs.</summary>
public sealed record EndProfileImportItem(EndProfile Imported, EndProfile? Existing, EndProfileImportStatus Status, EndProfileChanges Changes)
{
    /// <summary>
    /// A newer version of an end profile in the catalogue: one that differs and has the same id, e.g. the Module
    /// Registry's when it is fetched again, whose revision isn't lower than the catalogue's.
    /// </summary>
    public bool IsUpdate =>
        Status == EndProfileImportStatus.Changed && Existing is not null && Existing.Id == Imported.Id && Imported.Revision >= Existing.Revision;

    /// <summary>
    /// Whether the item is chosen until the user says otherwise: new profiles, merged ones and updates. A profile that
    /// differs from another one with the same designation, or that is an older revision, is left for the user to choose.
    /// </summary>
    public bool IsChosenByDefault => Status is EndProfileImportStatus.New or EndProfileImportStatus.Merged || IsAlwaysApplied || IsUpdate;

    /// <summary>Whether the item is applied whatever the user chooses: an update from the Module Registry, which is the master of its end profiles.</summary>
    public bool IsAlwaysApplied => Status == EndProfileImportStatus.Updated;
}
