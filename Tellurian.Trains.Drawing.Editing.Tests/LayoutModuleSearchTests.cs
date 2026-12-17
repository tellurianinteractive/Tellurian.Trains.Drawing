using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.Editing.Tests;

[TestClass]
public sealed class LayoutModuleSearchTests
{
    /// <summary>A module whose title is its designation and location, "Px02 0001 Salsborg förgrening", not its name.</summary>
    private static Module Salsborg => new()
    {
        Name = "Salsborgs förgrening",
        Prefix = "Px02",
        Number = 1,
        PackageLabel = "Södra",
        ModuleOwners = "Owner 1",
        OperationLocation = new Station { Name = "Salsborg förgrening", Signature = "Sgf" },
    };

    [TestMethod]
    public void EveryModuleIsFoundWhenNothingIsTyped()
    {
        Assert.IsTrue(LayoutModuleSearch.Matches(Salsborg, null));
        Assert.IsTrue(LayoutModuleSearch.Matches(Salsborg, "  "));
    }

    [TestMethod]
    [DataRow("salsborgs", DisplayName = "name")]
    [DataRow("px02 0001", DisplayName = "designation")]
    [DataRow("SGF", DisplayName = "signature")]
    [DataRow("södra", DisplayName = "package")]
    [DataRow("owner 1", DisplayName = "owner")]
    [DataRow("forgrening", DisplayName = "without accents")]
    [DataRow("grening sals", DisplayName = "words in any order")]
    public void IsFoundByWhatItIsCalled(string text) => Assert.IsTrue(LayoutModuleSearch.Matches(Salsborg, text));

    [TestMethod]
    [DataRow("Rotebro")]
    [DataRow("Salsborg Rotebro")]
    public void IsNotFoundWhenAWordIsMissing(string text) => Assert.IsFalse(LayoutModuleSearch.Matches(Salsborg, text));
}
