using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;

namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// Writes the example files in <c>schemas/examples/</c> for the Module Registry developers,
/// auto-drawn from Registry-like data with the Module Registry's catalogue (<see cref="TestCatalogue"/>).
/// </summary>
internal static class SchemaExamples
{
    private static Catalogue Catalogue => TestCatalogue.Instance;

    /// <summary>A single-track MMM end profile 480 mm wide.</summary>
    private const string Mmm480 = "1F480";

    private static readonly AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
    private static readonly AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = TestCatalogue.FremoSingleTrack };

    public static void Write(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (var file in Directory.GetFiles(directory)) File.Delete(file);

        Save(directory, "fremo-h0-b96", DrawingFileKind.EndProfile, ModuleDrawFiles.Serialize(TestCatalogue.H0(TestCatalogue.FremoSingleTrack)));
        Save(directory, "mmm480", DrawingFileKind.EndProfile, ModuleDrawFiles.Serialize(TestCatalogue.H0(Mmm480)));
        Module(directory, "straight-1200", new() { Name = "Straight 1200", Standard = TestCatalogue.FremoH0, Straight = 1200, Length = 1200, Width = 500, NumberOfThroughTracks = 1, Exits = [West, East] });
        Module(directory, "curve-r2000-30", new() { Name = "Curve R2000 30°", Standard = TestCatalogue.FremoH0, Radius = 2000, Angle = 30, Length = 1047, NumberOfThroughTracks = 1, Exits = [West, East] });
        Module(directory, "station-3-sections", new() { Name = "Station", Prefix = "SFjä", Number = 12, ModuleOwners = "Module Club", Standard = TestCatalogue.FremoH0, Straight = 3000, Width = 600, NumberOfSections = 3, NumberOfThroughTracks = 1, IsOperationPlace = true, Exits = [West, East] },
            module => module.With(c => c.OperationLocation = new Tellurian.Trains.Models.Layouts.Station { Name = "Tellby", Signature = "Tby", CountryCode = "SE", HasPassengerExchange = true, HasCargoExchange = true, IsChangingTrainDirectionPossible = true }));
        Module(directory, "terminus-double-track", new() { Name = "Terminus", Standard = TestCatalogue.FremoH0, Straight = 1200, NumberOfThroughTracks = 2, IsEndOfLine = true, Exits = [West with { EndProfile = TestCatalogue.FremoDoubleTrack }] });
        Module(directory, "mmm-2r-summer-curve", new() { Name = "Summer curve", Standard = "MMM-2R/SSM", Radius = 1500, Angle = 45, Straight = 300, StraightPosition = StraightPosition.Split, Exits = [West with { EndProfile = Mmm480 }, East with { EndProfile = Mmm480 }] });
        Save(directory, "club-hall", DrawingFileKind.Locality, ModuleDrawFiles.Serialize(TestLocalityDrawings.Club()));
        Save(directory, "club-meeting", DrawingFileKind.Layout, ModuleDrawFiles.Serialize(TestLocalityDrawings.Plan(WithoutPlates(Catalogue), TestCatalogue.FremoSingleTrack, TestCatalogue.FremoDoubleTrack)));
    }

    /// <summary>
    /// The catalogue with its end profiles' stored plates left out (their outlines stay): the shared model can't yet
    /// write a layout drawing with an end profile that has one (<see cref="RegistryCatalogueTests.ALayoutDrawingWithAnEndProfileWithAPlateCanBeWritten"/>).
    /// </summary>
    private static Catalogue WithoutPlates(Catalogue catalogue) =>
        catalogue with { EndProfiles = [.. catalogue.EndProfiles.Select(p => p.Plate is null ? p : p.With(edited => { edited.Plate = null; }))] };

    private static void Module(string directory, string name, AutoDrawParameters parameters, Func<Module, Module>? change = null)
    {
        var module = ModuleAutoDraw.Create(parameters, Catalogue).Module ?? throw new InvalidOperationException($"{name} couldn't be drawn.");
        if (change is not null) module = change(module);
        Save(directory, name, DrawingFileKind.Module, ModuleDrawFiles.Serialize(ModuleFileContent.Create(module, Catalogue.FindEndProfile)));
    }

    private static void Save(string directory, string name, DrawingFileKind kind, string json) =>
        File.WriteAllText(Path.Combine(directory, $"{name}{DrawingFileFormat.Extension(kind)}"), $"{json}{Environment.NewLine}");
}
