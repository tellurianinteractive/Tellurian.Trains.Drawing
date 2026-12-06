using System.Diagnostics.CodeAnalysis;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>What to convert and how, from the command line.</summary>
internal sealed record ConverterOptions
{
    public const string OutOption = "--out";
    public const string SdkOption = "--sdk";
    public const string OverwriteOption = "--overwrite";
    public const string HelpOption = "--help";

    public const string Usage = """
        skp2module – converts SketchUp files to Module Draw module drawings (.module.json).

        Usage:
          skp2module <file.skp | folder> [--out <folder>] [--overwrite] [--sdk <path>]

          <file.skp | folder>  A SketchUp file, or a root folder: the .skp files in it and its subfolders
                               are converted, except in subfolders whose names start with #.
          --out <folder>       Where the drawings are written, with the subfolders kept below it;
                               beside each SketchUp file when left out.
          --overwrite          Replaces drawings that already exist; they are skipped otherwise.
          --sdk <path>         SketchUpAPI.dll, or its folder: from the SketchUp C SDK or a SketchUp
                               installation. When left out: the SKETCHUP_SDK environment variable, then
                               beside skp2module, then the latest SketchUp under Program Files.

        Open the drawings in Module Draw to check them and give the end profiles of their end plates.
        """;

    /// <summary>The SketchUp file or folder.</summary>
    public required string Input { get; init; }

    /// <summary>The folder the drawings are written to; null for beside each SketchUp file.</summary>
    public string? Output { get; init; }

    /// <summary>The SketchUp API, or its folder; null to look for it.</summary>
    public string? Sdk { get; init; }

    public bool Overwrites { get; init; }

    /// <summary>
    /// The options in <paramref name="args"/>; false with the <paramref name="error"/> when they aren't valid, or with an
    /// empty error when help was asked for.
    /// </summary>
    public static bool TryParse(IReadOnlyList<string> args, [NotNullWhen(true)] out ConverterOptions? options, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);
        options = null;
        string? input = null, output = null, sdk = null;
        var overwrite = false;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case HelpOption or "-h" or "-?" or "/?":
                    error = "";
                    return false;
                case OutOption or SdkOption:
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        error = $"{arg} needs a path.";
                        return false;
                    }
                    if (string.Equals(arg, OutOption, StringComparison.Ordinal)) output = args[++i];
                    else sdk = args[++i];
                    break;
                case OverwriteOption:
                    overwrite = true;
                    break;
                default:
                    if (arg.StartsWith('-', StringComparison.Ordinal) || input is not null)
                    {
                        error = $"Unknown argument: {arg}";
                        return false;
                    }
                    input = arg;
                    break;
            }
        }
        if (input is null)
        {
            error = "Give a SketchUp file or a folder.";
            return false;
        }
        error = null;
        options = new() { Input = input, Output = output, Sdk = sdk, Overwrites = overwrite };
        return true;
    }
}
