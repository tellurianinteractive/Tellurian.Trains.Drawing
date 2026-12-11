using Tellurian.Trains.Drawing.Editing.Modules;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>
/// End profiles given to an imported module's end plates by their tracks and width, each plate on its own, with the
/// default of several that fit, and the standards a plate points to by its width and track gaps.
/// </summary>
[TestClass]
public sealed class DefaultEndProfilesTests
{
    private const double Length = 1000;

    private static readonly ModuleStandard Fremo = Standard("FREMO/H0-RE");
    private static readonly ModuleStandard Mmm = Standard("MMM");

    private static readonly EndProfile Fremo500 = Profile("1A00H", Fremo, 500, isDefault: true, 0);
    private static readonly EndProfile Fremo500Other = Profile("B96L", Fremo, 500, isDefault: false, 0);
    private static readonly EndProfile Fremo296 = Profile("2E99S", Fremo, 296, isDefault: false, -23, 23);
    private static readonly EndProfile Mmm280 = Profile("1F280", Mmm, 280, isDefault: false, 0);
    private static readonly EndProfile Mmm280Other = Profile("1S280", Mmm, 280, isDefault: false, 0);
    private static readonly EndProfile Mmm480 = Profile("1F480", Mmm, 480, isDefault: false, -100);
    private static readonly EndProfile Mmm337 = Profile("2F337", Mmm, 337, isDefault: true, -28.5, 28.5);

    private static readonly Catalogue Catalogue = Catalogue.Empty with
    {
        Standards = [Fremo, Mmm],
        EndProfiles = [Fremo500, Fremo500Other, Fremo296, Mmm280, Mmm280Other, Mmm480, Mmm337],
    };

    [TestMethod]
    public void APlatePointsToTheStandardOfItsWidth()
    {
        Assert.AreSame(Fremo, PointedTo(Drawing(500, 0)).Single());
        Assert.AreSame(Mmm, PointedTo(Drawing(480, -100)).Single());
        Assert.AreSame(Mmm, PointedTo(Drawing(480 + DefaultEndProfiles.WidthTolerance, -100)).Single(), "Within the width tolerance.");
    }

    [TestMethod]
    public void APlatePointsToTheStandardOfItsTrackGap()
    {
        Assert.AreSame(Fremo, PointedTo(Drawing(600, -23, 23)).Single(), "46 mm, as FREMO's double track end profiles.");
        Assert.AreSame(Mmm, PointedTo(Drawing(600, -28.5, 28.5)).Single(), "57 mm, as MMM's.");
        Assert.AreSame(Mmm, PointedTo(Drawing(337, -28.5, 28.5)).Single(), "Width and gap agree.");
    }

    [TestMethod]
    public void AWidthAndGapOfNoStandardOrAnotherScalePointToNone()
    {
        Assert.IsEmpty(PointedTo(Drawing(600, 0)));
        Assert.IsEmpty(DefaultEndProfiles.StandardsOf(Drawing(500, 0), Drawing(500, 0).EndPlates[0], Catalogue, "N"));
    }

    [TestMethod]
    public void EachPlateGetsAnEndProfileOfItsOwnStandard()
    {
        // A transition module: an MMM 280 mm plate at one end and a FREMO 500 mm plate at the other.
        var content = Content(500, 0);
        content.Module.Drawing.EndPlates[0].Width = 280;

        var result = DefaultEndProfiles.Apply(content, Catalogue, "H0");

        Assert.AreEqual(PlateEndProfileOutcome.SeveralFit, result.Plates[0].Outcome, "Two MMM 280 mm end profiles, none of them the default.");
        Assert.AreSame(Mmm, result.Plates[0].Standards.Single());
        Assert.AreSame(Fremo500, result.Plates[1].Profile);
        Assert.IsNull(result.Content.Module.Standard, "MMM at one end and FREMO at the other.");
    }

    [TestMethod]
    public void AModuleOfTwoStandardsGetsTheOneGiven()
    {
        var content = Content(480, -100);
        content.Module.Drawing.EndPlates[1].Width = 500;

        var unknown = DefaultEndProfiles.Apply(content, Catalogue, "H0");
        var given = DefaultEndProfiles.Apply(content, Catalogue, "H0", Fremo);

        Assert.AreSame(Mmm480, unknown.Plates[0].Profile);
        Assert.IsNull(unknown.Content.Module.Standard, "MMM at one end and FREMO at the other.");
        Assert.AreSame(Fremo, given.Content.Module.Standard);
    }

