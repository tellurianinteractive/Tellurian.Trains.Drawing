namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>Modules that follow each other in a line, which can be moved and turned around as one piece (HP-6).</summary>
/// <param name="Line">Their line.</param>
/// <param name="Index">The number of the first one in the line, from 0.</param>
/// <param name="ModuleIds">The modules, in the order of the line.</param>
public sealed record ModuleSequence(Line Line, int Index, IReadOnlyList<int> ModuleIds)
{
    /// <summary>The number in the line of what comes after the last one.</summary>
    public int End => Index + ModuleIds.Count;

    /// <summary>The end that the line comes in to the first one by.</summary>
    public ExitReference Entrance => ExitReference.To(ModuleIds[0], Line.Entries[Index].Entry);

    /// <summary>The end that the line goes on from the last one by.</summary>
    public ExitReference Exit => ExitReference.To(ModuleIds[^1], Line.Entries[End - 1].Exit);

    /// <summary>The modules <paramref name="moduleIds"/>, given in any order, as a sequence; null when they don't follow each other in one line.</summary>
    public static ModuleSequence? Of(LayoutDrawingContent layout, IReadOnlyCollection<int> moduleIds)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(moduleIds);
        var wanted = moduleIds.ToHashSet();
        if (wanted.Count == 0 || layout.LineOf(wanted.First()) is not { } line) return null;
        var index = line.Entries.FindIndex(e => wanted.Contains(e.ModuleId));
        List<int> found = [.. line.Entries.Skip(index).TakeWhile(e => wanted.Contains(e.ModuleId)).Select(e => e.ModuleId)];
        return found.Count == wanted.Count ? new(line, index, found) : null;
    }
}
