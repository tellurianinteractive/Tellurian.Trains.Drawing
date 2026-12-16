using Tellurian.Trains.Drawing.App.Layouts;

namespace Tellurian.Trains.Drawing.App.Tests.Layouts;

/// <summary>A module's name in the lists of a layout drawing follows the rule it is written on the module by.</summary>
[TestClass]
public sealed class LayoutTextsTests
{
    [TestMethod]
    public void TheNameComesFirstWithTheDesignationAfterIt()
    {
        var module = new Module { Name = "Tellby", Prefix = "SFjä", Number = 7900, ModuleOwners = "Stefan" };

        Assert.AreEqual("Tellby SFjä 7900", LayoutTexts.Name(module));
    }

    [TestMethod]
    public void WithoutANameTheDesignationIsTheName()
    {
        var module = new Module { Name = "", Prefix = "SFjä", Number = 7900 };

        Assert.AreEqual("SFjä 7900", LayoutTexts.Name(module));
    }

    [TestMethod]
    public void WithoutAPrefixTheOwnersAreLeftOut()
    {
        var module = new Module { Name = "Tellby", ModuleOwners = "Stefan" };

        Assert.AreEqual("Tellby", LayoutTexts.Name(module));
    }
}
