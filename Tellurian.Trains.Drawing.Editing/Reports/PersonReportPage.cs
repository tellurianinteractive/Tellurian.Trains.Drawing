namespace Tellurian.Trains.Drawing.Editing.Reports;

/// <summary>A page of the report of modules by responsible person.</summary>
/// <param name="Persons">The persons on the page, each with all the modules they bring.</param>
/// <param name="Scale">How large the list is written: 1, or less when the modules of its only person wouldn't fit otherwise.</param>
public sealed record PersonReportPage(IReadOnlyList<PersonModules> Persons, double Scale);
