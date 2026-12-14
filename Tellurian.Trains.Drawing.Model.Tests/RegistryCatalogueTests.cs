namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// The catalogue downloaded from the Module Registry (<see cref="TestCatalogue"/>): that it is whole, and how its
/// end profiles fit, are auto-drawn and merge with a user's entries.
/// </summary>
[TestClass]
public sealed class RegistryCatalogueTests
{
    /// <summary>A single-track MMM end profile with the track in the middle, like the FREMO ones.</summary>
    private const string MmmCentred = "1F280";

    private static readonly string[] Scales = ["0", "H0", "N"];

    private static Catalogue Catalogue => TestCatalogue.Instance;

    private static EndProfile Profile(string designation) => TestCatalogue.H0(designation);

    private static JointFit Fit(string a, string b) =>
        JointFitEvaluator.Evaluate(Profile(a), ProfileOrientation.Normal, Profile(b), ProfileOrientation.Normal, Catalogue.Overrides).Fit;

    [TestMethod]
    public void LoadsTheTestCatalogue()
    {
        CollectionAssert.IsSubsetOf(new[] { "FREMO/H0-RE", "MMM", "MMM-2R", "MMM-3R", "FREMO/N-RE" }, Catalogue.Standards.Select(s => s.ShortName).ToArray());
        Assert.AreSequenceEqual(Scales, Catalogue.Scales.Select(s => s.ShortName));
        Assert.AreSame(Catalogue, TestCatalogue.Instance);
    }

    [TestMethod]
    public void ReferencesAreConsistent()
    {
        foreach (var standard in Catalogue.Standards)
        {
            Assert.IsNotNull(Catalogue.FindScale(standard.ScaleName), $"{standard} has an unknown scale.");
            if (standard.ExtendsStandardId is Guid extended) Assert.IsNotNull(Catalogue.FindStandard(extended), $"{standard} extends an unknown standard.");
            Assert.IsNotNull(StandardMerge.RegistryId(standard), $"{standard} has no Registry id.");
        }
        foreach (var profile in Catalogue.EndProfiles)
        {
            Assert.IsNotEmpty(profile.Standards, $"{profile} belongs to no standard.");
            Assert.IsTrue(profile.Standards.All(r => Catalogue.FindStandard(r.Id)?.ShortName == r.Name), $"{profile} refers to an unknown standard.");
            Assert.IsNotNull(EndProfileImport.RegistryId(profile), $"{profile} has no Registry id.");
        }
    }

    [TestMethod]
    public void IdsAreUnique()
    {
        var ids = Catalogue.Standards.Select(s => s.Id!.Value).Concat(Catalogue.AddOns.Select(a => a.Id)).Concat(Catalogue.EndProfiles.Select(p => p.Id)).ToList();
        Assert.HasCount(ids.Count, ids.Distinct());
    }

    [TestMethod]
    [DataRow(TestCatalogue.FremoSingleTrack, "B96")]
    [DataRow(TestCatalogue.FremoSingleTrackFlat, TestCatalogue.FremoSingleTrackFlat)]
    [DataRow(TestCatalogue.FremoDoubleTrack, TestCatalogue.FremoDoubleTrack)]
    [DataRow(MmmCentred, MmmCentred)]
    public void EndProfilesHaveShortNames(string designation, string shortName) =>
        Assert.AreEqual(shortName, Profile(designation).ShortNameOrDesignation);

    [TestMethod]
    public void SameSymmetricProfileFits() => Assert.AreEqual(JointFit.Fits, Fit(TestCatalogue.FremoSingleTrackFlat, TestCatalogue.FremoSingleTrackFlat));

    // B96 is a mountain profile: two ends fit only when one of them is built mirrored.
    [TestMethod]
    public void AsymmetricProfileFitsWhenOneEndIsMirrored()
    {
        var b96 = Profile(TestCatalogue.FremoSingleTrack);
        Assert.AreEqual(JointFit.Fits, JointFitEvaluator.Evaluate(b96, ProfileOrientation.Normal, b96, ProfileOrientation.Mirrored).Fit);
        Assert.AreEqual(JointFit.FitsWithMismatch, JointFitEvaluator.Evaluate(b96, ProfileOrientation.Normal, b96, ProfileOrientation.Normal).Fit);
    }

    private static ModuleDrawing Straight(string standard, string west, string east, bool isEndewender = false) =>
        ModuleAutoDraw.Create(new()
        {
            Name = "Test",
            Standard = standard,
            Straight = 1000,
            IsEndProfileSwitcher = isEndewender,
            Exits =
            [
                new() { Label = "W", Direction = ExitSide.Left, EndProfile = west },
                new() { Label = "E", Direction = ExitSide.Right, EndProfile = east },
            ],
        }, Catalogue).Module!.Drawing;

