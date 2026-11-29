namespace Tellurian.Trains.Drawing.Model;

/// <summary>
/// Writes Module Draw's drawing files through the shared <see cref="DrawingFileSerializer"/>, always with
/// <see cref="ModuleDrawVersion.Current"/> as their <c>appVersion</c>, so no file is written with the library's version
/// instead. Module Draw writes drawing files only through this class.
/// </summary>
public static class ModuleDrawFiles
{
    /// <summary>The end profile as a file written by this version of Module Draw.</summary>
    public static string Serialize(EndProfile endProfile) => DrawingFileSerializer.Serialize(endProfile, ModuleDrawVersion.Current);

    /// <summary>The module as a file written by this version of Module Draw.</summary>
    public static string Serialize(ModuleFileContent module) => DrawingFileSerializer.Serialize(module, ModuleDrawVersion.Current);

    /// <summary>The catalogue as a file written by this version of Module Draw.</summary>
    public static string Serialize(Catalogue catalogue) => DrawingFileSerializer.Serialize(catalogue, ModuleDrawVersion.Current);

    /// <summary>The locality drawing as a file written by this version of Module Draw.</summary>
    public static string Serialize(LocalityDrawing locality) => DrawingFileSerializer.Serialize(locality, ModuleDrawVersion.Current);

    /// <summary>The layout drawing as a file written by this version of Module Draw.</summary>
    public static string Serialize(LayoutDrawing layoutDrawing) => DrawingFileSerializer.Serialize(layoutDrawing, ModuleDrawVersion.Current);

    /// <summary>
    /// The file <paramref name="json"/> at the current schema version, written by this version of Module Draw when it
    /// was at an earlier one; a file already at the current version is returned as it is.
    /// </summary>
    public static string AtCurrentVersion(string json) => DrawingFileSerializer.AtCurrentVersion(json, ModuleDrawVersion.Current);

    /// <summary>
    /// The file name with a legacy extension (<c>.tdhall</c>) or a former one (<c>.hall.json</c>) replaced by the
    /// current one (<c>.locality.json</c>); other names are kept.
    /// </summary>
    public static string WithCurrentExtension(string fileName, DrawingFileKind kind)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return DrawingFileFormat.FormerExtension(kind) is { } former && fileName.EndsWith(former, StringComparison.OrdinalIgnoreCase)
            ? $"{fileName[..^former.Length]}{DrawingFileFormat.Extension(kind)}"
            : DrawingFileFormat.WithCurrentExtension(fileName, kind);
    }
}
