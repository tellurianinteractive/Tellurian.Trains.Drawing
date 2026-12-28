namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>A module in a report.</summary>
/// <param name="Name">What it is called in the lists.</param>
/// <param name="Owners">The owners' names, or the prefix when they aren't given; null when the module tells neither.</param>
/// <param name="Standard">The short name of its standard; null when not stated.</param>
/// <param name="Length">Its length along the track, mm; null when its drawing doesn't tell it.</param>
public sealed record ReportedModule(string Name, string? Owners, string? Standard, double? Length);
