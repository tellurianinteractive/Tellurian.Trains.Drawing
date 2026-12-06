using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Tellurian.Trains.Drawing.Import.Skp.Native;

namespace Tellurian.Trains.Drawing.Import.Skp;

/// <summary>
/// Finds and loads the SketchUp C API, <c>SketchUpAPI.dll</c> (Windows x64), which isn't in the repository: from the
/// SketchUp C SDK (download with a Trimble ID) or a SketchUp installation. An API can open files of its own SketchUp
/// version and earlier; from SDK 2021 also later ones.
/// </summary>
public static class SketchUpLibrary
{
    /// <summary>The environment variable that may name the library or its folder.</summary>
    public const string EnvironmentVariable = "SKETCHUP_SDK";

    /// <summary>The library's file name.</summary>
    public const string FileName = "SketchUpAPI.dll";

    private static readonly Lock Sync = new();
    private static string? _loaded;

    /// <summary>The library loaded by <see cref="Load"/>; null until then.</summary>
    public static string? Loaded => _loaded;

    /// <summary>
    /// The library to use: <paramref name="path"/> (the file or its folder) when given, else the one named by
    /// <see cref="EnvironmentVariable"/>, else one beside the program, else the latest in a SketchUp installation under
    /// Program Files; null when there is none.
    /// </summary>
    public static string? Find(string? path = null)
    {
        if (!string.IsNullOrWhiteSpace(path)) return InFileOrFolder(path);
        if (Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } fromEnvironment) return InFileOrFolder(fromEnvironment);
        if (InFileOrFolder(AppContext.BaseDirectory) is { } besideProgram) return besideProgram;
        return Installed().FirstOrDefault();
    }

    /// <summary>The libraries of the SketchUp installations under Program Files, latest version first.</summary>
    public static IReadOnlyList<string> Installed()
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var root = Path.Combine(programFiles, "SketchUp");
        if (string.IsNullOrEmpty(programFiles) || !Directory.Exists(root)) return [];
        return [.. Directory.EnumerateDirectories(root)
            .Select(folder => Path.Combine(folder, FileName))
            .Where(File.Exists)
            .OrderByDescending(file => Version.TryParse(FileVersionInfo.GetVersionInfo(file).FileVersion, out var version) ? version : new Version())];
    }

    /// <summary>
    /// Uses the library at <paramref name="libraryPath"/> for the SketchUp API of this process. A process uses one
    /// library: loading another later fails.
    /// </summary>
    /// <exception cref="InvalidOperationException">Another library is already loaded.</exception>
    /// <exception cref="DllNotFoundException">The library can't be loaded, e.g. because it isn't for Windows x64.</exception>
    public static void Load(string libraryPath)
    {
        var fullPath = Path.GetFullPath(libraryPath);
        lock (Sync)
        {
            if (_loaded is not null)
            {
                if (string.Equals(_loaded, fullPath, StringComparison.OrdinalIgnoreCase)) return;
                throw new InvalidOperationException($"The SketchUp API {_loaded} is already in use.");
            }
            // Loading by full path lets Windows find the libraries it depends on in its own folder.
            var handle = NativeLibrary.Load(fullPath);
            NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (name, _, _) => string.Equals(name, SketchUpApi.Library, StringComparison.Ordinal) ? handle : 0);
            _loaded = fullPath;
        }
    }

    private static string? InFileOrFolder(string path) =>
        Directory.Exists(path) ? (File.Exists(Path.Combine(path, FileName)) ? Path.Combine(path, FileName) : null)
        : File.Exists(path) ? path
        : null;
}
