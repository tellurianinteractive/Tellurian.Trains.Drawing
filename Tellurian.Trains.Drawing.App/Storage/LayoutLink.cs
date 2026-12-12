namespace Tellurian.Trains.Drawing.App.Storage;

/// <summary>The layout drawing that a module draft was opened from, where its changes are to be used (HP-16).</summary>
/// <param name="LayoutDrawingId">The id of the layout drawing, which is a draft too.</param>
/// <param name="LayoutName">The layout drawing's name.</param>
/// <param name="ModuleId">The module's id in the layout drawing.</param>
/// <param name="IsFromRegistry">
/// The module was downloaded from the Module Registry: its changes are saved there, and the layout drawing gets the module
/// as the Registry then has it. Otherwise the layout drawing gets the changes directly.
/// </param>
/// <param name="HasChanges">The draft has changes that the layout drawing doesn't have.</param>
public sealed record LayoutLink(Guid LayoutDrawingId, string LayoutName, int ModuleId, bool IsFromRegistry, bool HasChanges = false);
