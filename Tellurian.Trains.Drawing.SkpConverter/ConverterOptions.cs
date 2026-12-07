using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Tellurian.Trains.Drawing.Import;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>What to convert and how, from the command line.</summary>
internal sealed record ConverterOptions
{
    public const string OutOption = "--out";
    public const string SdkOption = "--sdk";
    public const string OverwriteOption = "--overwrite";
    public const string ScaleOption = "--scale";
    public const string CatalogueOption = "--catalogue";
    public const string HelpOption = "--help";

    public const string Usage = """
        skp2module – converts SketchUp files to Module Draw module drawings (.module.json).

        Usage:
          skp2module <file.skp | folder> [--out <folder>] [--overwrite] [--scale <n>] [--catalogue <file>] [--sdk <path>]

          <file.skp | folder>  A SketchUp file, or a root folder: the .skp files in it and its subfolders
                               are converted, except in subfolders whose names start with #.
          --out <folder>       Where the drawings are written, with the subfolders kept below it;
                               beside each SketchUp file when left out.
          --overwrite          Replaces drawings that already exist; they are skipped otherwise.
          --scale <n>          The modules' scale, e.g. 87 (H0, when left out), 160 (N) or 45 (0): a circle
                               that holds locomotives of 5 to 25 m at this scale is drawn as a turntable.
          --catalogue <file>   A Module Draw catalogue (.catalogue.json), such as the Module Registry's: the
                               module's standard is told from the widths of its end plates, and each plate
                               gets the end profile of the standard that fits its tracks and width; of several
                               that fit, the default. Plates where none or several fit are left without one.
          --sdk <path>         SketchUpAPI.dll, or its folder: from the SketchUp C SDK or a SketchUp
                               installation. When left out: the SKETCHUP_SDK environment variable, then
                               beside skp2module, then the latest SketchUp under Program Files.

        Open the drawings in Module Draw to check them and give the end profiles their end plates lack.
        """;

    /// <summary>The SketchUp file or folder.</summary>
    public required string Input { get; init; }

    /// <summary>The folder the drawings are written to; null for beside each SketchUp file.</summary>
    public string? Output { get; init; }

    /// <summary>The SketchUp API, or its folder; null to look for it.</summary>
    public string? Sdk { get; init; }

    public bool Overwrites { get; init; }

    /// <summary>The catalogue with the standards and end profiles to give the end plates; null to give none.</summary>
    public string? Catalogue { get; init; }

    /// <summary>The scale of the modules, as the denominator: 87 for H0.</summary>
    public double Scale { get; init; } = ImportTolerances.DefaultScale;

    /// <summary>
    /// The options in <paramref name="args"/>; false with the <paramref name="error"/> when they aren't valid, or with an
    /// empty error when help was asked for.
    /// </summary>
    public static bool TryParse(IReadOnlyList<string> args, [NotNullWhen(true)] out ConverterOptions? options, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(args);
        options = null;
        string? input = null, output = null, sdk = null, catalogue = null;
        var overwrite = false;
        var scale = ImportTolerances.DefaultScale;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case HelpOption or "-h" or "-?" or "/?":
                    error = "";
                    return false;
                case OutOption or SdkOption or CatalogueOption:
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        error = $"{arg} needs a path.";
                        return false;
                    }
                    if (string.Equals(arg, OutOption, StringComparison.Ordinal)) output = args[++i];
                    else if (string.Equals(arg, CatalogueOption, StringComparison.Ordinal)) catalogue = args[++i];
                    else sdk = args[++i];
                    break;
                case OverwriteOption:
                    overwrite = true;
                    break;
                case ScaleOption:
                    if (i + 1 >= args.Count || !double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out scale) || scale <= 0)
                    {
                        error = $"{arg} needs a scale, such as 87 for H0.";
                        return false;
                    }
                    i++;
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
        options = new() { Input = input, Output = output, Sdk = sdk, Overwrites = overwrite, Scale = scale, Catalogue = catalogue };
        return true;
    }
}
