using Tellurian.Trains.Drawing.Import.Skp.Native;
using static Tellurian.Trains.Drawing.Import.Skp.Native.SketchUpApi;

namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

/// <summary>Writes small SketchUp files for tests with the SketchUp API: edges, hidden edges and moved groups, millimetres.</summary>
internal sealed class TestSkpFile
{
    private const double InchesPerMillimetre = 1 / 25.4;
    private readonly List<(Point Start, Point End, double Z, bool IsHidden)> _edges = [];
    private readonly List<(TestSkpFile Content, Vector Offset, double Z)> _groups = [];

    public TestSkpFile Edge(double x1, double y1, double x2, double y2, double z = 0) => Add(new(x1, y1), new(x2, y2), z, isHidden: false);

    public TestSkpFile HiddenEdge(double x1, double y1, double x2, double y2) => Add(new(x1, y1), new(x2, y2), 0, isHidden: true);

    /// <summary>The edges of a rectangle from (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public TestSkpFile Rectangle(double x, double y, double width, double height) =>
        Edge(x, y, x + width, y).Edge(x + width, y, x + width, y + height).Edge(x + width, y + height, x, y + height).Edge(x, y + height, x, y);

    /// <summary>A group with the edges of <paramref name="content"/>, moved by (<paramref name="dx"/>, <paramref name="dy"/>, <paramref name="dz"/>).</summary>
    public TestSkpFile Group(TestSkpFile content, double dx, double dy, double dz = 0)
    {
        _groups.Add((content, new Vector(dx, dy), dz));
        return this;
    }

    /// <summary>Saves the file in a new temporary folder; uses <see cref="TestSketchUp.Session"/>.</summary>
    public string Save(string name)
    {
        _ = TestSketchUp.Session;
        var folder = Directory.CreateTempSubdirectory("skp-tests-").FullName;
        var path = Path.Combine(folder, $"{name}.skp");
        Ok(SUModelCreate(out var model));
        try
        {
            Ok(SUModelGetEntities(model, out var entities));
            AddTo(entities);
            Ok(SUModelSaveToFile(model, path));
        }
        finally
        {
            SUModelRelease(ref model);
        }
        return path;
    }

    private TestSkpFile Add(Point start, Point end, double z, bool isHidden)
    {
        _edges.Add((start, end, z, isHidden));
        return this;
    }

    private void AddTo(nint entities)
    {
        foreach (var (start, end, z, isHidden) in _edges)
        {
            Ok(SUEdgeCreate(out var edge, Inches(start, z), Inches(end, z)));
            Ok(SUEntitiesAddEdges(entities, 1, [edge]));
            if (isHidden) Ok(SUDrawingElementSetHidden(SUEdgeToDrawingElement(edge), true));
        }
        foreach (var (content, offset, z) in _groups)
        {
            Ok(SUGroupCreate(out var group));
            Ok(SUEntitiesAddGroup(entities, group));
            var transform = new SUTransformation();
            ReadOnlySpan<double> moved = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, offset.X * InchesPerMillimetre, offset.Y * InchesPerMillimetre, z * InchesPerMillimetre, 1];
            moved.CopyTo(transform.Values);
            Ok(SUGroupSetTransform(group, transform));
            Ok(SUGroupGetEntities(group, out var groupEntities));
            content.AddTo(groupEntities);
        }
    }

    private static SUPoint3D Inches(Point point, double z) => new(point.X * InchesPerMillimetre, point.Y * InchesPerMillimetre, z * InchesPerMillimetre);

    private static void Ok(SUResult result)
    {
        if (result != SUResult.None) throw new InvalidOperationException($"The SketchUp API failed: {result}.");
    }
}
