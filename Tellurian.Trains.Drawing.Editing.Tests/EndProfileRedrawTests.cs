using System.Text.Json;
using Tellurian.Trains.Drawing.Editing.EndProfiles;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Tests;

/// <summary>A new drawing of an end profile of the catalogue, e.g. imported from the standard's DXF drawing.</summary>
[TestClass]
public sealed class EndProfileRedrawTests
{
    [TestMethod]
    public void TheDrawingKeepsWhatIdentifiesTheProfileAndHasItsOwnShape()
    {
        var existing = new EndProfile
        {
            Id = Guid.NewGuid(),
            Designation = "B96L",
            ShortName = "B96",
            Scale = "H0",
            Standards = [new(Guid.NewGuid(), "FREMO/H0-RE")],
            IsDefault = true,
            ExternalReferences = new(StringComparer.Ordinal) { ["moduleRegistry"] = JsonSerializer.SerializeToElement(new Dictionary<string, int>(StringComparer.Ordinal) { ["endProfileId"] = 7 }) },
            ScrewHolePattern = "FREMO-H0",
            Revision = 3,
            RevisionLog = [new() { Name = "Stefan", Date = new DateOnly(2026, 11, 21) }],
            ScrewHoles = [new(new Point(0, -65), 12)],
        };
        var drawing = new EndProfile
        {
            Id = Guid.NewGuid(),
            Designation = "B96_NA",
            Scale = "H0",
            Tracks = [new() { Offset = 0, Gauges = [16.5] }],
            ScrewHoles = [new(new Point(0, -69), 12)],
        };

        var redrawn = EndProfileRedraw.Of(existing, drawing);

        Assert.AreEqual(existing.Id, redrawn.Id);
        Assert.AreEqual("B96L", redrawn.Designation, StringComparer.Ordinal);
        Assert.AreEqual("B96", redrawn.ShortName, StringComparer.Ordinal);
        Assert.AreSequenceEqual(existing.Standards, redrawn.Standards);
        Assert.IsTrue(redrawn.IsDefault);
        Assert.IsTrue(redrawn.ExternalReferences!.ContainsKey("moduleRegistry"), "The Registry knows it as the same profile.");
        Assert.AreEqual("FREMO-H0", redrawn.ScrewHolePattern, StringComparer.Ordinal);
        Assert.AreEqual(3, redrawn.Revision);
        Assert.HasCount(1, redrawn.RevisionLog);
        Assert.AreEqual(new Point(0, -69), redrawn.ScrewHoles.Single().Center, "The drawing's screw holes.");
        Assert.HasCount(1, redrawn.Tracks);
        Assert.HasCount(1, existing.ScrewHoles, "The existing profile is unchanged.");
        Assert.AreEqual(new Point(0, -65), existing.ScrewHoles.Single().Center);
    }

    [TestMethod]
    public void AProfileWithoutStandardsKeepsThoseOfTheDrawing()
    {
        var existing = new EndProfile { Id = Guid.NewGuid(), Designation = "X", Scale = "H0" };
        var drawing = new EndProfile { Id = Guid.NewGuid(), Designation = "Y", Scale = "H0", Standards = [new(Guid.NewGuid(), "FREMO/H0-RE")], ScrewHolePattern = "FREMO-H0" };

        var redrawn = EndProfileRedraw.Of(existing, drawing);

        Assert.HasCount(1, redrawn.Standards);
        Assert.AreEqual("FREMO-H0", redrawn.ScrewHolePattern, StringComparer.Ordinal);
    }
}