    private static JointFit Joint(ModuleExit a, ModuleExit b) =>
        JointFitEvaluator.Evaluate(Profile(a.EndProfile!.Name), a.Orientation, Profile(b.EndProfile!.Name), b.Orientation, Catalogue.Overrides).Fit;

    // ModuleDrawing §4.3: the far end of an asymmetric profile is mirrored, so the high side of B96 stays on
    // the same side of the track and two such modules join without mismatch.
    [TestMethod]
    public void AutoDrawMirrorsAnAsymmetricProfileAtTheFarEnd()
    {
        var module = Straight(TestCatalogue.FremoH0, TestCatalogue.FremoSingleTrack, TestCatalogue.FremoSingleTrack);
        CollectionAssert.AreEqual(new[] { ProfileOrientation.Normal, ProfileOrientation.Mirrored }, module.Exits.Select(e => e.Orientation).ToArray());
        Assert.AreEqual(JointFit.Fits, Joint(module.Exits[1], module.Exits[0]));
    }

    // An Endewender turns the profile over: the high side of B96 changes side, so the far end isn't mirrored.
    [TestMethod]
    public void EndewenderDoesNotMirrorTheFarEnd()
    {
        var module = Straight(TestCatalogue.FremoH0, TestCatalogue.FremoSingleTrack, TestCatalogue.FremoSingleTrack, isEndewender: true);
        Assert.IsTrue(module.Exits.All(e => e.Orientation == ProfileOrientation.Normal));
        Assert.AreEqual(JointFit.FitsWithMismatch, Joint(module.Exits[1], module.Exits[0]));
    }

    [TestMethod]
    public void AutoDrawDoesNotMirrorASymmetricProfile() =>
        Assert.IsTrue(Straight("MMM", MmmCentred, MmmCentred).Exits.All(e => e.Orientation == ProfileOrientation.Normal));

    // A module may have end profiles of different standards, e.g. FREMO at one end and MMM at the other.
    [TestMethod]
    public void TemplateCanHaveAnEndProfileOfAnotherStandardAtEachEnd()
    {
        var result = new ModuleTemplate
        {
            Kind = ModuleTemplateKind.Straight,
            Name = "Transition",
            Standard = Catalogue.FindStandard(TestCatalogue.FremoH0)!,
            EndProfile = Profile(TestCatalogue.FremoSingleTrack),
            SecondEndProfile = Profile(MmmCentred),
            Straight = 1000,
        }.Create(Catalogue);
        Assert.IsTrue(result.IsDrawn, string.Join("; ", result.Notes));
        CollectionAssert.AreEqual(new[] { TestCatalogue.FremoSingleTrack, MmmCentred }, result.Module!.Drawing.Exits.Select(e => e.EndProfile!.Name).ToArray());
    }

    // Exit criterion of Phase 2: FREMO and MMM single track are classified as expected.
    [TestMethod]
    public void FremoH0AndMmmFitWithClamps()
    {
        Assert.AreEqual(JointFit.FitsWithClamps, Fit(TestCatalogue.FremoSingleTrack, MmmCentred));
        Assert.AreEqual(JointFit.FitsWithClamps, Fit(MmmCentred, TestCatalogue.FremoSingleTrack));
    }

    [TestMethod]
    // The rail system is the module end's, not the end profile's (decision 22 of the Models' CrossAppReview.md).
    public void EndsWiredTwoRailAndThreeRailAreIncompatible()
    {
        var result = JointFitEvaluator.Evaluate(Profile(MmmCentred), ProfileOrientation.Normal, null, Profile(MmmCentred), ProfileOrientation.Normal, null,
            railSystemsA: [RailSystem.TwoRail], railSystemsB: [RailSystem.ThreeRail]);
        Assert.AreEqual(JointFit.Incompatible, result.Fit);
        Assert.IsTrue(result.Differences.HasFlag(FitDifferences.RailSystem));
    }

