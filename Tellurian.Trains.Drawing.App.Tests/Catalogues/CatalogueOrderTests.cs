using Tellurian.Trains.Drawing.App.Catalogues;

namespace Tellurian.Trains.Drawing.App.Tests.Catalogues;

/// <summary>Catalogue entries are listed by scale, standard and end profile or locality.</summary>
[TestClass]
public sealed class CatalogueOrderTests
{
    private static ModuleStandard Standard(string scale, string name) => new() { Id = Guid.NewGuid(), ShortName = name, Scale = new() { ShortName = scale } };

    private static EndProfile Profile(string scale, string designation, params ModuleStandard[] standards) => new()
    {
        Id = Guid.NewGuid(),
        Designation = designation,
        Scale = scale,
        Standards = [.. standards.Select(s => new CatalogueReference(s.Id!.Value, s.ShortName))],
    };

    [TestMethod]
    public void ScalesAreOrderedBySizeTheLargestFirst()
    {
        var scales = new[] { "N", "Z9", "H0", "TT", "0", "I", "00" }.Select(name => new Scale { ShortName = name });

        CollectionAssert.AreEqual(new[] { "I", "0", "00", "H0", "TT", "N", "Z9" }, scales.InCatalogueOrder().Select(s => s.ShortName).ToArray(), "A scale the suite doesn't know comes last.");
    }

    [TestMethod]
    public void EntriesOfALargerScaleComeFirst()
    {
        var standards = new[] { Standard("N", "A-N"), Standard("0", "Z-0"), Standard("H0", "M-H0") };
        var profiles = new[] { Profile("N", "A"), Profile("H0", "B"), Profile("0", "C") };

        CollectionAssert.AreEqual(new[] { "Z-0", "M-H0", "A-N" }, standards.InCatalogueOrder().Select(s => s.ShortName).ToArray());
        CollectionAssert.AreEqual(new[] { "C", "B", "A" }, profiles.InCatalogueOrder().Select(p => p.Designation).ToArray());
    }

    [TestMethod]
    public void StandardsAreOrderedByScaleThenName()
    {
        var standards = new[] { Standard("N", "FREMO/N"), Standard("H0", "MMM-2R"), Standard("H0", "FREMO/H0-RE") };

        CollectionAssert.AreEqual(new[] { "FREMO/H0-RE", "MMM-2R", "FREMO/N" }, standards.InCatalogueOrder().Select(s => s.ShortName).ToArray());
    }

    [TestMethod]
    public void EndProfilesAreOrderedByScaleStandardAndDesignation()
    {
        var (fremo, mmm, fremoN) = (Standard("H0", "FREMO"), Standard("H0", "MMM"), Standard("N", "FREMO/N"));
        var profiles = new[]
        {
            Profile("N", "A-N", fremoN),
            Profile("H0", "A-MMM", mmm),
            Profile("H0", "Z-FREMO", fremo),
            Profile("H0", "B-NONE"),
            Profile("H0", "B-FREMO", fremo),
        };

        CollectionAssert.AreEqual(new[] { "B-FREMO", "Z-FREMO", "A-MMM", "B-NONE", "A-N" }, profiles.InCatalogueOrder().Select(p => p.Designation).ToArray(),
            "Within a scale by standard; profiles without a standard last.");
    }

    [TestMethod]
    public void AddOnsAndOverridesFollowTheirStandardsAndEndProfiles()
    {
        var (fremo, mmm) = (Standard("H0", "FREMO"), Standard("H0", "MMM"));
        var (a, b) = (Profile("H0", "A", fremo), Profile("H0", "B", mmm));
        var catalogue = Catalogue.Empty with { Standards = [fremo, mmm], EndProfiles = [b, a] };
        StandardAddOn AddOn(ModuleStandard standard, string name) => new() { Id = Guid.NewGuid(), BaseStandardId = standard.Id!.Value, ShortName = name };
        EndProfileCompatibilityOverride Override(EndProfile first, EndProfile second) => new() { FirstEndProfileId = first.Id, SecondEndProfileId = second.Id, Fit = JointFit.Fits };

        CollectionAssert.AreEqual(new[] { "Z", "Summer" }, new[] { AddOn(mmm, "Summer"), AddOn(fremo, "Z") }.InCatalogueOrder(catalogue).Select(x => x.ShortName).ToArray());
        CollectionAssert.AreEqual(new[] { a.Id, b.Id }, new[] { Override(b, a), Override(a, b) }.InCatalogueOrder(catalogue).Select(o => o.FirstEndProfileId).ToArray());
    }

    [TestMethod]
    public void LocalitiesAreOrderedByCountryAndName()
    {
        CatalogueLocality Locality(string country, string name) => new() { Id = Guid.NewGuid(), Name = name, Country = country };
        var localities = new[] { Locality("SE", "Värnamo"), Locality("DK", "Odense"), Locality("SE", "Borås") };

        CollectionAssert.AreEqual(new[] { "Odense", "Borås", "Värnamo" }, localities.InCatalogueOrder().Select(l => l.Name).ToArray());
    }
}
