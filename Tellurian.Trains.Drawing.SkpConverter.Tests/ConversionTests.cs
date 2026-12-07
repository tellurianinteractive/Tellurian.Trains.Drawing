namespace Tellurian.Trains.Drawing.SkpConverter.Tests;

[TestClass]
public sealed class ConversionTests
{
    private static readonly string[] AllButIgnoredNames = ["a", "b", "c", "e"];

    [TestMethod]
    public void AFileBecomesADrawingBesideIt()
    {
        var folder = Folder("a.skp");

        var plan = Conversion.Plan(new() { Input = Path.Combine(folder, "a.skp") });

        Assert.AreEqual(new Conversion(Path.Combine(folder, "a.skp"), Path.Combine(folder, "a.module.json")), plan.Single());
        Assert.AreEqual("a", plan[0].Name, StringComparer.Ordinal);
    }

    [TestMethod]
    public void ARootFolderGivesTheSketchUpFilesInItAndItsSubfoldersExceptThoseMarkedWithHash()
    {
        var folder = Folder("b.skp", "a.SKP", "notes.txt", Path.Combine("sub", "c.skp"), Path.Combine("#old", "d.skp"),
            Path.Combine("sub", "deeper", "e.skp"), Path.Combine("sub", "#draft", "f.skp"));

        var plan = Conversion.Plan(new() { Input = folder });

        CollectionAssert.AreEquivalent(AllButIgnoredNames, plan.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public void TheSubfoldersAreKeptBelowTheOutput()
    {
        var folder = Folder("a.skp", Path.Combine("sub", "c.skp"));
        var output = Path.Combine(folder, "out");

        var plan = Conversion.Plan(new() { Input = folder, Output = output });

        CollectionAssert.AreEqual(
            new[] { Path.Combine(output, "a.module.json"), Path.Combine(output, "sub", "c.module.json") },
            plan.Select(c => c.Target).ToArray());
    }

    [TestMethod]
    public void NeitherASketchUpFileNorAFolderGivesNothing()
    {
        var folder = Folder("notes.txt");

        Assert.IsEmpty(Conversion.Plan(new() { Input = Path.Combine(folder, "notes.txt") }));
        Assert.IsEmpty(Conversion.Plan(new() { Input = Path.Combine(folder, "missing") }));
    }

    private static string Folder(params string[] files)
    {
        var folder = Directory.CreateTempSubdirectory("skp2module-tests-").FullName;
        foreach (var file in files)
        {
            var path = Path.Combine(folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "");
        }
        return folder;
    }
}