    [TestMethod]
    [DataRow(-23.0, 23.0, "2E99S", DisplayName = "FREMO's 46 mm")]
    [DataRow(-28.5, 28.5, "2F337", DisplayName = "MMM's 57 mm")]
    public void APlateOfNoStandardWidthGetsTheEndProfileOfItsTrackGap(double first, double second, string expected)
    {
        var result = DefaultEndProfiles.Apply(Content(600, first, second), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.Given && p.Profile!.Designation == expected && p.IsByTrackGap));
    }

    [TestMethod]
    public void AnEndProfileOfTheTrackGapWiderThanThePlateIsntGiven()
    {
        var result = DefaultEndProfiles.Apply(Content(320, -28.5, 28.5), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.NoneFits));
    }

    [TestMethod]
    public void APlateOfNoStandardWidthWithMoreTracksThanTheEndProfileOfItsTrackGapGetsNone()
    {
        var result = DefaultEndProfiles.Apply(Content(600, -150, -23, 23), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.NoneFits));
    }

    [TestMethod]
    public void ASingleTrackPlateOfNoStandardWidthGetsNone()
    {
        var result = DefaultEndProfiles.Apply(Content(600, 0), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.NoneFits));
    }

    [TestMethod]
    public void TheOnlyEndProfileThatFitsIsGiven()
    {
        var result = DefaultEndProfiles.Apply(Content(480, -100), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.Given && p.Profile == Mmm480));
        Assert.HasCount(2, result.Content.Module.Drawing.Exits);
        Assert.AreSame(Mmm, result.Content.Module.Standard);
    }

    [TestMethod]
    public void OfSeveralThatFitTheDefaultIsGiven()
    {
        var result = DefaultEndProfiles.Apply(Content(500, 0), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Profile == Fremo500));
        Assert.IsTrue(result.Content.Module.Drawing.Exits.All(e => e.EndProfile!.Id == Fremo500.Id));
    }

    [TestMethod]
    public void OfSeveralThatFitWithoutADefaultNoneIsGiven()
    {
        var result = DefaultEndProfiles.Apply(Content(280, 0), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.SeveralFit));
        CollectionAssert.AreEquivalent(new[] { Mmm280, Mmm280Other }, result.Plates[0].Fitting.ToList());
        Assert.IsEmpty(result.Content.Module.Drawing.Exits);
        Assert.HasCount(2, result.Content.Module.Drawing.PlatesWithoutEndProfile());
    }

    [TestMethod]
    public void AnEndProfileOfAnotherWidthIsntGiven()
    {
        // A 296 mm double track profile meets no single track, and 500 mm profiles are wider than a 400 mm plate.
        var result = DefaultEndProfiles.Apply(Content(400, 0), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.NoneFits));
        Assert.IsEmpty(result.Content.Module.Drawing.Exits);
    }

    [TestMethod]
    public void TheEndProfilesMeetingTheMostTracksAreGivenAndTheOtherTracksCounted()
    {
        // MMM 480 meets the track at -100 on the left plate; the one at 150 goes on into a neighbouring module.
        var result = DefaultEndProfiles.Apply(Content(480, -100, 150), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Profile == Mmm480 && p.UnmetTracks == 1));
    }

    [TestMethod]
    public void AnEndProfileBeyondThePlateIsntGiven()
    {
        // A single track 150 mm off the centre of a 500 mm plate: a 500 mm profile there would reach beyond the plate.
        var result = DefaultEndProfiles.Apply(Content(500, 150), Catalogue, "H0");

        Assert.IsTrue(result.Plates.All(p => p.Outcome == PlateEndProfileOutcome.NoneFits));
    }

    [TestMethod]
    public void APlateWithAnEndProfileKeepsIt()
    {
        var once = DefaultEndProfiles.Apply(Content(500, 0), Catalogue, "H0").Content;

        var again = DefaultEndProfiles.Apply(once, Catalogue, "H0");

        Assert.IsTrue(again.Plates.All(p => p.Outcome == PlateEndProfileOutcome.AlreadyGiven));
        Assert.HasCount(2, again.Content.Module.Drawing.Exits);
    }

    private static IReadOnlyList<ModuleStandard> PointedTo(ModuleDrawing drawing) =>
        DefaultEndProfiles.StandardsOf(drawing, drawing.EndPlates[0], Catalogue, "H0");

    private static ModuleFileContent Content(double plateWidth, params double[] tracks) =>
        new() { Module = new Module { Name = "Imported", Drawing = Drawing(plateWidth, tracks) } };

    /// <summary>A straight module with plates of <paramref name="plateWidth"/> and straight tracks from end to end at <paramref name="tracks"/> from the left plate's centre.</summary>
    private static ModuleDrawing Drawing(double plateWidth, params double[] tracks)
    {
        var left = new ModuleEndPlate { Id = 1, Pose = new Pose(Point.Origin, Angle.Half), Width = plateWidth };
        var right = new ModuleEndPlate { Id = 2, Pose = new Pose(new Point(Length, 0), Angle.Zero), Width = plateWidth };
        return new ModuleDrawing
        {
            EndPlates = [left, right],
            Sides =
            [
                new ModuleSide { FromPlate = 1, ToPlate = 2, Mode = SideMode.Custom, Path = PathDrawing.Polyline([left.RightCorner, right.LeftCorner]) },
                new ModuleSide { FromPlate = 2, ToPlate = 1, Mode = SideMode.Custom, Path = PathDrawing.Polyline([right.RightCorner, left.LeftCorner]) },
            ],
            TrackElements = [.. tracks.Select(offset => new StraightTrack { Start = new Pose(left.ExitPose(offset).Position, Angle.Zero), Length = Length })],
        };
    }

    private static ModuleStandard Standard(string name) => new() { Id = Guid.NewGuid(), ShortName = name, Scale = new Scale { ShortName = "H0", Denominator = 87 } };

    private static EndProfile Profile(string designation, ModuleStandard standard, double width, bool isDefault, params double[] tracks) => new()
    {
        Id = Guid.NewGuid(),
        Designation = designation,
        Scale = "H0",
        Standards = [new(standard.Id!.Value, standard.ShortName)],
        IsDefault = isDefault,
        Outline = PathDrawing.Rectangle(new Point(0, -50), width, 100, Angle.Zero),
        Tracks = [.. tracks.Select(offset => new EndProfileTrack { Offset = offset, Gauges = [16.5] })],
    };
}
