namespace Tellurian.Trains.Drawing.Model.Catalogues;

/// <summary>How an imported end profile relates to the catalogue.</summary>
public enum EndProfileImportStatus
{
    /// <summary>The catalogue has no profile with the same id or designation and scale.</summary>
    New,

    /// <summary>The catalogue has the same profile.</summary>
    Unchanged,

    /// <summary>The catalogue has the profile, but its drawing or properties differ.</summary>
    Changed,

    /// <summary>
    /// The catalogue has a drawing with the same designation, scale and standard, but another id, and the import has no
    /// drawing of it, e.g. from the Module Registry: they become one end profile, the imported one with the drawing.
    /// </summary>
    Merged,

    /// <summary>
    /// The Module Registry's end profile, which the catalogue has by its Registry id or id, differs from the catalogue's.
    /// The Registry is the master of the end profiles that come from it, so it always replaces the catalogue's, with the
    /// Registry's id; references to a former id move to it. When the Registry has no drawing, or an older revision than
    /// the catalogue's, the catalogue's drawing is kept, with the Registry's designation, standards and references.
    /// </summary>
    Updated,
}
