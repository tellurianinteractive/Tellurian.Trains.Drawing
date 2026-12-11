namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>What <see cref="AutoDrawEndProfiles.Deduce"/> did.</summary>
/// <param name="Parameters">The parameters with every exit's end profile given by id; the parameters as they were when <see cref="IsDeduced"/> is false.</param>
/// <param name="Problem">Why the end profiles couldn't be given; <see cref="AutoDrawEndProfilesProblem.None"/> when they were.</param>
/// <param name="Message">What was deduced or what was missing, in English, for a report.</param>
/// <param name="Default">The default end profile given to exits without one, if any was needed.</param>
public sealed record AutoDrawEndProfilesResult(AutoDrawParameters Parameters, AutoDrawEndProfilesProblem Problem, string Message, EndProfile? Default = null)
{
    /// <summary>Whether every exit has an end profile that is drawn in the catalogue.</summary>
    public bool IsDeduced => Problem == AutoDrawEndProfilesProblem.None;
}
