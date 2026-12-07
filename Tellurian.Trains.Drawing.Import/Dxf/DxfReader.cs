using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Tellurian.Trains.Drawing.Import.Dxf;

/// <summary>
/// Reads the lines of an ASCII DXF file in plan: lines, polylines, arcs and circles, also inside inserted blocks, as
/// straight lines in millimetres. Text, dimensions, hatches, 3D faces and meshes are left out, and so is paper space.
/// Arcs are drawn with straight lines within <see cref="ImportTolerances.ArcChord"/>; the drawing's
/// <see cref="CadDrawing.Shapes"/> keep them as arcs.
/// </summary>
internal static class DxfReader
{
    private const string BinarySentinel = "AutoCAD Binary DXF";
    private const int MaxBlockDepth = 16;

    private static readonly Dictionary<int, double> MillimetresPerUnit = new()
    {
        [1] = 25.4,   // inches
        [2] = 304.8,  // feet
        [4] = 1,      // millimetres
        [5] = 10,     // centimetres
        [6] = 1000,   // metres
        [14] = 100,   // decimetres
    };

    /// <summary>Reads the drawing in <paramref name="stream"/>.</summary>
    /// <exception cref="InvalidDataException">The file isn't an ASCII DXF file.</exception>
    public static CadDrawing Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new StreamReader(stream, Encoding.Latin1, detectEncodingFromByteOrderMarks: true);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Reads the drawing in the text of a DXF file.</summary>
    /// <exception cref="InvalidDataException">The text isn't an ASCII DXF file.</exception>
    public static CadDrawing Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.StartsWith(BinarySentinel, StringComparison.Ordinal))
            throw new InvalidDataException("A binary DXF file can't be read: save the drawing as an ASCII DXF file.");
        var groups = Groups(text);
        var header = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var blocks = new Dictionary<string, Block>(StringComparer.OrdinalIgnoreCase);
        var entities = new List<Entity>();
        foreach (var (name, content) in Sections(groups))
        {
            switch (name)
            {
                case "HEADER": ReadHeader(content, header); break;
                case "BLOCKS": ReadBlocks(content, blocks); break;
                case "ENTITIES": entities.AddRange(Entities(content)); break;
                default: break;
            }
        }
        if (entities.Count == 0 && blocks.Count == 0 && header.Count == 0)
            throw new InvalidDataException("The file isn't a DXF file: it has no header, blocks or entities.");

        var hasUnits = header.TryGetValue("$INSUNITS", out var units) && int.TryParse(units, CultureInfo.InvariantCulture, out var code) && MillimetresPerUnit.ContainsKey(code);
        var scale = hasUnits ? MillimetresPerUnit[int.Parse(units!, CultureInfo.InvariantCulture)] : 1;
        var output = new Output(blocks);
        foreach (var entity in entities) output.Emit(entity, Placement.Scaled(scale), 0);
        return new CadDrawing
        {
            Lines = output.Lines,
            Shapes = output.Shapes,
            IgnoredEntities = output.Ignored,
            HasUnits = hasUnits,
            Version = header.GetValueOrDefault("$ACADVER"),
        };
    }

    private static List<Group> Groups(string text)
    {
        var lines = text.Split('\n');
        var groups = new List<Group>(lines.Length / 2);
        for (var i = 0; i + 1 < lines.Length; i += 2)
        {
            var codeText = lines[i].Trim();
            if (codeText.Length == 0 && i + 1 == lines.Length - 1) break;
            if (!int.TryParse(codeText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
                throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"The file isn't a DXF file: line {i + 1} has no group code."));
            groups.Add(new Group(code, lines[i + 1].Trim()));
        }
        return groups;
    }

    private static IEnumerable<(string Name, List<Group> Content)> Sections(List<Group> groups)
    {
        for (var i = 0; i < groups.Count; i++)
        {
            if (!groups[i].Is(0, "SECTION") || i + 1 >= groups.Count) continue;
            var name = groups[i + 1].Value.ToUpperInvariant();
            var content = new List<Group>();
            for (i += 2; i < groups.Count && !groups[i].Is(0, "ENDSEC"); i++) content.Add(groups[i]);
            yield return (name, content);
        }
    }

    private static void ReadHeader(List<Group> content, Dictionary<string, string> header)
    {
        for (var i = 0; i + 1 < content.Count; i++)
            if (content[i].Code == 9) header[content[i].Value] = content[i + 1].Value;
    }

    private static void ReadBlocks(List<Group> content, Dictionary<string, Block> blocks)
    {
        Block? current = null;
        foreach (var entity in Entities(content))
        {
            switch (entity.Type)
            {
                case "BLOCK":
                    current = new Block(entity.Text(2) ?? "", entity.Number(10), entity.Number(20), []);
                    break;
                case "ENDBLK":
                    if (current is not null) blocks[current.Name] = current;
                    current = null;
                    break;
                default:
                    current?.Entities.Add(entity);
                    break;
            }
        }
    }

    /// <summary>The entities of a section, each with the vertices that follow a POLYLINE up to its SEQEND.</summary>
    private static List<Entity> Entities(List<Group> content)
    {
        var entities = new List<Entity>();
        Entity? polyline = null;
        for (var i = 0; i < content.Count; i++)
        {
            if (content[i].Code != 0) continue;
            var entity = new Entity(content[i].Value.ToUpperInvariant(), [], []);
            for (var j = i + 1; j < content.Count && content[j].Code != 0; j++) entity.Groups.Add(content[j]);
            switch (entity.Type)
            {
                case "VERTEX" when polyline is not null: polyline.Vertices.Add(entity); break;
                case "SEQEND": polyline = null; break;
                default:
                    entities.Add(entity);
                    polyline = string.Equals(entity.Type, "POLYLINE", StringComparison.Ordinal) ? entity : null;
                    break;
            }
        }
        return entities;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Group(int Code, string Value)
    {
        public bool Is(int code, string value) => Code == code && string.Equals(Value, value, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record Block(string Name, double BaseX, double BaseY, List<Entity> Entities);

    private sealed record Entity(string Type, List<Group> Groups, List<Entity> Vertices)
    {
        public string? Text(int code)
        {
            foreach (var group in Groups)
                if (group.Code == code) return group.Value;
            return null;
        }

        public double Number(int code, double fallback = 0) =>
            Text(code) is { } text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;

        public int Integer(int code) =>
            Text(code) is { } text && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;

        public string Layer => Text(8) ?? "0";

        /// <summary>In paper space, which isn't part of the model.</summary>
        public bool IsInPaperSpace => Integer(67) == 1;

        /// <summary>Drawn upside down in its own coordinate system: its extrusion points down, so X is mirrored.</summary>
        public bool IsMirroredByExtrusion => Number(230, 1) < 0;

        /// <summary>Its extrusion is neither up nor down, so it isn't drawn in plan.</summary>
        public bool IsTilted => Math.Abs(Number(210)) > Tolerance.Length || Math.Abs(Number(220)) > Tolerance.Length;
    }

    /// <summary>Collects the lines of the entities as they are placed.</summary>
    private sealed class Output(Dictionary<string, Block> blocks)
    {
        private const int PolylineClosed = 1;
        private const int Polyline3D = 8;
        private const int PolygonMesh = 16;
        private const int PolyfaceMesh = 64;
        private const int VertexSplineFrame = 16;
        private const int VertexFaceRecord = 128;

        public List<CadLine> Lines { get; } = [];

        public List<CadShape> Shapes { get; } = [];

        public Dictionary<string, int> Ignored { get; } = new(StringComparer.Ordinal);

        public void Emit(Entity entity, Placement placement, int depth)
        {
            if (entity.IsInPaperSpace) return;
            switch (entity.Type)
            {
                case "LINE":
                    Straight(placement.Apply(entity.Number(10), entity.Number(20)), placement.Apply(entity.Number(11), entity.Number(21)), entity.Layer);
                    break;
                case "LWPOLYLINE" when !entity.IsTilted:
                    Polyline(LightweightVertices(entity), (entity.Integer(70) & PolylineClosed) != 0, Mirrored(entity, placement), entity.Layer);
                    break;
                case "POLYLINE":
                    EmitPolyline(entity, placement);
                    break;
                case "ARC" when !entity.IsTilted:
                    Arc(entity, Mirrored(entity, placement), entity.Number(50), entity.Number(51));
                    break;
                case "CIRCLE" when !entity.IsTilted:
                    Arc(entity, Mirrored(entity, placement), 0, 360);
                    break;
                case "INSERT" when !entity.IsTilted:
                    EmitInsert(entity, placement, depth);
                    break;
                default:
                    Ignore(entity.Type);
                    break;
            }
        }

        private void EmitPolyline(Entity entity, Placement placement)
        {
            var flags = entity.Integer(70);
            if ((flags & (PolygonMesh | PolyfaceMesh)) != 0)
            {
                Ignore("POLYLINE mesh");
                return;
            }
            var vertices = entity.Vertices
                .Where(v => (v.Integer(70) & (VertexFaceRecord | VertexSplineFrame)) == 0)
                .Select(v => new Vertex(v.Number(10), v.Number(20), v.Number(42)))
                .ToList();
            // A 3D polyline is in world coordinates; a 2D one in its own, which is mirrored when its extrusion points down.
            var isWorld = (flags & Polyline3D) != 0;
            if (!isWorld && entity.IsTilted)
            {
                Ignore("POLYLINE tilted");
                return;
            }
            Polyline(vertices, (flags & PolylineClosed) != 0, isWorld ? placement : Mirrored(entity, placement), entity.Layer);
        }

        private void EmitInsert(Entity entity, Placement placement, int depth)
        {
            if (depth >= MaxBlockDepth || entity.Text(2) is not { } name || !blocks.TryGetValue(name, out var block))
            {
                Ignore("INSERT unknown block");
                return;
            }
            var outer = Mirrored(entity, placement);
            var (columns, rows) = (Math.Max(1, entity.Integer(70)), Math.Max(1, entity.Integer(71)));
            var (columnSpacing, rowSpacing) = (entity.Number(44), entity.Number(45));
            var rotation = entity.Number(50) * Math.PI / 180;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    // The copies of an array insert are spaced along the insert's rotated axes.
                    var (dx, dy) = (column * columnSpacing, row * rowSpacing);
                    var x = entity.Number(10) + dx * Math.Cos(rotation) - dy * Math.Sin(rotation);
                    var y = entity.Number(20) + dx * Math.Sin(rotation) + dy * Math.Cos(rotation);
                    var inner = outer.Inserted(x, y, entity.Number(41, 1), entity.Number(42, 1), entity.Number(50), block.BaseX, block.BaseY);
                    foreach (var child in block.Entities) Emit(child, inner, depth + 1);
                }
            }
        }

        private static List<Vertex> LightweightVertices(Entity entity)
        {
            var vertices = new List<Vertex>();
            foreach (var group in entity.Groups)
            {
                var value = double.TryParse(group.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : 0;
                switch (group.Code)
                {
                    case 10: vertices.Add(new Vertex(value, 0, 0)); break;
                    case 20 when vertices.Count > 0: vertices[^1] = vertices[^1] with { Y = value }; break;
                    case 42 when vertices.Count > 0: vertices[^1] = vertices[^1] with { Bulge = value }; break;
                    default: break;
                }
            }
            return vertices;
        }

        /// <summary>
        /// The polyline through <paramref name="vertices"/>; a vertex's bulge, the tangent of a quarter of the arc's angle,
        /// makes the stretch to the next vertex an arc, counter-clockwise when positive.
        /// </summary>
        private void Polyline(List<Vertex> vertices, bool isClosed, Placement placement, string layer)
        {
            var count = isClosed ? vertices.Count : vertices.Count - 1;
            for (var i = 0; i < count; i++)
            {
                var (from, to) = (vertices[i], vertices[(i + 1) % vertices.Count]);
                if (Math.Abs(from.Bulge) < Tolerance.Collinear)
                {
                    Straight(placement.Apply(from.X, from.Y), placement.Apply(to.X, to.Y), layer);
                    continue;
                }
                var sweep = 4 * Math.Atan(from.Bulge);
                var (dx, dy) = (to.X - from.X, to.Y - from.Y);
                var chord = Math.Sqrt(dx * dx + dy * dy);
                if (chord < Tolerance.Length) continue;
                var toCentre = chord / 2 / Math.Tan(sweep / 2);
                var (cx, cy) = (from.X + dx / 2 - dy / chord * toCentre, from.Y + dy / 2 + dx / chord * toCentre);
                var radius = Math.Sqrt((from.X - cx) * (from.X - cx) + (from.Y - cy) * (from.Y - cy));
                var start = Math.Atan2(from.Y - cy, from.X - cx);
                ArcPoints(cx, cy, radius, start, sweep, placement, layer);
            }
        }

        private void Arc(Entity entity, Placement placement, double startDegrees, double endDegrees)
        {
            var sweep = endDegrees - startDegrees;
            while (sweep <= 0) sweep += 360;
            ArcPoints(entity.Number(10), entity.Number(20), entity.Number(40), startDegrees * Math.PI / 180, sweep * Math.PI / 180, placement, entity.Layer);
        }

        private void ArcPoints(double cx, double cy, double radius, double start, double sweep, Placement placement, string layer)
        {
            var scale = Math.Sqrt(Math.Abs(placement.A * placement.D - placement.B * placement.C));
            var radiusInMillimetres = radius * scale;
            if (radiusInMillimetres < Tolerance.Length) return;
            var step = 2 * Math.Acos(Math.Max(-1, 1 - ImportTolerances.ArcChord / radiusInMillimetres));
            var count = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / step));
            var first = placement.Apply(cx + radius * Math.Cos(start), cy + radius * Math.Sin(start));
            var previous = first;
            var isArc = placement.IsSimilarity;
            for (var i = 1; i <= count; i++)
            {
                var angle = start + sweep * i / count;
                var next = placement.Apply(cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle));
                if (isArc) Add(previous, next, layer);
                else Straight(previous, next, layer);
                previous = next;
            }
            if (!isArc) return;
            // Mirrored, the arc turns the other way.
            var centre = placement.Apply(cx, cy);
            var sweepDegrees = sweep * 180 / Math.PI * Math.Sign(placement.A * placement.D - placement.B * placement.C);
            if (Math.Abs(sweepDegrees) >= Tolerance.Angle)
                Shapes.Add(new CadShape(new ArcSegment(centre, radiusInMillimetres, (first - centre).Direction, sweepDegrees), layer));
        }

        /// <summary>A straight line, as a line and as a shape.</summary>
        private void Straight(Point start, Point end, string layer)
        {
            Add(start, end, layer);
            if (start.DistanceTo(end) > Tolerance.Length) Shapes.Add(new CadShape(new LineSegment(start, end), layer));
        }

        /// <summary>The placement of an entity in its own coordinate system, mirrored in X when its extrusion points down.</summary>
        private static Placement Mirrored(Entity entity, Placement placement) =>
            entity.IsMirroredByExtrusion ? placement.Inserted(0, 0, -1, 1, 0, 0, 0) : placement;

        private void Add(Point start, Point end, string layer)
        {
            if (start.DistanceTo(end) > Tolerance.Length) Lines.Add(new CadLine(start, end, layer));
        }

        private void Ignore(string type) => Ignored[type] = Ignored.GetValueOrDefault(type) + 1;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Vertex(double X, double Y, double Bulge);
}
