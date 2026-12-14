namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>A module in the order that the modules are joined (HP-3).</summary>
/// <param name="ModuleId">The module.</param>
/// <param name="Depth">0 in a main line, 1 in a branch from it and so on.</param>
/// <param name="Joint">The joint with the module it follows; null for the first of a group.</param>
/// <param name="BranchOf">The end a branch starts from, for the first module of a branch.</param>
/// <param name="ClosesAt">The end that the line is joined to after this module, closing a loop or rejoining a line.</param>
/// <param name="Closing">The joint there.</param>
/// <param name="IsFirst">Whether it is the first of its connected group.</param>
public sealed record LayoutOrderRow(int ModuleId, int Depth, SceneJoint? Joint, ExitReference? BranchOf, ExitReference? ClosesAt, SceneJoint? Closing, bool IsFirst);

/// <summary>The modules of a layout drawing as an ordered list, each branch under the module it starts from.</summary>
public static class LayoutOrder
{
    /// <summary>The rows of all groups, one after the other.</summary>
    public static IReadOnlyList<LayoutOrderRow> Of(LayoutDrawingContent layout, LayoutScene scene)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(scene);
        var rows = new List<LayoutOrderRow>();
        var written = new HashSet<int>();
        foreach (var line in layout.MainLines) Add(line, 0);
        return rows;

        void Add(Line line, int depth)
        {
            if (!written.Add(line.Id)) return;
            for (var i = 0; i < line.Entries.Count; i++)
            {
                var entry = line.Entries[i];
                var joint = i == 0 && line.StartAt is null ? null : scene.FindJoint(ExitReference.To(entry.ModuleId, entry.Entry));
                var closesAt = i == line.Entries.Count - 1 ? line.EndAt : null;
                rows.Add(new(entry.ModuleId, depth, joint, i == 0 ? line.StartAt : null, closesAt, scene.FindJoint(closesAt), i == 0 && line.StartAt is null));
                foreach (var branch in layout.Lines.Where(l => l.StartAt?.ModuleId == entry.ModuleId)) Add(branch, depth + 1);
            }
        }
    }
}
