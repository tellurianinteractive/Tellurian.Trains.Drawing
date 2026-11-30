using System.Text.Json.Nodes;

namespace Tellurian.Trains.Drawing.Model.Tests;

/// <summary>
/// Keeps the schemas and examples in <c>schemas/</c>, public contracts (EX-7) that the Module Registry builds its API
/// from, equal to what the package's <see cref="DrawingFileSchema"/> and serialiser write. After a deliberate change,
/// run the tests with <c>TELLURIAN_UPDATE_SCHEMAS=1</c> to rewrite them, and log the change in
/// <c>schemas/CHANGELOG.md</c>. The tests of the schemas themselves are in the Models repository.
/// </summary>
[TestClass]
public sealed class SchemaGenerationTests
{
    [TestMethod]
    public void PublishedSchemasAreUpToDate()
    {
        foreach (var kind in DrawingFileSchema.Kinds)
        {
            var path = Path.Combine(RepositoryFiles.SchemaDirectory, DrawingFileSchema.FileName(kind));
            var generated = DrawingFileSchema.Create(kind);
            if (RepositoryFiles.IsUpdating) RepositoryFiles.Write(path, generated);
            Assert.IsTrue(File.Exists(path), $"{path} is missing. Run the tests with {RepositoryFiles.UpdateVariable}=1 to create it.");
            Assert.IsTrue(JsonNode.DeepEquals(generated, JsonNode.Parse(File.ReadAllText(path))),
                $"The {kind} schema has changed. Check that the change is backward compatible (EX-7), run the tests with {RepositoryFiles.UpdateVariable}=1 and log it in schemas/CHANGELOG.md.");
        }
    }

    [TestMethod]
    public void ExamplesMatchTheSchemasAndCanBeRead()
    {
        if (RepositoryFiles.IsUpdating) SchemaExamples.Write(RepositoryFiles.ExamplesDirectory);
        var files = Directory.Exists(RepositoryFiles.ExamplesDirectory) ? Directory.GetFiles(RepositoryFiles.ExamplesDirectory) : [];
        Assert.IsNotEmpty(files, $"There are no examples. Run the tests with {RepositoryFiles.UpdateVariable}=1 to create them.");
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var kind = DrawingFileFormat.KindOf(name);
            Assert.IsNotNull(kind, $"{name} has an unknown extension.");
            Assert.EndsWith(DrawingFileFormat.Extension(kind.Value), file, "Examples have the current file names.");
            var json = File.ReadAllText(file);
            SchemaValidator.AssertValid(kind.Value, json);
            Assert.AreEqual(kind.Value, DrawingFileSerializer.ReadHeader(json).Kind);
            Assert.IsNull(DrawingFileSerializer.ProblemOf(json), name);
        }
    }
}
