using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>
/// The end profiles a converted module got from the catalogue (<see cref="DefaultEndProfiles"/>), each plate on its own,
/// and the module's standard.
/// </summary>
/// <param name="Standard">The module's standard; null when it isn't known, as for plates of two standards.</param>
/// <param name="Plates">What happened at each end plate; empty when the catalogue hasn't got the scale.</param>
internal sealed record EndProfiling(ModuleStandard? Standard, IReadOnlyList<PlateEndProfile> Plates)
{
    /// <summary>
    /// The converted <paramref name="module"/> with the end profiles of its scale that fit its end plates, and what it got;
    /// without a <paramref name="catalogue"/>, the module as it is and nothing about its end profiles.
    /// </summary>
    /// <param name="module">The converted module.</param>
    /// <param name="catalogue">The catalogue with the standards and end profiles, if given.</param>
    /// <param name="scale">The modules' scale, as its denominator: 87 for H0.</param>
    /// <param name="standardName">The short name of the module's standard, as the Module Registry has it; null when unknown.</param>
    public static (ModuleFileContent Content, EndProfiling? EndProfiles) Complete(Module module, Catalogue? catalogue, double scale, string? standardName = null)
    {
        ArgumentNullException.ThrowIfNull(module);
        var content = ModuleFileContent.Create(module, _ => null);
        if (catalogue is null) return (content, null);
        var scaleName = catalogue.Scales.FirstOrDefault(s => s.Denominator is { } denominator && Math.Abs((double)denominator - scale) < 0.5)?.ShortName;
        if (scaleName is null) return (content, new(null, []));
        var standard = standardName is null ? null : catalogue.Standards.FirstOrDefault(s =>
            string.Equals(s.ShortName, standardName, StringComparison.OrdinalIgnoreCase) && string.Equals(s.ScaleName, scaleName, StringComparison.OrdinalIgnoreCase));
        var result = DefaultEndProfiles.Apply(content, catalogue, scaleName, standard);
        return (result.Content, new(result.Content.Module.Standard, result.Plates));
    }

    /// <summary>Whether every end plate has an end profile.</summary>
    public bool IsComplete => Plates.Count > 0 && Plates.All(p => p.Outcome is PlateEndProfileOutcome.Given or PlateEndProfileOutcome.AlreadyGiven);
}
