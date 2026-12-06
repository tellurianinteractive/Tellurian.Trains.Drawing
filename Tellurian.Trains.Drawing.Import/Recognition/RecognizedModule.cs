namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>A module recognised in a drawing (<see cref="ModuleRecognizer"/>), in the drawing's coordinates.</summary>
/// <param name="Outline">The module's outline, counter-clockwise.</param>
/// <param name="WorkAreas">The work areas beside it.</param>
/// <param name="Dividers">The section dividers, each from edge to edge.</param>
/// <param name="Tracks">The tracks as straight lines; those that reach the edge end on it.</param>
internal sealed record RecognizedModule(
    IReadOnlyList<Point> Outline,
    IReadOnlyList<IReadOnlyList<Point>> WorkAreas,
    IReadOnlyList<IReadOnlyList<Point>> Dividers,
    IReadOnlyList<(Point Start, Point End)> Tracks);
