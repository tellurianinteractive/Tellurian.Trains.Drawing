namespace Tellurian.Trains.Drawing.Model;

/// <summary>How Module Draw names its drawing files.</summary>
public static class ModuleDrawFiles
{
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
