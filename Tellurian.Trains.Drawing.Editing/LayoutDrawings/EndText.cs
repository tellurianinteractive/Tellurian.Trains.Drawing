using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// What is written at an end of a placed module in a layout drawing: its letter, upright just inside its end plate, and further
/// in its end profile's name, along the module from the letter and readable as the module is turned in the locality.
/// </summary>
/// <param name="Letter">The end's letter.</param>
/// <param name="LetterAt">The centre of the letter, in the locality.</param>
/// <param name="Profile">The end profile's short name or designation; null when the end has no end profile.</param>
/// <param name="ProfileAt">Where the end profile's name begins, next to the letter, in the locality.</param>
/// <param name="ProfileDirection">The direction from the end into the module, which the name is written along.</param>
/// <param name="ProfileReadsInward">Whether the name reads from the letter into the module; otherwise it is turned to be upright, and ends at <paramref name="ProfileAt"/>.</param>
public sealed record EndText(string Letter, Point LetterAt, string? Profile, Point ProfileAt, Angle ProfileDirection, bool ProfileReadsInward)
{
    /// <summary>The text height of an end's letter, mm.</summary>
    public const double LetterSize = 60;

    /// <summary>The text height of an end profile's name, mm.</summary>
    public const double ProfileSize = LetterSize * 0.6;

    /// <summary>How far inside its end plate the centre of an end's letter is, mm.</summary>
    public const double LetterDepth = LetterSize * 1.2;

    /// <summary>How far inside its end plate an end profile's name begins, mm: past the letter, whichever way it is turned.</summary>
    public const double ProfileDepth = LetterDepth + LetterSize * 0.8;

    /// <summary>The texts at the lettered ends of <paramref name="module"/>; the end profiles' names only when <paramref name="showsEndProfiles"/>.</summary>
    public static IEnumerable<EndText> Of(SceneModule module, Func<Guid, EndProfile?> endProfiles, bool showsEndProfiles)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(endProfiles);
        foreach (var end in module.Placed.Module.Drawing.Exits.Where(e => !string.IsNullOrWhiteSpace(e.Label)))
        {
            var inward = (module.Placement.Rotation + end.Pose.Heading + Angle.Half).Signed;
            var profile = showsEndProfiles ? end.EndProfileFrom(endProfiles)?.ShortNameOrDesignation ?? end.EndProfile?.Name : null;
            yield return new(end.Label, module.Placement.Apply(end.Pose.Position - end.Pose.Forward * LetterDepth), profile,
                module.Placement.Apply(end.Pose.Position - end.Pose.Forward * ProfileDepth), inward, Math.Abs(inward.Degrees) <= 90);
        }
    }
}
