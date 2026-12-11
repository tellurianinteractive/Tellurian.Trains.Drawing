namespace Tellurian.Trains.Drawing.SkpConverter.Tests;

[TestClass]
public sealed class ConverterOptionsTests
{
    [TestMethod]
    public void TheInputAndAllOptionsAreRead()
    {
        var parsed = ConverterOptions.TryParse(["drawings", "--out", "out", "--overwrite", "--scale", "160", "--catalogue", "registry.catalogue.json", "--sdk", @"C:\SDK"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Input = "drawings", Output = "out", Sdk = @"C:\SDK", Overwrites = true, Scale = 160, Catalogue = "registry.catalogue.json" }, options);
    }

    [TestMethod]
    public void OnlyTheInputIsNeeded()
    {
        var parsed = ConverterOptions.TryParse(["Munkeröd.skp"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Input = "Munkeröd.skp" }, options);
        Assert.AreEqual(87, options!.Scale, "H0 when no scale is given.");
    }

    [TestMethod]
    [DataRow(new string[0], "Give a SketchUp file or a folder.")]
    [DataRow(new[] { "a.skp", "b.skp" }, "Unknown argument: b.skp")]
    [DataRow(new[] { "a.skp", "--colour" }, "Unknown argument: --colour")]
    [DataRow(new[] { "a.skp", "--out" }, "--out needs a path.")]
    [DataRow(new[] { "a.skp", "--catalogue" }, "--catalogue needs a path.")]
    [DataRow(new[] { "a.skp", "--sdk", "--overwrite" }, "--sdk needs a path.")]
    [DataRow(new[] { "a.skp", "--scale", "H0" }, "--scale needs a scale, such as 87 for H0.")]
    [DataRow(new[] { "a.skp", "--scale" }, "--scale needs a scale, such as 87 for H0.")]
    [DataRow(new[] { "--registry" }, "--registry needs --out <folder>.")]
    [DataRow(new[] { "--registry", "a.skp", "--out", "out" }, "Unknown argument: a.skp")]
    [DataRow(new[] { "--registry", "--out", "out", "--upload", "out" }, "Give either --registry, --autodraw or --upload.")]
    [DataRow(new[] { "--registry", "--out", "out", "--person", "1", "--group", "2" }, "Give either --person or --group.")]
    [DataRow(new[] { "--registry", "--out", "out", "--person", "x" }, "--person needs the Registry's id.")]
    [DataRow(new[] { "--registry", "--out", "out", "--group", "0" }, "--group needs the Registry's id.")]
    [DataRow(new[] { "a.skp", "--person", "1" }, "--person and --group are for --registry and --autodraw.")]
    [DataRow(new[] { "a.skp", "--drawn" }, "--drawn is for --registry.")]
    [DataRow(new[] { "a.skp", "--modules", "m.json" }, "--modules is for --registry and --autodraw.")]
    [DataRow(new[] { "--registry", "--out", "out", "--modules", "m.json", "--person", "1" }, "Give either --modules or --person and --group.")]
    [DataRow(new[] { "--registry", "--out", "out", "--modules" }, "--modules needs a path.")]
    [DataRow(new[] { "--autodraw", "--catalogue", "c.json" }, "--autodraw needs --out <folder>.")]
    [DataRow(new[] { "--autodraw", "--out", "out" }, "--autodraw needs --catalogue <file>.")]
    [DataRow(new[] { "--autodraw", "--registry", "--out", "out" }, "Give either --registry or --autodraw.")]
    [DataRow(new[] { "--autodraw", "--out", "out", "--catalogue", "c.json", "--drawn" }, "--drawn is for --registry: modules with a drawing aren't auto-drawn.")]
    [DataRow(new[] { "--upload" }, "--upload needs a module drawing or a folder.")]
    [DataRow(new[] { "a.skp", "--upload", "out" }, "--upload needs a module drawing or a folder.")]
    public void WrongArgumentsAreExplained(string[] args, string expected)
    {
        var parsed = ConverterOptions.TryParse(args, out _, out var error);

        Assert.IsFalse(parsed);
        Assert.AreEqual(expected, error, StringComparer.Ordinal);
    }

    [TestMethod]
    public void TheRegistryModeNeedsNoInput()
    {
        var parsed = ConverterOptions.TryParse(["--registry", "--out", "out", "--group", "12", "--drawn", "--catalogue", "registry.catalogue.json"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Mode = ConverterMode.Registry, Output = "out", GroupId = 12, IncludesDrawn = true, Catalogue = "registry.catalogue.json" }, options);
    }

    [TestMethod]
    public void TheRegistrysModulesCanComeFromAFile()
    {
        var parsed = ConverterOptions.TryParse(["--registry", "--out", "out", "--modules", "skp-modules.json"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Mode = ConverterMode.Registry, Output = "out", ModulesFile = "skp-modules.json" }, options);
    }

    [TestMethod]
    public void TheAutoDrawModeTakesTheRegistrysOptions()
    {
        var parsed = ConverterOptions.TryParse(["--autodraw", "--out", "out", "--catalogue", "registry.catalogue.json", "--modules", "modules.json", "--overwrite"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Mode = ConverterMode.AutoDraw, Output = "out", Catalogue = "registry.catalogue.json", ModulesFile = "modules.json", Overwrites = true }, options);
    }

    [TestMethod]
    public void TheUploadModeTakesTheDrawings()
    {
        var parsed = ConverterOptions.TryParse(["--upload", "out"], out var options, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(new ConverterOptions { Mode = ConverterMode.Upload, Input = "out" }, options);
    }

    [TestMethod]
    public void HelpGivesNoError()
    {
        var parsed = ConverterOptions.TryParse(["a.skp", "--help"], out _, out var error);

        Assert.IsFalse(parsed);
        Assert.AreEqual("", error, StringComparer.Ordinal);
    }
}
