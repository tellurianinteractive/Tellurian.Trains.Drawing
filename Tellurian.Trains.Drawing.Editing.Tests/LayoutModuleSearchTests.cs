using Tellurian.Trains.Drawing.Editing.LayoutDrawings;
using Tellurian.Trains.Models.Layouts;

namespace Tellurian.Trains.Drawing.Editing.Tests;

[TestClass]
public sealed class LayoutModuleSearchTests
{
    /// <summary>A module whose title is its designation and location, "HLin 0001 Salsborg förgrening", not its name.</summary>
    private static Module Salsborg => new()
    {
        Name = "Salsborgs förgrening",
        Prefix = "HLin",
        Number = 1,
        PackageLabel = "Södra",
        ModuleOwners = "Hugo Lindahl",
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
    [DataRow("hlin 0001", DisplayName = "designation")]
    [DataRow("SGF", DisplayName = "signature")]
    [DataRow("södra", DisplayName = "package")]
    [DataRow("lindahl", DisplayName = "owner")]
    [DataRow("forgrening", DisplayName = "without accents")]
    [DataRow("grening sals", DisplayName = "words in any order")]
    public void IsFoundByWhatItIsCalled(string text) => Assert.IsTrue(LayoutModuleSearch.Matches(Salsborg, text));

    [TestMethod]
    [DataRow("Rotebro")]
    [DataRow("Salsborg Rotebro")]
    public void IsNotFoundWhenAWordIsMissing(string text) => Assert.IsFalse(LayoutModuleSearch.Matches(Salsborg, text));
}
