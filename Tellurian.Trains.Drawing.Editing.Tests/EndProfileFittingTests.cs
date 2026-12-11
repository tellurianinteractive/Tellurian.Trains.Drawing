using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// End profiles fitted to the tracks drawn to an end plate, as on an imported module: Rotebro's left end, with a double
/// track at 57 mm c/c (MMM 337) and a single track 133 mm from it that continues into the neighbouring module and has no
/// end profile.
/// </summary>
[TestClass]
public sealed class EndProfileFittingTests
{
    private const double PlateWidth = 480;
    private const double Length = 1000;

    // Rotebro's left end: tracks 100 and 43 mm from the plate's centre (57 mm apart), and one at -90.
    private static readonly double[] RotebroLeft = [100, 43, -90];

    private static readonly EndProfile DoubleTrack337 = Profile("2F337", 337, -28.5, 28.5);
    private static readonly EndProfile DoubleTrack480 = Profile("2F480", 480, -100, -43);
    private static readonly EndProfile DoubleTrack46 = Profile("2A00H", 300, -22.5, 23.5);
    private static readonly EndProfile SingleTrack = Profile("B96L", 296, 0);
    private static readonly EndProfile[] Candidates = [DoubleTrack337, DoubleTrack480, DoubleTrack46, SingleTrack];
    private static readonly Catalogue Catalogue = Catalogue.Empty with { EndProfiles = Candidates };

    [TestMethod]
    public void TrackEndsAreReadAcrossThePlate()
    {
        var drawing = Drawing(RotebroLeft);

        var ends = EndProfileFitting.TrackEnds(drawing, drawing.EndPlate(1)!);

        CollectionAssert.AreEqual(new[] { -90.0, 43, 100 }, ends.ToArray());
    }

    [TestMethod]
    public void DoubleTrackProfilesFitThePairBeforeSingleTrackProfiles()
    {
        var fits = EndProfileFitting.Fits(Drawing(RotebroLeft), 1, Candidates, Catalogue.FindEndProfile);

        // Both fit within the plate: 2F480 mirrored at its centre, 2F337 at 71.5 mm, reaching its edge. The user chooses.
        var pair = fits.TakeWhile(f => f.Tracks.Count == 2).Where(f => f.IsWithinPlate).ToList();
        CollectionAssert.AreEquivalent(new[] { DoubleTrack480.Id, DoubleTrack337.Id }, pair.Select(f => f.Profile.Id).ToArray());
        var mmm337 = pair.Single(f => f.Profile.Id == DoubleTrack337.Id);
        Assert.AreEqual(71.5, mmm337.PlateOffset, Precision);
        CollectionAssert.AreEquivalent(new[] { 43.0, 100 }, mmm337.Tracks.ToArray());
        Assert.DoesNotContain(f => f.Profile.Id == DoubleTrack46.Id, fits, "46 mm c/c doesn't fit 57 mm.");
        Assert.IsTrue(fits.SkipWhile(f => f.Tracks.Count == 2).All(f => f.Tracks.Count == 1));
    }

    [TestMethod]
    public void AnAsymmetricProfileFitsWithinThePlateOnlyMirrored()
    {
        var fits = EndProfileFitting.Fits(Drawing(RotebroLeft), 1, [DoubleTrack480], Catalogue.FindEndProfile);

        // Tracks at -100 and -43 meet 43 and 100 mirrored at the plate's centre; as drawn only 143 mm off it, beyond the plate.
        Assert.AreEqual(ProfileOrientation.Mirrored, fits[0].Orientation);
        Assert.AreEqual(0, fits[0].PlateOffset, Precision);
        Assert.IsTrue(fits[0].IsWithinPlate);
        Assert.IsFalse(fits.Single(f => f.Orientation == ProfileOrientation.Normal).IsWithinPlate);
    }

    [TestMethod]
    public void SingleTrackProfilesFitEachTrackEnd()
    {
        var fits = EndProfileFitting.Fits(Drawing(RotebroLeft), 1, [SingleTrack], Catalogue.FindEndProfile);

        CollectionAssert.AreEquivalent(RotebroLeft, fits.Select(f => f.PlateOffset).ToArray());
    }

