namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>A SketchUp file to convert and the drawing it becomes.</summary>
/// <param name="Source">The SketchUp file.</param>
/// <param name="Target">The module drawing to write.</param>
internal sealed record Conversion(string Source, string Target)
{
    public const string SketchUpExtension = ".skp";
    public const string ModuleExtension = ".module.json";

    /// <summary>A subfolder whose name starts with this is left out, with everything in it.</summary>
    public const char IgnoredFolderMark = '#';

    /// <summary>The module's name: the SketchUp file's name.</summary>
    public string Name => Path.GetFileNameWithoutExtension(Source);

    /// <summary>
    /// The conversions the options ask for, in order of their paths: a SketchUp file, or those in a folder and its
    /// subfolders, except subfolders whose names start with <see cref="IgnoredFolderMark"/>. Empty when the input is
    /// neither a SketchUp file nor a folder.
    /// </summary>
    public static IReadOnlyList<Conversion> Plan(ConverterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var input = Path.GetFullPath(options.Input);
        var output = options.Output is null ? null : Path.GetFullPath(options.Output);
        if (File.Exists(input))
        {
            return input.EndsWith(SketchUpExtension, StringComparison.OrdinalIgnoreCase)
                ? [new(input, TargetOf(input, output ?? Path.GetDirectoryName(input)!))]
                : [];
        }
        if (!Directory.Exists(input)) return [];
        return [.. SketchUpFiles(input)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(file => new Conversion(file, TargetOf(file, output is null
                ? Path.GetDirectoryName(file)!
                : Path.Combine(output, Path.GetRelativePath(input, Path.GetDirectoryName(file)!)))))];
    }

    // Case-insensitive also on Linux and macOS, where a file may be named .SKP.
    private static IEnumerable<string> SketchUpFiles(string folder) =>
        Directory.EnumerateFiles(folder, $"*{SketchUpExtension}", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive })
            .Where(file => file.EndsWith(SketchUpExtension, StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.EnumerateDirectories(folder)
                .Where(subfolder => !Path.GetFileName(subfolder).StartsWith(IgnoredFolderMark, StringComparison.Ordinal))
                .SelectMany(SketchUpFiles));

    private static string TargetOf(string source, string folder) =>
        Path.GetFullPath(Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(source)}{ModuleExtension}"));
}
