using System.Text;
using Tellurian.Trains.Drawing.Import;
using Tellurian.Trains.Drawing.Import.Skp;
using Tellurian.Trains.Drawing.Model;
using Tellurian.Trains.Drawing.SkpConverter;
using Tellurian.Trains.Models.Layouts;

// skp2module: SketchUp files to Module Draw module drawings. Exit codes: 0 all converted, 1 some not, 2 nothing done.
const int AllConverted = 0;
const int SomeNotConverted = 1;
const int NothingDone = 2;
const string ReportName = "skp2module-report.txt";

Console.OutputEncoding = Encoding.UTF8;
// Started from Explorer with nothing, as by a double-click: tell how to use it without a command window.
if (args.Length == 0 && OwnConsole.IsOwn)
{
    Console.WriteLine("skp2module converts SketchUp files to Module Draw module drawings (.module.json).");
    Console.WriteLine("Drop a SketchUp file or a folder of them on skp2module.exe, or run it in a command window: skp2module --help.");
    OwnConsole.WaitIfOwn();
    return NothingDone;
}
var exitCode = await RunAsync(args);
OwnConsole.WaitIfOwn();
return exitCode;

async Task<int> RunAsync(string[] args)
{
    if (!ConverterOptions.TryParse(args, out var options, out var error))
    {
        if (error.Length > 0) Console.Error.WriteLine(error);
        Console.WriteLine(ConverterOptions.Usage);
        return error.Length > 0 ? NothingDone : AllConverted;
    }

    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
    RegistryClient? registry = null;
    if (options.Mode is not ConverterMode.Files)
    {
        if (RegistryClient.ApiKeyFromEnvironment() is not { } apiKey)
        {
            Console.Error.WriteLine($"Give your Module Registry API key in the environment variable {RegistryClient.ApiKeyVariable}.");
            return NothingDone;
        }
        registry = new RegistryClient(http, new Uri(RegistryClient.DefaultApiUrl), apiKey);
    }
    if (options.Mode is ConverterMode.Upload) return await UploadAsync(registry!, options.Input!);
    if (options.Mode is ConverterMode.AutoDraw) return await AutoDrawAsync(registry!, options);
    if (SketchUpLibrary.Find(options.Sdk) is not { } library)
    {
        Console.Error.WriteLine($"""
            The SketchUp API ({SketchUpLibrary.FileName}) wasn't found{(options.Sdk is null ? "" : $" at {options.Sdk}")}.
            Download the SketchUp C SDK for Windows (developer.sketchup.com, with a Trimble ID) and give the folder of
            {SketchUpLibrary.FileName} with {ConverterOptions.SdkOption} or in the {SketchUpLibrary.EnvironmentVariable} environment variable,
            or install SketchUp.
            """);
        return NothingDone;
    }

    Catalogue? catalogue = null;
    if (options.Catalogue is { } cataloguePath)
    {
        try
        {
            catalogue = DrawingFileSerializer.DeserializeCatalogue(File.ReadAllText(cataloguePath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DrawingFileException)
        {
            Console.Error.WriteLine($"The catalogue {cataloguePath} can't be read: {ex.Message}");
            return NothingDone;
        }
    }

    IReadOnlyList<Conversion> conversions;
    if (registry is not null)
    {
        try
        {
            var modules = options.ModulesFile is { } modulesFile
                ? RegistryClient.ReadModules(await File.ReadAllTextAsync(modulesFile))
                : await registry.ModulesAsync(options.PersonId, options.GroupId);
            var drawn = modules.Count(m => m.HasSkpDrawing && m.HasDrawing);
            conversions = [.. modules
                .Where(m => m.HasSkpDrawing && (options.IncludesDrawn || !m.HasDrawing))
                .OrderBy(m => m.Id)
                .Select(m => Conversion.OfRegistry(m, options.Output!, ScaleOf(m.Scale)))];
            Console.WriteLine($"{modules.Count} modules{(options.ModulesFile is null ? " in the Registry" : $" in {options.ModulesFile}")}, {modules.Count(m => m.HasSkpDrawing)} with a SketchUp drawing" +
                (options.IncludesDrawn || drawn == 0 ? "." : $", of which {drawn} already have a Module Draw drawing and are left out (use {ConverterOptions.DrawnOption})."));
        }
        catch (Exception ex) when (ex is RegistryException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            return NothingDone;
        }
        if (conversions.Count == 0)
        {
            Console.Error.WriteLine("No SketchUp drawings to convert in the Registry.");
            return NothingDone;
        }
    }
    else
    {
        conversions = Conversion.Plan(options);
        if (conversions.Count == 0)
        {
            Console.Error.WriteLine($"No SketchUp files in {options.Input}.");
            return NothingDone;
        }
    }

    var report = new List<string> { $"SketchUp API: {library}", $"Scale: 1:{options.Scale}", $"Catalogue: {(options.Catalogue is null ? "none, no end profiles given" : Path.GetFullPath(options.Catalogue))}", "" };
    void Write(string line)
    {
        Console.WriteLine(line);
        report.Add(line);
    }
    Write($"Using {library}");

    var (converted, skipped, failed) = (0, 0, 0);
    using (var session = SketchUpSession.Open(library))
    {
        foreach (var conversion in conversions)
        {
            if (!options.Overwrites && File.Exists(conversion.Target))
            {
                Write($"{conversion.Source}: skipped, {conversion.Target} exists (use {ConverterOptions.OverwriteOption})");
                skipped++;
                continue;
            }
            if (conversion.Registry is { } registryModule && (options.Overwrites || !File.Exists(conversion.Source)))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(conversion.Source)!);
                    await File.WriteAllBytesAsync(conversion.Source, await registry!.SkpAsync(registryModule.Id));
                }
                catch (Exception ex) when (ex is RegistryException or IOException or UnauthorizedAccessException)
                {
                    Write($"{registryModule.Id} {registryModule.Name}: the SketchUp drawing couldn't be downloaded: {ex.Message}");
                    failed++;
                    continue;
                }
            }
            // The SketchUp API crashes the process on some files, which can't be caught: a marker left from a run that crashed
            // tells which file it was, so that the next run goes past it.
            if (File.Exists(conversion.CrashMarker))
            {
                Write($"{conversion.Source}: skipped, the SketchUp API crashed on it in an earlier run (delete {conversion.CrashMarker} to try again).");
                failed++;
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(conversion.CrashMarker)!);
            await File.WriteAllTextAsync(conversion.CrashMarker, conversion.Source);
            var scale = conversion.Scale ?? options.Scale;
            var result = session.Import(conversion.Source, conversion.Name, new ImportOptions { Scale = scale });
            File.Delete(conversion.CrashMarker);
            EndProfiling? endProfiles = null;
            if (result.Import.Module is { } module)
            {
                if (conversion.Registry is { } fromRegistry)
                {
                    module.ConfigurationLabel = fromRegistry.ConfigurationLabel;
                    module.ExternalReferences = ExternalReferences.WithModuleRegistryId(module.ExternalReferences, ExternalReferences.ModuleId, fromRegistry.Id);
                }
                var (content, given) = EndProfiling.Complete(module, catalogue, scale, conversion.Registry?.Standard);
                endProfiles = given;
                Directory.CreateDirectory(Path.GetDirectoryName(conversion.Target)!);
                File.WriteAllText(conversion.Target, ModuleDrawFiles.Serialize(content));
                converted++;
            }
            else
            {
                failed++;
            }
            foreach (var line in ConversionReport.Describe(conversion, result, endProfiles)) Write(line);
        }
    }

    Write("");
    Write($"{converted} converted, {failed} not converted, {skipped} skipped.");
    if (conversions.Count > 1 || registry is not null)
    {
        var folder = Path.GetFullPath(options.Output ?? options.Input!);
        Directory.CreateDirectory(folder);
        var reportPath = Path.Combine(folder, ReportName);
        File.WriteAllLines(reportPath, report);
        Console.WriteLine($"Report: {reportPath}");
    }
    if (registry is not null && converted > 0)
        Console.WriteLine($"Check the drawings in Module Draw, then upload them with: skp2module {ConverterOptions.UploadOption} \"{Path.GetFullPath(options.Output!)}\"");
    return failed > 0 ? SomeNotConverted : AllConverted;

    // The scale of the Registry's short name, as its denominator, from the catalogue; null when it hasn't got it.
    double? ScaleOf(string shortName) =>
        catalogue?.Scales.FirstOrDefault(s => string.Equals(s.ShortName, shortName, StringComparison.OrdinalIgnoreCase))?.Denominator is { } denominator
            ? (double)denominator
            : null;
}

