using System.Globalization;

namespace Tellurian.Trains.Drawing.Import.Tests;

/// <summary>Writes small DXF files for tests, as group codes and values on lines of their own.</summary>
internal static class TestDxf
{
    /// <summary>A file with <paramref name="entities"/>, and the units given by their DXF code when there is one.</summary>
    public static string Entities(params string[] entities) => File(units: null, "", entities);

    /// <summary>A file with the units of DXF code <paramref name="units"/>, the <paramref name="blocks"/> and the <paramref name="entities"/>.</summary>
    public static string File(int? units, string blocks, params string[] entities)
    {
        var header = units is { } code ? Groups((9, "$INSUNITS"), (70, code)) : "";
        return string.Concat(
            Groups((0, "SECTION"), (2, "HEADER")), header, Groups((0, "ENDSEC")),
            Groups((0, "SECTION"), (2, "BLOCKS")), blocks, Groups((0, "ENDSEC")),
            Groups((0, "SECTION"), (2, "ENTITIES")), string.Concat(entities), Groups((0, "ENDSEC")),
            Groups((0, "EOF")));
    }

    public static string Line(double x1, double y1, double x2, double y2) =>
        Groups((0, "LINE"), (8, "0"), (10, x1), (20, y1), (11, x2), (21, y2));

    /// <summary>A lightweight polyline through the points, with the bulge of each stretch from a point to the next.</summary>
    public static string Polyline(bool isClosed, params (double X, double Y, double Bulge)[] points) =>
        Groups([(0, "LWPOLYLINE"), (8, "0"), (90, points.Length), (70, isClosed ? 1 : 0), .. points.SelectMany(p => new (int, object)[] { (10, p.X), (20, p.Y), (42, p.Bulge) })]);

    public static string Circle(double x, double y, double radius) =>
        Groups((0, "CIRCLE"), (8, "0"), (10, x), (20, y), (40, radius));

    public static string Text(string text) => Groups((0, "TEXT"), (8, "0"), (10, 0), (20, 0), (40, 10), (1, text));

    /// <summary>A line in paper space, which isn't part of the model.</summary>
    public static string PaperSpaceLine(double x1, double y1, double x2, double y2) =>
        Groups((0, "LINE"), (8, "0"), (67, 1), (10, x1), (20, y1), (11, x2), (21, y2));

    public static string Block(string name, double baseX, double baseY, params string[] entities) =>
        string.Concat(Groups((0, "BLOCK"), (8, "0"), (2, name), (70, 0), (10, baseX), (20, baseY)), string.Concat(entities), Groups((0, "ENDBLK")));

    public static string Insert(string name, double x, double y, double scale, double rotation) =>
        Groups((0, "INSERT"), (8, "0"), (2, name), (10, x), (20, y), (41, scale), (42, scale), (50, rotation));

    private static string Groups(params (int Code, object Value)[] groups) =>
        string.Concat(groups.Select(g => string.Create(CultureInfo.InvariantCulture, $"{g.Code,3}\r\n{g.Value}\r\n")));
}
