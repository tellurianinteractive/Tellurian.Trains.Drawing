namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>The modules used in a layout drawing that one person brings (RP-2).</summary>
/// <param name="Person">The person's name; null for the modules that nobody is given for.</param>
/// <param name="Modules">The modules, by name.</param>
public sealed record PersonModules(string? Person, IReadOnlyList<ReportedModule> Modules);
