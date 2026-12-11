using Station = Tellurian.Trains.Models.Layouts.Station;

namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// A module that is an operation location, e.g. a station, is drawn without tracks between its end profiles, since a
/// station's tracks seldom run straight through and are drawn by hand; also when its end profiles are given or changed.
/// </summary>
[TestClass]
public sealed class OperationLocationDrawingTests
{
    private const double Length = 2000;

    private static Catalogue Catalogue => HandMadeCatalogue.Instance;

    private static ModuleTemplate Template(EndProfile? profile, bool isOperationLocation) => new()
    {
        Kind = ModuleTemplateKind.Straight,
        Name = "Tellby",
        Standard = Catalogue.FindStandard(HandMadeCatalogue.FremoId)!,
        EndProfile = profile,
        Straight = Length,
        Width = profile is null ? 600 : null,
        IsOperationLocation = isOperationLocation,
    };

    /// <summary>
    /// Asserts that the drawing's tracks are only the straight tracks from the end plates: one per end profile track, as long
    /// as the default, starting at the end profile's track position.
    /// </summary>
    private static void AssertOnlyStraightTracksFromTheEnds(ModuleDrawing drawing)
    {
        var positions = drawing.Exits.SelectMany(e => ModuleGeometry.TrackPositions(e, Catalogue.FindEndProfile(e.EndProfile!.Id)!)).ToList();
        Assert.HasCount(positions.Count, drawing.TrackElements);
        Assert.IsTrue(drawing.TrackElements.All(t => Math.Abs(t.TrackLength - ModuleAutoDraw.DefaultEndTrackLength) < Precision));
        Assert.IsTrue(positions.All(p => drawing.TrackElements.Any(t => t.Routes()[0].Start.IsCloseTo(p.Position))));
        Assert.IsTrue(drawing.TrackElements.All(t => t.StationTrackId is null), "Pieces of tracks drawn by hand, not station tracks of their own.");
    }

    private static ModuleFileContent Content(ModuleTemplate template)
    {
        var result = template.Create(Catalogue);
        Assert.IsNotNull(result.Module, string.Join("; ", result.Notes));
        return ModuleFileContent.Create(result.Module, Catalogue.FindEndProfile);
    }

    [TestMethod]
    public void OperationLocationIsDrawnWithOnlyTheStraightTracksFromTheEnds()
    {
        var module = Content(Template(HandMadeCatalogue.FremoDouble, isOperationLocation: true)).Module;

        AssertOnlyStraightTracksFromTheEnds(module.Drawing);
        Assert.IsEmpty(module.Tracks, "No list of tracks is made from them.");
        Assert.HasCount(2, module.Drawing.Exits, "The end profiles are there.");
        Assert.AreEqual(0, module.Drawing.AutoDraw!.Parameters.NumberOfThroughTracks);
    }

    [TestMethod]
    public void OperationLocationIsAStationCalledAsTheModule()
    {
        var station = Content(Template(HandMadeCatalogue.FremoDouble, isOperationLocation: true)).Module.OperationLocation as Station;

        Assert.IsNotNull(station);
        Assert.AreEqual("Tellby", station.Name);
        Assert.IsTrue(station.HasPassengerExchange && station.HasCargoExchange);
    }

    [TestMethod]
    public void PlainLineIsDrawnWithItsThroughTracks()
    {
        var module = Content(Template(HandMadeCatalogue.FremoDouble, isOperationLocation: false)).Module;

        Assert.HasCount(2, module.Drawing.TrackElements);
        Assert.IsNull(module.OperationLocation);
    }

    [TestMethod]
    public void EndProfilesGivenLaterBringOnlyTheStraightTracksFromTheEnds()
    {
        var content = Content(Template(null, isOperationLocation: true));

        content = ModuleRedraw.WithPlateEndProfile(content, 1, HandMadeCatalogue.FremoDouble, Catalogue)!;
        content = ModuleRedraw.WithPlateEndProfile(content, 2, HandMadeCatalogue.FremoDouble, Catalogue)!;

        Assert.HasCount(2, content.Module.Drawing.Exits);
        AssertOnlyStraightTracksFromTheEnds(content.Module.Drawing);
        Assert.IsFalse(ModuleRedraw.DrawsThroughTracks(content));
    }

    [TestMethod]
    public void ThroughTracksCanBeTakenAwayAndBroughtBack()
    {
        var content = Content(Template(HandMadeCatalogue.FremoDouble, isOperationLocation: false));

        var without = ModuleRedraw.WithThroughTracks(content, draw: false, Catalogue)!;
        AssertOnlyStraightTracksFromTheEnds(without.Module.Drawing);
        Assert.IsFalse(ModuleRedraw.DrawsThroughTracks(without));

        var with = ModuleRedraw.WithThroughTracks(without, draw: true, Catalogue)!;
        Assert.HasCount(2, with.Module.Drawing.TrackElements);
        Assert.IsTrue(ModuleRedraw.DrawsThroughTracks(with));
    }
}
