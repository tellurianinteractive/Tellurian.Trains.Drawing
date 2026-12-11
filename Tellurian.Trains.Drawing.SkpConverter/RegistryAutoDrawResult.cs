using Tellurian.Trains.Drawing.Model.AutoDraw;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>What <see cref="RegistryAutoDraw.Draw"/> made of a Registry module.</summary>
/// <param name="Content">The module file to upload; null when the module isn't drawn whole, see <see cref="Reason"/>.</param>
/// <param name="EndProfiles">How its exits got their end profiles.</param>
/// <param name="Drawing">The auto-draw, when the end profiles were deduced.</param>
/// <param name="Reason">Why there is no <see cref="Content"/>; null when there is.</param>
internal sealed record RegistryAutoDrawResult(ModuleFileContent? Content, AutoDrawEndProfilesResult EndProfiles, AutoDrawResult? Drawing, string? Reason)
{
    /// <summary>Whether the module was drawn whole, with an end profile on every end plate.</summary>
    public bool IsDrawn => Content is not null;
}
