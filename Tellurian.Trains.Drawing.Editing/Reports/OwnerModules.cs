namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>The modules of one owner that are used in a layout drawing (RP-2).</summary>
/// <param name="Owner">The owners' names, or the prefix when they aren't given; null when the modules tell neither.</param>
/// <param name="Modules">The modules, by name.</param>
public sealed record OwnerModules(string? Owner, IReadOnlyList<ReportedModule> Modules);
