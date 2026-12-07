using Tellurian.Trains.Drawing.Import.Dxf;
using Tellurian.Trains.Drawing.Import.Skp.Native;
using static Tellurian.Trains.Drawing.Import.Skp.Native.SketchUpApi;

namespace Tellurian.Trains.Drawing.Import.Skp;

/// <summary>
/// Reads the edges of a SketchUp model seen from above, as the lines of a <see cref="CadDrawing"/> in millimetres: those
/// of the model and, placed where they are, of its groups and components, at any depth. Hidden edges, soft edges (of
/// curved surfaces) and what is hidden or on a hidden tag (layer) are left out; text and dimensions aren't edges. Heights
/// are dropped, so in a 3D model the edges below the top are seen too.
/// </summary>
internal static class SkpReader
{
    private const double MillimetresPerInch = 25.4;
    private static bool? _hasLoadWithStatus;

    /// <summary>The drawing in the file at <paramref name="path"/>; call within a <see cref="SketchUpSession"/>.</summary>
    /// <exception cref="InvalidDataException">The file can't be read as a SketchUp model.</exception>
    public static SkpDrawing Read(string path)
    {
        var (model, isMoreRecent) = Open(path);
        try
        {
            Check(SUModelGetVersion(model, out var major, out var minor, out var build), "the file's version");
            Check(SUModelGetEntities(model, out var entities), "the model");
            var collector = new Collector();
            collector.Add(entities, Transform3D.Identity);
            return new SkpDrawing
            {
                Drawing = new CadDrawing { Lines = collector.Lines, HasUnits = true, Version = $"SketchUp {major}.{minor}.{build}" },
                Depth = collector.Lines.Count == 0 ? 0 : collector.MaxZ - collector.MinZ,
                IsMoreRecentThanApi = isMoreRecent,
            };
        }
        finally
        {
            SUModelRelease(ref model);
        }
    }

    private static (nint Model, bool IsMoreRecent) Open(string path)
    {
        if (_hasLoadWithStatus is not false)
        {
            try
            {
                var result = SUModelCreateFromFileWithStatus(out var model, path, out var status);
                _hasLoadWithStatus = true;
                Check(result, "The file");
                return (model, status == SUModelLoadStatus.SuccessMoreRecent);
            }
            catch (EntryPointNotFoundException)
            {
                _hasLoadWithStatus = false;
            }
        }
        Check(SUModelCreateFromFile(out var older, path), "The file");
        return (older, false);
    }

    private static void Check(SUResult result, string what)
    {
        if (result == SUResult.None) return;
        throw new InvalidDataException(result switch
        {
            SUResult.ModelVersion => $"{what} is from a later version of SketchUp than the SketchUp API used ({SketchUpLibrary.Loaded}); use a later one.",
            SUResult.Serialization or SUResult.ModelInvalid => $"{what} isn't a SketchUp model, or is damaged.",
            SUResult.InvalidInput or SUResult.NullPointerInput => $"{what} can't be opened.",
            _ => $"The SketchUp API couldn't read {what}: {result}.",
        });
    }

    /// <summary>Whether the element is shown: not hidden and not on a hidden tag.</summary>
    private static bool IsShown(nint element)
    {
        if (SUDrawingElementGetHidden(element, out var hidden) == SUResult.None && hidden) return false;
        return SUDrawingElementGetLayer(element, out var layer) != SUResult.None || layer == 0
            || SULayerGetVisibility(layer, out var visible) != SUResult.None || visible;
    }

    private static nint[] Items(Func<nuint> count, Func<nint[], nuint> get)
    {
        var length = count();
        if (length == 0) return [];
        var items = new nint[(int)length];
        var got = get(items);
        return got == length ? items : items[..(int)got];
    }

    private sealed class Collector
    {
        public List<CadLine> Lines { get; } = [];
        public double MinZ { get; private set; } = double.MaxValue;
        public double MaxZ { get; private set; } = double.MinValue;

        public void Add(nint entities, Transform3D placement)
        {
            foreach (var edge in Items(
                () => SUEntitiesGetNumEdges(entities, false, out var n) == SUResult.None ? n : 0,
                items => SUEntitiesGetEdges(entities, false, (nuint)items.Length, items, out var n) == SUResult.None ? n : 0))
            {
                if (!IsShown(SUEdgeToDrawingElement(edge))) continue;
                if (SUEdgeGetSoft(edge, out var soft) == SUResult.None && soft) continue;
                if (Position(edge, start: true, placement) is not { } start || Position(edge, start: false, placement) is not { } end) continue;
                Lines.Add(new CadLine(start, end, ""));
            }
            foreach (var group in Items(
                () => SUEntitiesGetNumGroups(entities, out var n) == SUResult.None ? n : 0,
                items => SUEntitiesGetGroups(entities, (nuint)items.Length, items, out var n) == SUResult.None ? n : 0))
            {
                if (!IsShown(SUGroupToDrawingElement(group))) continue;
                if (SUGroupGetTransform(group, out var transform) != SUResult.None || SUGroupGetEntities(group, out var content) != SUResult.None) continue;
                Add(content, placement.Then(Transform3D.From(transform)));
            }
            foreach (var instance in Items(
                () => SUEntitiesGetNumInstances(entities, out var n) == SUResult.None ? n : 0,
                items => SUEntitiesGetInstances(entities, (nuint)items.Length, items, out var n) == SUResult.None ? n : 0))
            {
                if (!IsShown(SUComponentInstanceToDrawingElement(instance))) continue;
                if (SUComponentInstanceGetTransform(instance, out var transform) != SUResult.None
                    || SUComponentInstanceGetDefinition(instance, out var definition) != SUResult.None
                    || SUComponentDefinitionGetEntities(definition, out var content) != SUResult.None) continue;
                Add(content, placement.Then(Transform3D.From(transform)));
            }
        }

        private Point? Position(nint edge, bool start, Transform3D placement)
        {
            var result = start ? SUEdgeGetStartVertex(edge, out var vertex) : SUEdgeGetEndVertex(edge, out vertex);
            if (result != SUResult.None || SUVertexGetPosition(vertex, out var p) != SUResult.None) return null;
            var (x, y, z) = placement.Apply(p.X, p.Y, p.Z);
            z *= MillimetresPerInch;
            MinZ = Math.Min(MinZ, z);
            MaxZ = Math.Max(MaxZ, z);
            return new Point(x * MillimetresPerInch, y * MillimetresPerInch);
        }
    }
}
