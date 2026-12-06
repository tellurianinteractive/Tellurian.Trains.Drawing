namespace Tellurian.Trains.Drawing.SkpConverter.Tests;

[TestClass]
public sealed class ConverterOptionsTests
{
    [TestMethod]
    public void TheInputAndAllOptionsAreRead()
    {
        var parsed = ConverterOptions.TryParse(["drawings", "--out", "out", "--overwrite", "--sdk", @"C:\SDK"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Input = "drawings", Output = "out", Sdk = @"C:\SDK", Overwrites = true }, options);
    }

    [TestMethod]
    public void OnlyTheInputIsNeeded()
    {
        var parsed = ConverterOptions.TryParse(["Munkeröd.skp"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Input = "Munkeröd.skp" }, options);
    }

    [TestMethod]
    [DataRow(new string[0], "Give a SketchUp file or a folder.")]
    [DataRow(new[] { "a.skp", "b.skp" }, "Unknown argument: b.skp")]
    [DataRow(new[] { "a.skp", "--colour" }, "Unknown argument: --colour")]
    [DataRow(new[] { "a.skp", "--out" }, "--out needs a path.")]
    [DataRow(new[] { "a.skp", "--sdk", "--overwrite" }, "--sdk needs a path.")]
    public void WrongArgumentsAreExplained(string[] args, string expected)
    {
        var parsed = ConverterOptions.TryParse(args, out _, out var error);

        Assert.IsFalse(parsed);
        Assert.AreEqual(expected, error, StringComparer.Ordinal);
    }

    [TestMethod]
    public void HelpGivesNoError()
    {
        var parsed = ConverterOptions.TryParse(["a.skp", "--help"], out _, out var error);

        Assert.IsFalse(parsed);
        Assert.AreEqual("", error, StringComparer.Ordinal);
    }
}