// Auto-draws the Registry's line modules without drawings from their measures, where their end profiles can be deduced.
static async Task<int> AutoDrawAsync(RegistryClient registry, ConverterOptions options)
{
    const string AutoDrawReportName = "autodraw-report.txt";
    Catalogue catalogue;
    try
    {
        catalogue = DrawingFileSerializer.DeserializeCatalogue(await File.ReadAllTextAsync(options.Catalogue!));
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DrawingFileException)
    {
        Console.Error.WriteLine($"The catalogue {options.Catalogue} can't be read: {ex.Message}");
        return NothingDone;
    }
    IReadOnlyList<RegistryModule> modules;
    try
    {
        modules = options.ModulesFile is { } modulesFile
            ? RegistryClient.ReadModules(await File.ReadAllTextAsync(modulesFile))
            : await registry.ModulesAsync(options.PersonId, options.GroupId);
    }
    catch (Exception ex) when (ex is RegistryException or IOException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine(ex.Message);
        return NothingDone;
    }
    var toDraw = modules.Where(RegistryAutoDraw.IsToBeDrawn).OrderBy(m => m.Id).ToList();
    var report = new List<string>
    {
        $"Catalogue: {Path.GetFullPath(options.Catalogue!)}",
        $"{modules.Count} modules, {toDraw.Count} line modules without a drawing or a SketchUp drawing.",
        "",
    };
    void Write(string line)
    {
        Console.WriteLine(line);
        report.Add(line);
    }
    var folder = Path.GetFullPath(options.Output!);
    Directory.CreateDirectory(folder);
    var (drawn, notDrawn, skipped) = (0, 0, 0);
    foreach (var module in toDraw)
    {
        var target = Path.Combine(folder, module.FileName + Conversion.ModuleExtension);
        var name = $"{module.Id} {module.Name}{(module.ConfigurationLabel is { } label ? $" {label}" : "")} ({module.Standard})";
        if (!options.Overwrites && File.Exists(target))
        {
            Write($"{name}: skipped, {target} exists (use {ConverterOptions.OverwriteOption})");
            skipped++;
            continue;
        }
        AutoDrawParameters parameters;
        try
        {
            parameters = await registry.AutoDrawParametersAsync(module.Id);
        }
        catch (RegistryException ex)
        {
            Write($"{name}: not drawn, {ex.Message}");
            notDrawn++;
            continue;
        }
        var result = RegistryAutoDraw.Draw(module, parameters, catalogue);
        if (result.Content is { } content)
        {
            await File.WriteAllTextAsync(target, ModuleDrawFiles.Serialize(content));
            var notes = result.Drawing!.Notes.Where(n => n.Code != Tellurian.Trains.Drawing.Model.AutoDraw.AutoDrawNoteCode.ExitsInferred).ToList();
            Write($"{name}: drawn, {result.EndProfiles.Message}{(notes.Count == 0 ? "" : $" Notes: {string.Join(" ", notes)}")}");
            drawn++;
        }
        else
        {
            Write($"{name}: not drawn, {result.Reason}");
            notDrawn++;
        }
    }
    Write("");
    Write($"{drawn} drawn, {notDrawn} not drawn, {skipped} skipped.");
    var reportPath = Path.Combine(folder, AutoDrawReportName);
    await File.WriteAllLinesAsync(reportPath, report);
    Console.WriteLine($"Report: {reportPath}");
    if (drawn > 0) Console.WriteLine($"Upload the drawings with: skp2module {ConverterOptions.UploadOption} \"{folder}\"");
    return drawn == 0 ? NothingDone : notDrawn > 0 ? SomeNotConverted : AllConverted;
}