    // Checked with the user 2026-12-14: laid over each other at the track, 140 mm from one side of all the MMM end profiles.
    [TestMethod]
    [DataRow("1F480", "1F280", JointFit.Fits)]
    [DataRow("1F680", "1F480", JointFit.Fits)]
    [DataRow("1F680", "1F280", JointFit.Fits)]
    [DataRow("1F480", "1F480", JointFit.Fits)]
    [DataRow("2F480", "2F337", JointFit.Fits)]
    [DataRow("1A00H", "E96", JointFit.FitsWithMismatch)]
    [DataRow("1F280", "1A00H", JointFit.FitsWithClamps)]
    [DataRow("2F337", "2A00H", JointFit.Incompatible)]
    public void EndProfilesOfDifferentWidthsMeetAtTheirTracks(string a, string b, JointFit expected)
    {
        foreach (var (first, second) in new[] { (a, b), (b, a) })
            Assert.AreEqual(expected, JointFitEvaluator.Evaluate(Profile(first), ProfileOrientation.Normal, Profile(second), ProfileOrientation.Mirrored).Fit);
    }

    [TestMethod]
    [DataRow("1F480")]
    [DataRow("B96L")]
    public void EqualAsymmetricEndsTurnedAgainstEachOtherAreBoltedButDoNotMatch(string designation)
    {
        var result = JointFitEvaluator.Evaluate(Profile(designation), ProfileOrientation.Normal, Profile(designation), ProfileOrientation.Normal);

        Assert.AreEqual(JointFit.FitsWithMismatch, result.Fit);
        Assert.AreEqual(JoinMethod.Bolted, result.JoinMethod);
    }

    [TestMethod]
    public void SingleAndDoubleTrackAreIncompatible() => Assert.AreEqual(JointFit.Incompatible, Fit(TestCatalogue.FremoSingleTrack, TestCatalogue.FremoDoubleTrack));

    // The Registry has no drawn N end profile: this one is like the FREMO N plate, 300 mm wide with track gauge 9 mm.
    [TestMethod]
    public void DifferentScalesAreIncompatible()
    {
        var fremoN = EndProfileTemplate.Create(new() { Designation = "FREMO-N", Scale = "N", PlateWidth = 300, PlateTop = -20, PlateBottom = -80, Gauge = 9 });
        Assert.AreEqual(JointFit.Incompatible, JointFitEvaluator.Evaluate(Profile(TestCatalogue.FremoSingleTrackFlat), ProfileOrientation.Normal, fremoN, ProfileOrientation.Normal).Fit);
    }

    // The Registry's 2A00H is asymmetric too, by its track positions and screw holes, but its ground line is symmetric.
    [TestMethod]
    public void OfTheFremoProfilesOnlyTheMountainProfilesHaveAnAsymmetricGroundLine()
    {
        var fremo = Catalogue.FindStandard(TestCatalogue.FremoH0)!.Id!.Value;
        var asymmetric = Catalogue.EndProfilesOf(fremo).Where(p => p.HasOutline() && EndProfileAnalysis.AsymmetricElements(p).HasFlag(FitDifferences.GroundLine)).Select(p => p.Designation).ToArray();
        // The mountain (Berg, Alp) profiles drawn in the Registry by 2026-12-10, with their slope on one side.
        CollectionAssert.AreEquivalent(new[] { "2B00L", "Alp10", "B02", "B02H", "B02L", "B09H", "B09L", "B96H", TestCatalogue.FremoSingleTrack }, asymmetric);
        Assert.AreEqual(FitDifferences.GroundLine, EndProfileAnalysis.AsymmetricElements(Profile(TestCatalogue.FremoSingleTrack)) & ~FitDifferences.Outline);
    }

    // The Registry gives no default end profiles; a user sets them on the standards.
    [TestMethod]
    [DataRow(TestCatalogue.FremoH0, 1, TestCatalogue.FremoSingleTrack)]
    [DataRow(TestCatalogue.FremoH0, 2, TestCatalogue.FremoDoubleTrack)]
    [DataRow("MMM", 1, MmmCentred)]
    public void AutoDrawInfersExitsFromTheStandard(string standard, int tracks, string expectedProfile)
    {
        var fremo = Catalogue.FindStandard(TestCatalogue.FremoH0)!;
        var mmm = Catalogue.FindStandard("MMM")!;
        var catalogue = Catalogue
            .With(fremo.With(edited => { edited.DefaultSingleTrackEndProfileId = Profile(TestCatalogue.FremoSingleTrack).Id; edited.DefaultDoubleTrackEndProfileId = Profile(TestCatalogue.FremoDoubleTrack).Id; }))
            .With(mmm.With(edited => { edited.DefaultSingleTrackEndProfileId = Profile(MmmCentred).Id; }));

        var result = ModuleAutoDraw.Create(new() { Name = "Test", Standard = standard, Straight = 1000, NumberOfThroughTracks = tracks }, catalogue);

        Assert.AreEqual(AutoDrawStatus.Complete, result.Status, string.Join(" ", result.Notes));
        Assert.IsTrue(result.Module!.Drawing.Exits.All(e => e.EndProfile!.Name == expectedProfile));
        Assert.HasCount(tracks, result.Module.Drawing.TrackElements);
    }