    [TestMethod]
    public void AddedProfileSitsWhereItFitsAndItsTracksAreNoLongerFree()
    {
        var content = new ModuleFileContent { Module = new Module { Name = "Rotebro", Drawing = Drawing(RotebroLeft) } };
        var fit = EndProfileFitting.Fits(content.Module.Drawing, 1, Candidates, Catalogue.FindEndProfile).First(f => f.Profile.Id == DoubleTrack337.Id);

        content = ModuleEnds.AddFittedEndProfile(1, fit, Catalogue).Apply(content);

        var exit = content.Module.Drawing.ExitsOn(1).Single();
        Assert.AreEqual(DoubleTrack337.Id, exit.EndProfile!.Id);
        Assert.AreEqual(71.5, exit.PlateOffset, Precision);
        Assert.IsTrue(exit.Pose.IsCloseTo(content.Module.Drawing.EndPlate(1)!.ExitPose(71.5)));
        Assert.HasCount(4, content.Module.Drawing.TrackElements, "The tracks stay as drawn.");
        CollectionAssert.AreEqual(new[] { -90.0 }, EndProfileFitting.FreeTrackEnds(content.Module.Drawing, 1, content.FindEndProfile).ToArray(),
            "The single track is left without an end profile.");
        Assert.DoesNotContain(f => f.Tracks.Count == 2, EndProfileFitting.Fits(content.Module.Drawing, 1, Candidates, content.FindEndProfile));
    }

    [TestMethod]
    public void AFittedProfileIsntAddedToAModuleDrawnFromATemplate()
    {
        var registry = TestCatalogue.Instance;
        AutoDrawExit West = new() { Label = "W", Direction = ExitSide.Left, EndProfile = TestCatalogue.FremoSingleTrack };
        AutoDrawExit East = new() { Label = "E", Direction = ExitSide.Right, EndProfile = TestCatalogue.FremoSingleTrack };
        var module = ModuleAutoDraw.Create(new() { Name = "Template", Standard = "FREMO/H0-RE", Straight = 1000, Exits = [West, East] }, registry).Module!;
        var content = ModuleFileContent.Create(module, registry.FindEndProfile);
        var fit = new EndProfileFit(SingleTrack, ProfileOrientation.Normal, 0, [0], IsWithinPlate: true, 0);

        Assert.AreSame(content, ModuleEnds.AddFittedEndProfile(1, fit, Catalogue).Apply(content));
    }

    // Munkeröd's left end: a double track at 46 mm c/c and another at 57 mm c/c, each to get an end profile of its own.
    private static readonly double[] TwoDoubleTracks = [-150, -104, 120, 177];

    [TestMethod]
    public void AChosenEndProfileIsPlacedWhereItsTracksMeetTheDrawnTracks()
    {
        var content = new ModuleFileContent { Module = new Module { Name = "Munkeröd", Drawing = Drawing(TwoDoubleTracks) } };

        content = ModuleEnds.SetPlateEndProfile(1, DoubleTrack46, Catalogue).Apply(content);

        var exit = content.Module.Drawing.ExitsOn(1).Single();
        CollectionAssert.AreEqual(new[] { -150.0, -104 }, TrackPositions(exit, DoubleTrack46));
        CollectionAssert.AreEqual(new[] { 120.0, 177 }, EndProfileFitting.FreeTrackEnds(content.Module.Drawing, 1, content.FindEndProfile).ToArray());
        Assert.HasCount(5, content.Module.Drawing.TrackElements, "The tracks stay as drawn.");
    }

    [TestMethod]
    public void AnotherEndProfileIsPlacedOnTheTracksTheFirstDoesntMeet()
    {
        var content = new ModuleFileContent { Module = new Module { Name = "Munkeröd", Drawing = Drawing(TwoDoubleTracks) } };
        content = ModuleEnds.SetPlateEndProfile(1, DoubleTrack46, Catalogue).Apply(content);

        // The added end profile is a copy of the first, which fits no other tracks; changed to 57 mm c/c it moves to its tracks.
        content = ModuleEnds.AddEndProfile(1, DoubleTrack46, Catalogue).Apply(content);
        var added = content.Module.Drawing.ExitsOn(1)[1];
        content = ModuleEnds.SetEndProfile(added.Label, DoubleTrack337, Catalogue).Apply(content);

        var exits = content.Module.Drawing.ExitsOn(1);
        CollectionAssert.AreEqual(new[] { -150.0, -104 }, TrackPositions(exits[0], DoubleTrack46));
        CollectionAssert.AreEqual(new[] { 120.0, 177 }, TrackPositions(exits[1], DoubleTrack337));
        Assert.IsEmpty(EndProfileFitting.FreeTrackEnds(content.Module.Drawing, 1, content.FindEndProfile));
    }

