namespace Tellurian.Trains.Drawing.App.Tests.Fakes;

/// <summary>Drawing files for app tests.</summary>
internal static class TestDrawings
{
    public static (Guid Id, string Json) LocalityDrawing(string name = "Club hall", int revision = 0)
    {
        var locality = Tellurian.Trains.Models.Drawings.LocalityDrawing.Rectangle(name, 10000, 6000).With(h => h.Revision = revision);
        return (locality.Id, DrawingFileSerializer.Serialize(locality));
    }

    public static string EndProfile() =>
        DrawingFileSerializer.Serialize(TestCatalogue.H0(TestCatalogue.FremoSingleTrack));

    public static LocalityDrawing ReadLocalityDrawing(string json) => DrawingFileSerializer.DeserializeLocalityDrawing(json);
}
