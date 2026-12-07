using System.Text;
using Tellurian.Trains.Drawing.Import;
using Tellurian.Trains.Drawing.Import.Skp;
using Tellurian.Trains.Drawing.Model;
using Tellurian.Trains.Drawing.SkpConverter;

// skp2module: SketchUp files to Module Draw module drawings. Exit codes: 0 all converted, 1 some not, 2 nothing done.
const int AllConverted = 0;
const int SomeNotConverted = 1;
const int NothingDone = 2;
const string ReportName = "skp2module-report.txt";

Console.OutputEncoding = Encoding.UTF8;
if (!ConverterOptions.TryParse(args, out var options, out var error))
{
    if (error.Length > 0) Console.Error.WriteLine(error);
    Console.WriteLine(ConverterOptions.Usage);
    return error.Length > 0 ? NothingDone : AllConverted;
}

var conversions = Conversion.Plan(options);
if (conversions.Count == 0)
{
    Console.Error.WriteLine($"No SketchUp files in {options.Input}.");
    return NothingDone;
}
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

var importOptions = new ImportOptions { Scale = options.Scale };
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
        var result = session.Import(conversion.Source, conversion.Name, importOptions);
        EndProfiling? endProfiles = null;
        if (result.Import.Module is { } module)
        {
            var (content, given) = EndProfiling.Complete(module, catalogue, options.Scale);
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
if (conversions.Count > 1)
{
    var folder = options.Output is { } output ? Path.GetFullPath(output) : Path.GetFullPath(options.Input);
    Directory.CreateDirectory(folder);
    var reportPath = Path.Combine(folder, ReportName);
    File.WriteAllLines(reportPath, report);
    Console.WriteLine($"Report: {reportPath}");
}
return failed > 0 ? SomeNotConverted : AllConverted;
