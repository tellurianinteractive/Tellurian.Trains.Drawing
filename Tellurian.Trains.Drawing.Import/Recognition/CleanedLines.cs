using Tellurian.Trains.Drawing.Import.Topology;

namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>The lines of a drawing without text and other closed shapes (<see cref="TextRemoval"/>).</summary>
/// <param name="Network">The lines that remain.</param>
/// <param name="RemovedShapes">How many closed shapes were taken out.</param>
/// <param name="Joins">How many tracks were joined across text.</param>
/// <param name="Turntables">The centres of the shapes taken out that may be turntables.</param>
internal sealed record CleanedLines(LineNetwork Network, int RemovedShapes, int Joins, IReadOnlyList<Point> Turntables);
