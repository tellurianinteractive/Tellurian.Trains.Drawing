namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// The Module Registry's catalogue (<see cref="TestCatalogue"/>) with entries of the kinds it gives none of, as a user
/// adds them: an add-on of the Swedish standard MMM-2R and an override between an MMM and a FREMO end profile. For
/// the tests of what a choice of country or scale offers.
/// </summary>
internal static class RegistryCatalogueWithUserEntries
{
    /// <summary>The MMM end profile of the override.</summary>
    public const string MmmEndProfile = "1F480";

    /// <summary>The catalogue, the same instance every time.</summary>
    public static readonly Catalogue Instance = Create();

    private static Catalogue Create()
    {
        var registry = TestCatalogue.Instance;
        var mmm2R = registry.FindStandard("MMM-2R") ?? throw new InvalidOperationException("MMM-2R isn't in the test catalogue.");
        return registry
            .With(new StandardAddOn { Id = Guid.NewGuid(), ShortName = "MMM-Summer", BaseStandardId = mmm2R.Id!.Value })
            .With(new EndProfileCompatibilityOverride
            {
                FirstEndProfileId = TestCatalogue.H0(TestCatalogue.FremoSingleTrack).Id,
                SecondEndProfileId = TestCatalogue.H0(MmmEndProfile).Id,
                Fit = JointFit.FitsWithClamps,
            });
    }
}
