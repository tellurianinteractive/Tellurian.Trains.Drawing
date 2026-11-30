namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>
/// An exit with its end profile found in the catalogue (or inferred), and the end plate it is drawn on. Without an end
/// profile only the plate is drawn.
/// </summary>
/// <param name="Label">The exit's label.</param>
/// <param name="Direction">The side of the module the exit is on.</param>
/// <param name="Profile">The end profile; null for a plate that has none yet.</param>
/// <param name="PlateId">The id of the exit's end plate (<see cref="ModuleAutoDraw.PlateId"/>).</param>
/// <param name="PlateWidth">The width of the end plate, mm.</param>
/// <param name="PlateOffset">How far the end profile's centre line is from the centre of the plate, in end view X, mm.</param>
internal sealed record ResolvedExit(string Label, ExitSide Direction, EndProfile? Profile, int PlateId, double PlateWidth, double PlateOffset);
