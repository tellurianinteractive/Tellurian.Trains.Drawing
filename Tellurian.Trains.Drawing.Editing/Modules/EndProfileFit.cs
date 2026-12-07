namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// An end profile whose tracks meet tracks that end on an end plate (<see cref="EndProfileFitting"/>): where on the plate
/// and which way round it goes.
/// </summary>
/// <param name="Profile">The end profile.</param>
/// <param name="Orientation">How it is built at the exit: mirrored when only its mirror image fits.</param>
/// <param name="PlateOffset">The offset of its centre line from the plate's centre, in end view X (<see cref="ModuleExit.PlateOffset"/>).</param>
/// <param name="Tracks">The track ends it meets, in end view X from the plate's centre.</param>
/// <param name="IsWithinPlate">Whether the end profile lies within the plate at that offset.</param>
/// <param name="WidthDifference">How much the end profile's width differs from the plate's, mm.</param>
public sealed record EndProfileFit(EndProfile Profile, ProfileOrientation Orientation, double PlateOffset, IReadOnlyList<double> Tracks, bool IsWithinPlate, double WidthDifference);
