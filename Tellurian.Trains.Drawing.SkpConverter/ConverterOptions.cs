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
    public const string RegistryOption = "--registry";
    public const string PersonOption = "--person";
    public const string GroupOption = "--group";
    public const string DrawnOption = "--drawn";
    public const string UploadOption = "--upload";
    public const string ModulesOption = "--modules";
    public const string AutoDrawOption = "--autodraw";

    public const string Usage = """
        skp2module – converts SketchUp files to Module Draw module drawings (.module.json).

        Usage:
          skp2module <file.skp | folder> [--out <folder>] [--overwrite] [--scale <n>] [--catalogue <file>] [--sdk <path>]
          skp2module --registry --out <folder> [--person <id> | --group <id> | --modules <file>] [--drawn] [other options as above]
          skp2module --autodraw --out <folder> --catalogue <file> [--person <id> | --group <id> | --modules <file>] [--overwrite]
          skp2module --upload <folder | file.module.json>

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

          --registry           Converts the SketchUp drawings of the Module Registry's modules that you may edit:
                               downloads them to <folder>\skp and writes the drawings to <folder>, named by the
                               Registry's id and name, with the Registry's id inside. Uploads nothing. Each
                               module's scale is the Registry's, when the catalogue has it.
          --person <id>        With --registry: the modules of this person, or
          --group <id>         of this group (for its data administrators); else your own.
          --drawn              With --registry: also modules that already have a Module Draw drawing in the
                               Registry; they are left out otherwise.
          --modules <file>     With --registry: the modules to convert from a JSON file, a list in the format of the
                               Registry's GET /api/modules (id, name, configurationLabel, scale, standard,
                               isStation, hasDrawing, hasSkpDrawing), such as all modules with a SketchUp drawing
                               taken from the Registry's database; the drawings are still downloaded with your key.
          --autodraw           Draws the Module Registry's line modules that you may edit and that have neither a
                               drawing nor a SketchUp drawing from their measures, and writes the drawings to
                               <folder>, named by the Registry's id and name, with the Registry's id inside. Exits
                               without an end profile in the catalogue, and modules without exits, get the default
                               end profile of the module's standard and number of tracks, of several the one as wide
                               as the module. A module whose end profiles can't be told so, or that can't be drawn
                               whole, is left out; the report says why. Uploads nothing. Takes --person, --group and
                               --modules as --registry does.
          --upload <path>      Uploads the module drawings (.module.json) in the folder and its subfolders, or
                               the file, to the modules in the Registry they name. Upload them after checking
                               them; a drawing must have a higher revision than the one in the Registry.

          The Registry's modes need your API key (Module Registry, My data) in the environment variable
          MODULE_REGISTRY_API_KEY.

        Open the drawings in Module Draw to check them and give the end profiles their end plates lack.
        """;

    /// <summary>The SketchUp file or folder; for <see cref="ConverterMode.Upload"/> the module drawing or folder; null for <see cref="ConverterMode.Registry"/> and <see cref="ConverterMode.AutoDraw"/>.</summary>
    public string? Input { get; init; }

    public ConverterMode Mode { get; init; }

    /// <summary>With <see cref="ConverterMode.Registry"/> and <see cref="ConverterMode.AutoDraw"/>: the person whose modules to convert.</summary>
    public int? PersonId { get; init; }

    /// <summary>With <see cref="ConverterMode.Registry"/> and <see cref="ConverterMode.AutoDraw"/>: the group whose modules to convert.</summary>
    public int? GroupId { get; init; }

    /// <summary>With <see cref="ConverterMode.Registry"/> and <see cref="ConverterMode.AutoDraw"/>: the JSON file with the modules to convert, instead of asking the Registry.</summary>
    public string? ModulesFile { get; init; }

    /// <summary>With <see cref="ConverterMode.Registry"/>: also the modules that already have a Module Draw drawing.</summary>
    public bool IncludesDrawn { get; init; }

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
        string? input = null, output = null, sdk = null, catalogue = null, modules = null;
        var overwrite = false;
        var registry = false;
        var drawn = false;
        var upload = false;
        var autoDraw = false;
        int? personId = null, groupId = null;
        var scale = ImportTolerances.DefaultScale;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case HelpOption or "-h" or "-?" or "/?":
                    error = "";
                    return false;
                case OutOption or SdkOption or CatalogueOption or ModulesOption:
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        error = $"{arg} needs a path.";
                        return false;
                    }
                    if (string.Equals(arg, OutOption, StringComparison.Ordinal)) output = args[++i];
                    else if (string.Equals(arg, CatalogueOption, StringComparison.Ordinal)) catalogue = args[++i];
                    else if (string.Equals(arg, ModulesOption, StringComparison.Ordinal)) modules = args[++i];
                    else sdk = args[++i];
                    break;
                case OverwriteOption:
                    overwrite = true;
                    break;
                case RegistryOption:
                    registry = true;
                    break;
                case AutoDrawOption:
                    autoDraw = true;
                    break;
                case DrawnOption:
                    drawn = true;
                    break;
                case UploadOption:
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal) || input is not null)
                    {
                        error = $"{arg} needs a module drawing or a folder.";
                        return false;
                    }
                    upload = true;
                    input = args[++i];
                    break;
                case PersonOption or GroupOption:
                    if (i + 1 >= args.Count || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                    {
                        error = $"{arg} needs the Registry's id.";
                        return false;
                    }
                    if (string.Equals(arg, PersonOption, StringComparison.Ordinal)) personId = id; else groupId = id;
                    i++;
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
        var fromRegistry = registry || autoDraw;
        error = (fromRegistry, upload) switch
        {
            (true, true) => $"Give either {RegistryOption}, {AutoDrawOption} or {UploadOption}.",
            (true, _) when registry && autoDraw => $"Give either {RegistryOption} or {AutoDrawOption}.",
            (true, _) when input is not null => $"Unknown argument: {input}",
            (true, _) when output is null => $"{(autoDraw ? AutoDrawOption : RegistryOption)} needs {OutOption} <folder>.",
            (true, _) when autoDraw && catalogue is null => $"{AutoDrawOption} needs {CatalogueOption} <file>.",
            (true, _) when autoDraw && drawn => $"{DrawnOption} is for {RegistryOption}: modules with a drawing aren't auto-drawn.",
            (_, _) when (personId is not null || groupId is not null) && !fromRegistry => $"{PersonOption} and {GroupOption} are for {RegistryOption} and {AutoDrawOption}.",
            (_, _) when personId is not null && groupId is not null => $"Give either {PersonOption} or {GroupOption}.",
            (_, _) when drawn && !registry => $"{DrawnOption} is for {RegistryOption}.",
            (_, _) when modules is not null && !fromRegistry => $"{ModulesOption} is for {RegistryOption} and {AutoDrawOption}.",
            (_, _) when modules is not null && (personId is not null || groupId is not null) => $"Give either {ModulesOption} or {PersonOption} and {GroupOption}.",
            (false, false) when input is null => "Give a SketchUp file or a folder.",
            _ => null,
        };
        if (error is not null) return false;
        options = new()
        {
            Input = input,
            Mode = registry ? ConverterMode.Registry : autoDraw ? ConverterMode.AutoDraw : upload ? ConverterMode.Upload : ConverterMode.Files,
            Output = output,
            Sdk = sdk,
            Overwrites = overwrite,
            Scale = scale,
            Catalogue = catalogue,
            PersonId = personId,
            GroupId = groupId,
            IncludesDrawn = drawn,
            ModulesFile = modules,
        };
        return true;
    }
}
