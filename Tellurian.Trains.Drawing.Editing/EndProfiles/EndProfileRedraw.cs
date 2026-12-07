namespace Tellurian.Trains.Drawing.Editing.EndProfiles;

/// <summary>
/// A new drawing of an end profile that is already in the catalogue, such as one imported from the standard's DXF
/// drawing or made from a template for a profile without a shape: the drawing keeps what identifies the profile, so
/// saving it replaces the profile in the catalogue and the Module Registry knows it as the same profile.
/// </summary>
public static class EndProfileRedraw
{
    /// <summary>
    /// <paramref name="drawing"/> as a drawing of <paramref name="existing"/>: with its id, designation, short name,
    /// scale, standards (when it has any), whether it is the default, source, external references, revision and revision
    /// log, and its screw hole pattern unless it has none. The shape, tracks and screw holes are the drawing's.
    /// </summary>
    public static EndProfile Of(EndProfile existing, EndProfile drawing)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing.With(p =>
        {
            p.Id = existing.Id;
            p.Designation = existing.Designation;
            p.ShortName = existing.ShortName;
            p.Scale = existing.Scale;
            if (existing.Standards.Count > 0) p.Standards = [.. existing.Standards];
            p.IsDefault = existing.IsDefault;
            p.Source = existing.Source ?? drawing.Source;
            p.ExternalReferences = existing.ExternalReferences is null ? null : new(existing.ExternalReferences, StringComparer.Ordinal);
            p.ScrewHolePattern = existing.ScrewHolePattern ?? drawing.ScrewHolePattern;
            p.Revision = existing.Revision;
            p.RevisionLog = [.. existing.RevisionLog];
        });
    }
}