    [TestMethod]
    public void AnEndProfileThatFitsNoTracksIsPlacedAsBefore()
    {
        var triple = Profile("3T", 400, -60, 0, 60);
        var content = new ModuleFileContent { Module = new Module { Name = "Munkeröd", Drawing = Drawing(TwoDoubleTracks) } };

        content = ModuleEnds.SetPlateEndProfile(1, triple, Catalogue with { EndProfiles = [.. Candidates, triple] }).Apply(content);

        Assert.AreEqual(0, ModuleEnds.FromUpperEdge(content.Module.Drawing, content.Module.Drawing.ExitsOn(1).Single(), triple)!.Value, Precision,
            "Placed at the module's upper edge, as a plate's first end profile is when nothing fits.");
    }

    // A track at the edge of the plate to be continued on a module not yet built: no end profile is matched to it.
    [TestMethod]
    public void ATrackForAFutureExtensionIsntMatched()
    {
        var drawing = Drawing(RotebroLeft);
        drawing.NumberTrackElements();
        var content = new ModuleFileContent { Module = new Module { Name = "Rotebro", Drawing = drawing } };
        var single = drawing.TrackElements.Single(t => t.ConnectionPoints().Any(p => p.Position.IsCloseTo(drawing.EndPlate(1)!.ExitPose(-90).Position)));

        content = ModuleTrackPlan.SetFutureExtension(single.Id, true).Apply(content);

        Assert.IsTrue(content.Module.Drawing.TrackElements.Single(t => t.Id == single.Id).IsFutureExtension);
        CollectionAssert.AreEqual(new[] { 43.0, 100 }, EndProfileFitting.TrackEnds(content.Module.Drawing, content.Module.Drawing.EndPlate(1)!).ToArray());
        Assert.DoesNotContain(f => f.Tracks.Contains(-90), EndProfileFitting.Fits(content.Module.Drawing, 1, [SingleTrack], Catalogue.FindEndProfile));

        content = ModuleTrackPlan.SetFutureExtension(single.Id, false).Apply(content);
        CollectionAssert.AreEqual(new[] { -90.0, 43, 100 }, EndProfileFitting.TrackEnds(content.Module.Drawing, content.Module.Drawing.EndPlate(1)!).ToArray());
    }

    /// <summary>Where the tracks of <paramref name="profile"/> at <paramref name="exit"/> are on its plate, in end view X from its centre, in order.</summary>
    private static double[] TrackPositions(ModuleExit exit, EndProfile profile) =>
        [.. profile.Oriented(exit.Orientation).Tracks.Select(t => Math.Round(exit.PlateOffset + t.Offset, 6)).Order()];

    /// <summary>
    /// A straight module <see cref="Length"/> long between two end plates without end profiles, with straight tracks from
    /// the left plate at <paramref name="leftTracks"/>, in end view X from its centre.
    /// </summary>
    private static ModuleDrawing Drawing(double[] leftTracks)
    {
        var left = new ModuleEndPlate { Id = 1, Pose = new Pose(Point.Origin, Angle.Half), Width = PlateWidth };
        var right = new ModuleEndPlate { Id = 2, Pose = new Pose(new Point(Length, 0), Angle.Zero), Width = PlateWidth };
        return new ModuleDrawing
        {
            EndPlates = [left, right],
            Sides =
            [
                new ModuleSide { FromPlate = 1, ToPlate = 2, Mode = SideMode.Custom, Path = PathDrawing.Polyline([left.RightCorner, right.LeftCorner]) },
                new ModuleSide { FromPlate = 2, ToPlate = 1, Mode = SideMode.Custom, Path = PathDrawing.Polyline([right.RightCorner, left.LeftCorner]) },
            ],
            TrackElements = [.. leftTracks.Select(offset => new StraightTrack { Start = new Pose(left.ExitPose(offset).Position, Angle.Zero), Length = Length / 2 }),
                new BufferStop { Pose = new Pose(new Point(Length / 2, 0), Angle.Half) }],
        };
    }

    private static EndProfile Profile(string designation, double width, params double[] tracks) => new()
    {
        Id = Guid.NewGuid(),
        Designation = designation,
        Scale = "H0",
        Outline = PathDrawing.Rectangle(new Point(0, -50), width, 100, Angle.Zero),
        Tracks = [.. tracks.Select(offset => new EndProfileTrack { Offset = offset, Gauges = [16.5] })],
    };
}
