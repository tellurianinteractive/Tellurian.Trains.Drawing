namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>A page of the report of modules by owner.</summary>
/// <param name="Owners">The owners on the page, each with all its modules.</param>
/// <param name="Scale">How large the list is written: 1, or less when the modules of its only owner wouldn't fit otherwise.</param>
public sealed record OwnerReportPage(IReadOnlyList<OwnerModules> Owners, double Scale);
