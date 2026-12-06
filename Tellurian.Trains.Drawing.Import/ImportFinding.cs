namespace Tellurian.Trains.Drawing.Import;

/// <summary>
/// Something found while importing a module drawing that the user should know about. The message is in English; UIs can
/// localise by <see cref="Code"/>, with <see cref="Count"/> and <see cref="At"/> as its values.
/// </summary>
/// <param name="Code">What it is about.</param>
/// <param name="Message">A description in English.</param>
public sealed record ImportFinding(ImportFindingCode Code, string Message)
{
    /// <summary>How many, when it is about several things.</summary>
    public int? Count { get; init; }

    /// <summary>Where it is, in the coordinates of the imported module; null when it is about the whole drawing.</summary>
    public Point? At { get; init; }

    /// <inheritdoc/>
    public override string ToString() => Message;
}
