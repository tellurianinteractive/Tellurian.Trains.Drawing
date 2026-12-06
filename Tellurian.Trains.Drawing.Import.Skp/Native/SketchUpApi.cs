using System.Runtime.InteropServices;

// SketchUpLibrary loads the library by its full path; nothing is looked up in the search path.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]

namespace Tellurian.Trains.Drawing.Import.Skp.Native;

/// <summary>
/// The functions of the SketchUp C API (<c>SketchUpAPI.dll</c>) that are used. Its references (<c>SUModelRef</c>,
/// <c>SUEntitiesRef</c>, …) are structs of one pointer, passed as <see cref="nint"/>. Lengths are inches. The library is
/// found by <see cref="SketchUpLibrary"/>. The functions that create and save a model are for tests.
/// </summary>
internal static partial class SketchUpApi
{
    public const string Library = "SketchUpAPI";

    [LibraryImport(Library)]
    public static partial void SUInitialize();

    [LibraryImport(Library)]
    public static partial void SUTerminate();

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial SUResult SUModelCreateFromFile(out nint model, string filePath);

    /// <summary>Like <see cref="SUModelCreateFromFile"/>, but also opens files of later SketchUp versions; since SDK 2021.</summary>
    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial SUResult SUModelCreateFromFileWithStatus(out nint model, string filePath, out SUModelLoadStatus status);

    [LibraryImport(Library)]
    public static partial SUResult SUModelRelease(ref nint model);

    [LibraryImport(Library)]
    public static partial SUResult SUModelGetEntities(nint model, out nint entities);

    [LibraryImport(Library)]
    public static partial SUResult SUModelGetVersion(nint model, out int major, out int minor, out int build);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesGetNumEdges(nint entities, [MarshalAs(UnmanagedType.U1)] bool standaloneOnly, out nuint count);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesGetEdges(nint entities, [MarshalAs(UnmanagedType.U1)] bool standaloneOnly, nuint length, [Out] nint[] edges, out nuint count);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesGetNumGroups(nint entities, out nuint count);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesGetGroups(nint entities, nuint length, [Out] nint[] groups, out nuint count);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesGetNumInstances(nint entities, out nuint count);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesGetInstances(nint entities, nuint length, [Out] nint[] instances, out nuint count);

    [LibraryImport(Library)]
    public static partial SUResult SUGroupGetEntities(nint group, out nint entities);

    [LibraryImport(Library)]
    public static partial SUResult SUGroupGetTransform(nint group, out SUTransformation transform);

    [LibraryImport(Library)]
    public static partial SUResult SUComponentInstanceGetDefinition(nint instance, out nint definition);

    [LibraryImport(Library)]
    public static partial SUResult SUComponentInstanceGetTransform(nint instance, out SUTransformation transform);

    [LibraryImport(Library)]
    public static partial SUResult SUComponentDefinitionGetEntities(nint definition, out nint entities);

    [LibraryImport(Library)]
    public static partial SUResult SUEdgeGetStartVertex(nint edge, out nint vertex);

    [LibraryImport(Library)]
    public static partial SUResult SUEdgeGetEndVertex(nint edge, out nint vertex);

    [LibraryImport(Library)]
    public static partial SUResult SUEdgeGetSoft(nint edge, [MarshalAs(UnmanagedType.U1)] out bool soft);

    [LibraryImport(Library)]
    public static partial SUResult SUVertexGetPosition(nint vertex, out SUPoint3D position);

    [LibraryImport(Library)]
    public static partial nint SUEdgeToDrawingElement(nint edge);

    [LibraryImport(Library)]
    public static partial nint SUGroupToDrawingElement(nint group);

    [LibraryImport(Library)]
    public static partial nint SUComponentInstanceToDrawingElement(nint instance);

    [LibraryImport(Library)]
    public static partial SUResult SUDrawingElementGetHidden(nint element, [MarshalAs(UnmanagedType.U1)] out bool hidden);

    [LibraryImport(Library)]
    public static partial SUResult SUDrawingElementGetLayer(nint element, out nint layer);

    [LibraryImport(Library)]
    public static partial SUResult SULayerGetVisibility(nint layer, [MarshalAs(UnmanagedType.U1)] out bool visible);

    // For tests: making a model and saving it as a file.

    [LibraryImport(Library)]
    public static partial SUResult SUModelCreate(out nint model);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    public static partial SUResult SUModelSaveToFile(nint model, string filePath);

    [LibraryImport(Library)]
    public static partial SUResult SUEdgeCreate(out nint edge, in SUPoint3D start, in SUPoint3D end);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesAddEdges(nint entities, nuint length, nint[] edges);

    [LibraryImport(Library)]
    public static partial SUResult SUGroupCreate(out nint group);

    [LibraryImport(Library)]
    public static partial SUResult SUEntitiesAddGroup(nint entities, nint group);

    [LibraryImport(Library)]
    public static partial SUResult SUGroupSetTransform(nint group, in SUTransformation transform);

    [LibraryImport(Library)]
    public static partial SUResult SUDrawingElementSetHidden(nint element, [MarshalAs(UnmanagedType.U1)] bool hidden);
}
