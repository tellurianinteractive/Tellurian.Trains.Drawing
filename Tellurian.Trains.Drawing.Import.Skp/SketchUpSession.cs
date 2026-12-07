using static Tellurian.Trains.Drawing.Import.Skp.Native.SketchUpApi;

namespace Tellurian.Trains.Drawing.Import.Skp;

/// <summary>
/// The SketchUp API, initialised, for importing module drawings from SketchUp files. Dispose it when done; files are
/// read one at a time.
/// </summary>
public sealed class SketchUpSession : IDisposable
{
    private readonly Lock _sync = new();
    private bool _disposed;

    private SketchUpSession() => SUInitialize();

    /// <summary>
    /// Loads the SketchUp API at <paramref name="libraryPath"/> (see <see cref="SketchUpLibrary.Find"/>) and initialises it.
    /// </summary>
    /// <exception cref="DllNotFoundException">The library can't be loaded.</exception>
    public static SketchUpSession Open(string libraryPath)
    {
        SketchUpLibrary.Load(libraryPath);
        return new SketchUpSession();
    }

    /// <summary>
    /// Imports the module drawn in the SketchUp file at <paramref name="path"/>, naming it <paramref name="name"/>, with
    /// the same recognition as a DXF file (<see cref="ModuleImporter"/>); in H0 unless <paramref name="options"/> give
    /// another scale.
    /// </summary>
    public SkpImportResult Import(string path, string name, ImportOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            SkpDrawing drawing;
            try
            {
                drawing = SkpReader.Read(Path.GetFullPath(path));
            }
            catch (InvalidDataException ex)
            {
                return new() { Import = new() { Findings = [new(ImportFindingCode.UnreadableFile, ex.Message)] } };
            }
            return new()
            {
                Import = ModuleImporter.Import(drawing.Drawing, name, options),
                SketchUpVersion = drawing.Drawing.Version,
                Depth = drawing.Depth,
                IsMoreRecentThanApi = drawing.IsMoreRecentThanApi,
            };
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            SUTerminate();
        }
    }
}
