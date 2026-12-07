namespace Tellurian.Trains.Drawing.Import.Recognition;

/// <summary>A turntable found in a drawing (<see cref="TurntableFinder"/>), in the drawing's coordinates.</summary>
/// <param name="Center">The middle of its circle.</param>
/// <param name="Diameter">The diameter of its circle, mm.</param>
internal sealed record FoundTurntable(Point Center, double Diameter)
{
    /// <summary>Whether <paramref name="point"/> is on the rim, within <paramref name="tolerance"/> mm.</summary>
    public bool IsOnRim(Point point, double tolerance) => Math.Abs(point.DistanceTo(Center) - (Diameter / 2)) <= tolerance;
}