// Uploads the module drawings in the folder (and its subfolders) or the file to the Registry's modules they name.
static async Task<int> UploadAsync(RegistryClient registry, string input)
{
    var path = Path.GetFullPath(input);
    IReadOnlyList<string> files = File.Exists(path) ? [path]
        : Directory.Exists(path) ? [.. Directory.EnumerateFiles(path, $"*{Conversion.ModuleExtension}", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase)]
        : [];
    if (files.Count == 0)
    {
        Console.Error.WriteLine($"No module drawings in {input}.");
        return NothingDone;
    }
    var (saved, refused, skipped) = (0, 0, 0);
    foreach (var file in files)
    {
        string json;
        int? moduleId;
        try
        {
            json = await File.ReadAllTextAsync(file);
            moduleId = DrawingFileSerializer.DeserializeModule(json).Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DrawingFileException)
        {
            Console.WriteLine($"{file}: not read: {ex.Message}");
            refused++;
            continue;
        }
        if (moduleId is not int id)
        {
            Console.WriteLine($"{file}: skipped, it names no module in the Registry.");
            skipped++;
            continue;
        }
        try
        {
            var result = await registry.UploadAsync(id, json);
            if (result.IsSaved) saved++; else refused++;
            Console.WriteLine(result.IsSaved
                ? $"{file}: saved as the drawing of module {id}."
                : $"{file}: refused for module {id}, {(int)result.Status} {result.Reason}");
        }
        catch (RegistryException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return NothingDone;
        }
    }
    Console.WriteLine($"{saved} saved, {refused} refused, {skipped} skipped.");
    return refused > 0 ? SomeNotConverted : saved > 0 ? AllConverted : NothingDone;
}