    [TestMethod]
    public void WithoutADefaultEndProfileAutoDrawNeedsTheExits()
    {
        var result = ModuleAutoDraw.Create(new() { Name = "Test", Standard = TestCatalogue.FremoH0, Straight = 1000, NumberOfThroughTracks = 1 }, Catalogue);
        Assert.AreEqual(AutoDrawStatus.NeedsManualDrawing, result.Status);
        Assert.Contains(n => n.Code == AutoDrawNoteCode.MissingDefaultEndProfile, result.Notes);
    }

    // Every end profile drawn in the Registry has a stored plate.
    [TestMethod]
    public void ALayoutDrawingWithAnEndProfileWithAPlateCanBeWritten()
    {
        var layout = new LayoutDrawingContent();
        layout.Include(Profile(TestCatalogue.FremoSingleTrackFlat));
        var drawing = new LayoutDrawing { Id = Guid.NewGuid(), Name = "Test", Locality = TestLocalityDrawings.Club(), Layout = layout };

        var read = DrawingFileSerializer.DeserializeLayoutDrawing(ModuleDrawFiles.Serialize(drawing));

        Assert.AreEqual(Profile(TestCatalogue.FremoSingleTrackFlat).Plate!.Bottom, Assert.ContainsSingle(read.Layout.EndProfiles).Plate!.Bottom, Precision);
    }

    [TestMethod]
    public void CatalogueFileMatchesTheSchemaAndRoundTrips()
    {
        var json = DrawingFileSerializer.Serialize(Catalogue);
        SchemaValidator.AssertValid(DrawingFileKind.Catalogue, json);
        Assert.AreEqual(json, DrawingFileSerializer.Serialize(DrawingFileSerializer.DeserializeCatalogue(json)));
    }

    // CA-2: user entries are kept apart from the imported ones and are merged into one catalogue.
    [TestMethod]
    public void UserEntriesAreAddedToTheImportedOnes()
    {
        var copy = Profile(TestCatalogue.FremoSingleTrack).With(edited => { edited.Id = Guid.NewGuid(); edited.Designation = "MY-B96"; });
        var user = new Catalogue { EndProfiles = [copy], Scales = [new() { ShortName = "TT", Denominator = 120 }] };
        var merged = Catalogue.Merge(Catalogue, user);
        Assert.HasCount(Catalogue.EndProfiles.Count + 1, merged.EndProfiles);
        Assert.IsNotNull(merged.FindEndProfile(TestCatalogue.FremoSingleTrack, "H0"));
        Assert.IsNotNull(merged.FindEndProfile("MY-B96", "H0"));
        Assert.IsNotNull(merged.FindScale("TT"));
        Assert.AreEqual(Catalogue.Version, merged.Version);
        Assert.HasCount(Catalogue.EndProfiles.Count, TestCatalogue.Instance.EndProfiles, "The imported catalogue is unchanged.");
    }

    [TestMethod]
    public void UserEntryReplacesImportedEntryWithTheSameKey()
    {
        var standard = Catalogue.FindStandard("MMM-2R")!.With(edited => { edited.DefaultCurveRadius = 1800; });
        var user = new Catalogue { Standards = [standard], Scales = [new() { ShortName = " h0 ", Denominator = 87 }] };
        var merged = Catalogue.Merge(Catalogue, user);
        Assert.HasCount(Catalogue.Standards.Count, merged.Standards);
        Assert.AreEqual(1800, merged.FindStandard("MMM-2R")!.DefaultCurveRadius);
        Assert.HasCount(Catalogue.Scales.Count, merged.Scales);
    }

    [TestMethod]
    public void UserOverrideReplacesImportedOverrideOfTheSamePair()
    {
        var a = Profile(TestCatalogue.FremoSingleTrack).Id;
        var b = Profile(MmmCentred).Id;
        var imported = Catalogue with { Overrides = [new() { FirstEndProfileId = a, SecondEndProfileId = b, Fit = JointFit.FitsWithClamps }] };
        var user = new Catalogue { Overrides = [new() { FirstEndProfileId = b, SecondEndProfileId = a, Fit = JointFit.Fits, Note = "Our club adapter." }] };
        var merged = Catalogue.Merge(imported, user);
        Assert.AreEqual(JointFit.Fits, merged.Overrides.Single().Fit);
    }
}
