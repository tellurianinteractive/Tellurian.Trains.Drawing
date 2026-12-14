namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>A module in the list of its line (HP-3).</summary>
/// <param name="ModuleId">The module.</param>
/// <param name="Index">Its number in the line, from 0.</param>
/// <param name="Joint">The joint with the module it follows; null for the first of a main line.</param>
public sealed record LayoutListRow(int ModuleId, int Index, SceneJoint? Joint);

/// <summary>The list of the modules of a line, in order.</summary>
/// <param name="Line">The line.</param>
/// <param name="Number">The number of the main line, from 1; that of the main line it belongs to for a branch.</param>
/// <param name="Depth">0 for a main line, 1 for a branch from it and so on.</param>
/// <param name="Rows">Its modules.</param>
/// <param name="Closing">The joint where the line closes a loop or rejoins another one, at <see cref="Line.EndAt"/>.</param>
/// <param name="BranchEnds">The free ends of its modules where a branch can start.</param>
public sealed record LayoutList(Line Line, int Number, int Depth, IReadOnlyList<LayoutListRow> Rows, SceneJoint? Closing, IReadOnlyList<ExitReference> BranchEnds);

/// <summary>The modules of a layout drawing as one ordered list for each line, the lists of branches after that of the line they start from.</summary>
public static class LayoutOrder
{
    /// <summary>The lists of all lines.</summary>
    public static IReadOnlyList<LayoutList> Of(LayoutDrawingContent layout, LayoutScene scene)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(scene);
        var lists = new List<LayoutList>();
        var written = new HashSet<int>();
        var number = 0;
        foreach (var line in layout.MainLines) Add(line, ++number, 0);
        return lists;

        void Add(Line line, int main, int depth)
        {
            if (!written.Add(line.Id)) return;
            lists.Add(new(line, main, depth,
                [.. line.Entries.Select((e, i) => new LayoutListRow(e.ModuleId, i, i == 0 && line.StartAt is null ? null : scene.FindJoint(ExitReference.To(e.ModuleId, e.Entry))))],
                scene.FindJoint(line.EndAt),
                [.. line.Entries.SelectMany(e => scene.Connections.FreeExits(e.ModuleId).Where(x => x.Place != e.Entry && x.Place != e.Exit))]));
            foreach (var entry in line.Entries)
                foreach (var branch in layout.Lines.Where(l => l.StartAt?.ModuleId == entry.ModuleId)) Add(branch, main, depth + 1);
        }
    }
}
