using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>
/// The end profiles a converted module got from the catalogue (<see cref="DefaultEndProfiles"/>): its standard, told from
/// the widths of its end plates, and what happened at each plate.
/// </summary>
/// <param name="Standard">The standard; null when it couldn't be told from the plates.</param>
/// <param name="Plates">What happened at each end plate; empty without a standard.</param>
internal sealed record EndProfiling(ModuleStandard? Standard, IReadOnlyList<PlateEndProfile> Plates)
{
    /// <summary>
    /// The converted <paramref name="module"/> with the end profiles of its standard that fit its end plates, and what it
    /// got; without a <paramref name="catalogue"/>, the module as it is and nothing about its end profiles.
    /// </summary>
    /// <param name="module">The converted module.</param>
    /// <param name="catalogue">The catalogue with the standards and end profiles, if given.</param>
    /// <param name="scale">The modules' scale, as its denominator: 87 for H0.</param>
    public static (ModuleFileContent Content, EndProfiling? EndProfiles) Complete(Module module, Catalogue? catalogue, double scale)
    {
        ArgumentNullException.ThrowIfNull(module);
        var content = ModuleFileContent.Create(module, _ => null);
        if (catalogue is null) return (content, null);
        var scaleName = catalogue.Scales.FirstOrDefault(s => s.Denominator is { } denominator && Math.Abs((double)denominator - scale) < 0.5)?.ShortName;
        if (scaleName is null || DefaultEndProfiles.StandardOf(module.Drawing, catalogue, scaleName) is not { } standard) return (content, new(null, []));
        var result = DefaultEndProfiles.Apply(content, catalogue, standard);
        return (result.Content, new(standard, result.Plates));
    }

    /// <summary>Whether every end plate has an end profile.</summary>
    public bool IsComplete => Standard is not null && Plates.All(p => p.Outcome is PlateEndProfileOutcome.Given or PlateEndProfileOutcome.AlreadyGiven);
}
