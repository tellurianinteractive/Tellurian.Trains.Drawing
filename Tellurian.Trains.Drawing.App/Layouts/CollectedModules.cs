using Tellurian.Trains.Drawing.App.Catalogues;

namespace Tellurian.Trains.Drawing.App.Layouts;

/// <summary>Module files gathered for a layout drawing, and those that couldn't be read.</summary>
/// <param name="Modules">The modules read.</param>
/// <param name="Problems">The files that couldn't be read, and why.</param>
/// <param name="RegistryLayoutId">The Registry's id of the meeting layout they are registered for; null for files.</param>
public sealed record CollectedModules(IReadOnlyList<CollectedModule> Modules, IReadOnlyList<ImportProblem> Problems, int? RegistryLayoutId);

/// <summary>A module file gathered for a layout drawing.</summary>
/// <param name="Source">The file's name, or the module's id in the Registry.</param>
/// <param name="File">The module file.</param>
/// <param name="ResponsiblePerson">Who brings it to the meeting, as registered in the Registry; null for a file.</param>
public sealed record CollectedModule(string Source, ModuleFileContent File, string? ResponsiblePerson = null);

/// <summary>A module of a layout drawing that something is done for, e.g. drawing it.</summary>
public sealed record LayoutModuleTarget(LayoutDrawing Plan, PlacedModule Placed);

/// <summary>How taking a module's changes back to its layout drawing went.</summary>
public enum LayoutModuleSaveStatus
{
    /// <summary>The layout drawing has the changes; for a module from the Registry, as read back from it.</summary>
    Saved,
    /// <summary>The layout drawing, or the module in it, doesn't exist any more.</summary>
    NoLayoutDrawing,
    /// <summary>The Registry didn't save the drawing, so the layout drawing isn't changed either.</summary>
    NotUploaded,
    /// <summary>The Registry saved the drawing, but it couldn't be read back, so the layout drawing isn't changed.</summary>
    NotReadBack,
}

/// <summary>The status, and the Registry's answer when it didn't save the drawing.</summary>
public sealed record LayoutModuleSaved(LayoutModuleSaveStatus Status, DrawingUploadResult? Upload = null);
