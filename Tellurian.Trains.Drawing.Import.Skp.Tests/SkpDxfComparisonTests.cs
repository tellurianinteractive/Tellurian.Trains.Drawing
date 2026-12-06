using System.Globalization;

namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

/// <summary>
/// The modules in <c>TestData/</c> imported from their SketchUp files and from their 2D DXF exports give the same module.
/// The plates may be numbered from another corner of the outline, which depends on the order of the lines in the file;
/// and only the DXF export cuts tracks where text covers them, so only its import joins them again.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class SkpDxfComparisonTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("Munkeröd")]
    [DataRow("Trangvik")]
    [DataRow("Rotebro")]
    [DataRow("Rotebro kombiterminal")]
    [DataRow("Kristineberg")]
    [DataRow("Kristineberg Västra")]
    public void TheSketchUpFileGivesTheSameModuleAsItsDxfExport(string name)
    {
        var skp = TestSketchUp.Session.Import(TestFile($"{name}.skp"), name);
        var dxf = ModuleImporter.Import(File.ReadAllText(TestFile($"{name}.dxf")), name);

        var fromSkp = Summary.Of(skp.Import);
        var fromDxf = Summary.Of(dxf);
        TestContext.WriteLine($"SKP: {fromSkp}");
        TestContext.WriteLine($"DXF: {fromDxf}");

        Assert.AreEqual(fromDxf.ToString(), fromSkp.ToString(), StringComparer.Ordinal);
    }

    private static string TestFile(string name) => Path.Combine(AppContext.BaseDirectory, "TestData", name);

    /// <summary>What a module is made of, rounded to whole millimetres; the plates in order of their text.</summary>
    private sealed record Summary(string Text)
    {
        public static Summary Of(ModuleImportResult result)
        {
            if (result.Module is not { } module) return new($"none: {string.Join(", ", result.Findings.Select(f => f.Code))}");
            var drawing = module.Drawing;
            var tracks = drawing.TrackElements.OfType<FlexTrack>().ToList();
            var outline = ModuleGeometry.Outline(drawing, _ => null);
            return new(string.Create(CultureInfo.InvariantCulture,
                $"plates [{string.Join(" ", drawing.EndPlates.Select(p => $"{Mm(p.Width)}@({Mm(p.Pose.Position.X)},{Mm(p.Pose.Position.Y)})").Order(StringComparer.Ordinal))}], " +
                $"area {Math.Abs(outline?.Tessellate().SignedArea ?? 0) / 1e6:0.000} m², sections {drawing.Sections.Count}, " +
                $"tracks {tracks.Count} {tracks.Sum(t => t.Path.Tessellate().Length):0} mm, buffers {drawing.TrackElements.OfType<BufferStop>().Count()}, " +
                $"work areas {drawing.OperatorSpaces.Count} {drawing.OperatorSpaces.Sum(o => Math.Abs(o.Area.Tessellate().SignedArea)) / 1e6:0.000} m², " +
                $"findings [{string.Join(" ", result.Findings.Where(f => f.Code is not (ImportFindingCode.ShapesRemoved or ImportFindingCode.UnitsAssumed or ImportFindingCode.EntitiesIgnored or ImportFindingCode.TracksJoinedAcrossText)).Select(f => f.Code))}]"));
        }

        public override string ToString() => Text;

        /// <summary>Whole millimetres, without a sign on zero: -0.2 and 0.2 are both 0.</summary>
        private static double Mm(double value) => Math.Round(value) + 0.0;
    }
}
