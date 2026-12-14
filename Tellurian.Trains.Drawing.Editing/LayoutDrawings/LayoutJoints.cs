using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>Two module ends joined in a layout drawing.</summary>
/// <param name="First">One of the ends.</param>
/// <param name="Second">The other.</param>
/// <param name="IsClosing">It closes a loop or a rejoining line (HP-20): the modules stand where the other joints put them, and the gap here is measured.</param>
public sealed record LayoutJoint(ExitReference First, ExitReference Second, bool IsClosing = false)
{
    /// <summary>Whether <paramref name="exit"/> is one of the ends.</summary>
    public bool Has(ExitReference exit) => First == exit || Second == exit;

    /// <summary>Whether an end of the module <paramref name="moduleId"/> is joined here.</summary>
    public bool Has(int moduleId) => First.ModuleId == moduleId || Second.ModuleId == moduleId;

    /// <summary>The end joined to <paramref name="exit"/>.</summary>
    public ExitReference Other(ExitReference exit) => First == exit ? Second : First;
}

/// <summary>The modules of a line in order, as the user wants them.</summary>
public sealed record LineOrder(IReadOnlyList<int> ModuleIds, bool IsBranch)
{
    /// <summary>The order of the lines of <paramref name="layout"/>.</summary>
    public static IReadOnlyList<LineOrder> Of(LayoutDrawingContent layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return [.. layout.Lines.Select(l => new LineOrder([.. l.Entries.Select(e => e.ModuleId)], l.IsBranch))];
    }
}

/// <summary>
/// The modules of a layout drawing as ends joined to each other, which is how they are edited, and back to the ordered lines
/// they are stored as. In a line a module is entered by its first left or first right end only, and is in one line only;
/// which lines that gives, which one is the main line and which are branches, is worked out here from the joints alone.
/// </summary>
public sealed class LayoutJoints
{
    private readonly List<LayoutJoint> _joints = [];
    private readonly List<int> _members = [];
    private readonly List<ExitReference> _missing = [];
    private readonly Dictionary<int, PlacedModule> _modules;

    private readonly Func<Guid, EndProfile?> _endProfiles;
    private readonly Dictionary<ExitReference, Pose?> _poses = [];

    private LayoutJoints(LayoutDrawingContent layout)
    {
        _modules = layout.Modules.DistinctBy(m => m.Id).ToDictionary(m => m.Id);
        _endProfiles = layout.FindEndProfile;
    }

    /// <summary>The joints of <paramref name="layout"/>'s lines; those that name modules or ends that don't exist are left out.</summary>
    public static LayoutJoints Of(LayoutDrawingContent layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var joints = new LayoutJoints(layout);
        foreach (var entry in layout.Lines.SelectMany(l => l.Entries))
            if (joints._modules.ContainsKey(entry.ModuleId) && !joints._members.Contains(entry.ModuleId)) joints._members.Add(entry.ModuleId);
        foreach (var line in layout.Lines.Where(l => l.Entries.Count > 0))
        {
            var entries = line.Entries;
            if (line.StartAt is { } start) joints.Take(start, ExitReference.To(entries[0].ModuleId, entries[0].Entry));
            for (var i = 1; i < entries.Count; i++) joints.Take(ExitReference.To(entries[i - 1].ModuleId, entries[i - 1].Exit), ExitReference.To(entries[i].ModuleId, entries[i].Entry));
            if (line.EndAt is { } end) joints.Take(ExitReference.To(entries[^1].ModuleId, entries[^1].Exit), end, isClosing: true);
        }
        return joints;
    }

    private void Take(ExitReference first, ExitReference second, bool isClosing = false)
    {
        if (Add(first, second, isClosing)) return;
        _missing.AddRange(new[] { first, second }.Where(e => _modules.ContainsKey(e.ModuleId) && !Exits(e.ModuleId).Contains(e)));
    }

    /// <summary>The ends that lines are joined by but that the drawings of their modules don't have, e.g. since they were changed.</summary>
    public IReadOnlyList<ExitReference> MissingExits => _missing;

    /// <summary>The modules that are placed, in the order of the lines.</summary>
    public IReadOnlyList<int> Members => _members;

    /// <summary>Every joint once.</summary>
    public IReadOnlyList<LayoutJoint> All => _joints;

    /// <summary>The joint of <paramref name="exit"/>; null when it is free.</summary>
    public LayoutJoint? At(ExitReference exit) => _joints.FirstOrDefault(j => j.Has(exit));

    /// <summary>The joints of the module <paramref name="moduleId"/>.</summary>
    public IReadOnlyList<LayoutJoint> Of(int moduleId) => [.. _joints.Where(j => j.Has(moduleId))];

    /// <summary>The ends of the module <paramref name="moduleId"/> that its drawing has.</summary>
    public IReadOnlyList<ExitReference> Exits(int moduleId) =>
        _modules.TryGetValue(moduleId, out var module) ? [.. module.Module.Drawing.Exits.Select(e => ExitPlace.Of(module.Module.Drawing, e)).OfType<ExitPlace>().Distinct().Select(p => ExitReference.To(moduleId, p))] : [];

    /// <summary>The ends of the module <paramref name="moduleId"/> that nothing is joined to.</summary>
    public IReadOnlyList<ExitReference> FreeExits(int moduleId) => [.. Exits(moduleId).Where(e => At(e) is null)];

    /// <summary>Places the module <paramref name="moduleId"/>, joined to nothing yet.</summary>
    public void AddModule(int moduleId)
    {
        if (!_members.Contains(moduleId)) _members.Add(moduleId);
    }

    /// <summary>Joins two ends; false, and nothing done, when one of them doesn't exist or is joined already.</summary>
    public bool Add(ExitReference first, ExitReference second, bool isClosing = false)
    {
        if (first == second || !Exits(first.ModuleId).Contains(first) || !Exits(second.ModuleId).Contains(second) || At(first) is not null || At(second) is not null) return false;
        _joints.Add(new(first, second, isClosing));
        return true;
    }

    /// <summary>Takes away a joint.</summary>
    public void Remove(LayoutJoint joint) => _joints.Remove(joint);

    /// <summary>Takes away the module <paramref name="moduleId"/> and its joints.</summary>
    public void RemoveModule(int moduleId)
    {
        _members.Remove(moduleId);
        _joints.RemoveAll(j => j.Has(moduleId));
    }

    /// <summary>
    /// The modules joined to each other, directly or through others, as groups in the order of their first module; a module
    /// joined to nothing is a group of its own.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<int>> Groups()
    {
        var groups = new List<IReadOnlyList<int>>();
        var seen = new HashSet<int>();
        foreach (var member in _members)
        {
            if (!seen.Add(member)) continue;
            var group = new List<int> { member };
            for (var i = 0; i < group.Count; i++)
                foreach (var joint in _joints)
                    foreach (var (from, to) in new[] { (joint.First, joint.Second), (joint.Second, joint.First) })
                        if (from.ModuleId == group[i] && seen.Add(to.ModuleId)) group.Add(to.ModuleId);
            groups.Add([.. group.OrderBy(_members.IndexOf)]);
        }
        return groups;
    }

    /// <summary>
    /// Where the modules of the group of <paramref name="fixedModule"/> stand when it stands at <paramref name="placement"/>:
    /// each end against the one it is joined to, closing joints aside.
    /// </summary>
    public IReadOnlyDictionary<int, Transform> Placements(int fixedModule, Transform placement)
    {
        var placed = new Dictionary<int, Transform> { [fixedModule] = placement };
        var queue = new Queue<int>([fixedModule]);
        while (queue.TryDequeue(out var moduleId))
            foreach (var exit in Exits(moduleId))
            {
                if (At(exit) is not { IsClosing: false } joint || joint.Other(exit) is var other && placed.ContainsKey(other.ModuleId)) continue;
                if (PoseOf(exit) is not { } from || PoseOf(other) is not { } to) continue;
                placed[other.ModuleId] = Join.PlacementFor(placed[moduleId].Apply(from), to);
                queue.Enqueue(other.ModuleId);
            }
        return placed;
    }

    /// <summary>Where a module is joined at an end, in its drawing: at the middle of its tracks (<see cref="ModuleGeometry.JoinPose"/>).</summary>
    public Pose? PoseOf(ExitReference exit)
    {
        if (_poses.TryGetValue(exit, out var known)) return known;
        return _poses[exit] = _modules.TryGetValue(exit.ModuleId, out var module) && exit.Place.In(module.Module.Drawing) is { } end
            ? ModuleGeometry.JoinPose(module.Module.Drawing, end, _endProfiles) : null;
    }

    /// <summary>
    /// Makes the lines of <paramref name="layout"/> these joints: for each group a main line, and branches from it. The lines stay as
    /// the user has ordered them: modules stay in the main line, in the same order and direction, and a line goes on through a
    /// module by its first left and right ends, so that what is joined to a third end is a branch, however long. A line keeps its
    /// id and name when it keeps modules, and a module its leg adjustment and note.
    /// </summary>
    /// <param name="layout">The layout to write to.</param>
    /// <param name="wanted">The order the modules are wanted in; null for that of the lines that <paramref name="layout"/> has.</param>
    /// <returns>False, and nothing changed, when the joints can't be stored as lines: an end that isn't the module's first left or right one is joined to another such end.</returns>
    public bool TryWriteTo(LayoutDrawingContent layout, IReadOnlyList<LineOrder>? wanted = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        Reclassify();
        var entries = layout.Lines.SelectMany(l => l.Entries).GroupBy(e => e.ModuleId).ToDictionary(g => g.Key, g => g.First());
        wanted ??= LineOrder.Of(layout);
        var lines = new List<List<LineEntry>>();
        var starts = new List<ExitReference?>();
        var ends = new List<ExitReference?>();
        foreach (var group in Groups())
        {
            if (Rooted(wanted, entries, group) is not { } tree) return false;
            Write(tree, tree.Root, null, lines, starts, ends);
        }
        var former = layout.Lines.ToList();
        var written = new List<Line>();
        var nextId = former.Select(l => l.Id).DefaultIfEmpty(0).Max() + 1;
        for (var i = 0; i < lines.Count; i++)
        {
            var modules = lines[i].Select(e => e.ModuleId).ToHashSet();
            var same = former.OrderByDescending(l => l.Entries.Count(e => modules.Contains(e.ModuleId))).ThenByDescending(l => l.IsBranch == (starts[i] is not null)).FirstOrDefault(l => l.Entries.Any(e => modules.Contains(e.ModuleId)));
            if (same is not null) former.Remove(same);
            var line = same?.Copy() ?? new Line { Id = nextId++ };
            line.StartAt = starts[i];
            line.EndAt = ends[i];
            line.Entries = [.. lines[i].Select(entry => entries.TryGetValue(entry.ModuleId, out var before) ? before.With(e => { e.IsTurned = entry.IsTurned; e.ContinuesFrom = entry.ContinuesFrom; }) : entry)];
            written.Add(line);
        }
        layout.Lines = written;
        return true;
    }

    private static bool IsEntry(ExitReference exit) => exit.Number == 1 && exit.Side is ExitSide.Left or ExitSide.Right;

    /// <summary>
    /// Lets as few joints as needed close loops: one that closes nothing any more, since another was taken away, joins exactly
    /// again, and one that makes a loop closes it.
    /// </summary>
    private void Reclassify()
    {
        var group = _members.ToDictionary(m => m, m => m);
        int Find(int module) => group[module] == module ? module : group[module] = Find(group[module]);
        var ordered = _joints.OrderBy(j => j.IsClosing).ToList();
        _joints.Clear();
        foreach (var joint in ordered)
        {
            var (a, b) = (Find(joint.First.ModuleId), Find(joint.Second.ModuleId));
            _joints.Add(joint with { IsClosing = a == b });
            group[a] = b;
        }
    }

    /// <summary>A group seen from the first module of its main line: what is joined to what, outwards, the closing joints where their lines end, and how the modules were in their lines before.</summary>
    private sealed record Tree(int Root, Dictionary<int, List<(ExitReference From, ExitReference To)>> Children, Dictionary<int, (ExitReference From, ExitReference To)> Closings, IReadOnlyDictionary<int, LineEntry> Former);

    /// <summary>The group with the main line that is most like the wanted one; null when it can't be stored as lines.</summary>
    private Tree? Rooted(IReadOnlyList<LineOrder> wanted, IReadOnlyDictionary<int, LineEntry> former, IReadOnlyList<int> group)
    {
        // A branch that isn't joined to its line any more becomes a main line.
        var lines = wanted.Where(w => !w.IsBranch && w.ModuleIds.Any(group.Contains)).ToList();
        if (lines.Count == 0) lines = [.. wanted.Where(w => w.ModuleIds.Any(group.Contains))];
        var places = new Dictionary<int, (int Line, int Index)>();
        for (var line = 0; line < lines.Count; line++)
            for (var i = 0; i < lines[line].ModuleIds.Count; i++) places.TryAdd(lines[line].ModuleIds[i], (line, i));
        return group.Select(root => Seen(root, former)).OfType<Tree>()
            .Select(tree =>
            {
                var main = Walk(tree, tree.Root, null).Entries;
                var ordered = main.Where(e => places.ContainsKey(e.ModuleId)).Select(e => places[e.ModuleId]).ToList();
                return (Tree: tree, Main: main, Kept: ordered.Count,
                    InOrder: ordered.Zip(ordered.Skip(1)).Count(p => p.First.Line == p.Second.Line && p.First.Index < p.Second.Index),
                    SameWay: main.Count(e => former.TryGetValue(e.ModuleId, out var before) && before.IsTurned == e.IsTurned));
            })
            .OrderByDescending(t => t.Kept).ThenByDescending(t => t.InOrder).ThenByDescending(t => t.SameWay).ThenByDescending(t => t.Main.Count)
            .Select(t => t.Tree).FirstOrDefault();
    }

    private Tree? Seen(int root, IReadOnlyDictionary<int, LineEntry> former)
    {
        var children = new Dictionary<int, List<(ExitReference From, ExitReference To)>> { [root] = [] };
        var order = new List<int> { root };
        for (var i = 0; i < order.Count; i++)
            foreach (var exit in Exits(order[i]))
            {
                if (At(exit) is not { IsClosing: false } joint || joint.Other(exit) is var other && children.ContainsKey(other.ModuleId)) continue;
                if (!IsEntry(other)) return null;
                children[order[i]].Add((exit, other));
                children[other.ModuleId] = [];
                order.Add(other.ModuleId);
            }
        var closings = new Dictionary<int, (ExitReference, ExitReference)>();
        foreach (var joint in _joints.Where(j => j.IsClosing && children.ContainsKey(j.First.ModuleId)))
        {
            // A line ends at the closing joint, so rather where nothing follows.
            var ends = new[] { (From: joint.First, To: joint.Second), (From: joint.Second, To: joint.First) }.OrderBy(e => children[e.From.ModuleId].Count);
            if (!ends.Any(e => closings.TryAdd(e.From.ModuleId, e))) return null;
        }
        return new(root, children, closings, former);
    }

    /// <summary>Writes the line that starts with <paramref name="first"/>, and then the branches from it.</summary>
    private static void Write(Tree tree, int first, (ExitReference From, ExitReference To)? start, List<List<LineEntry>> lines, List<ExitReference?> starts, List<ExitReference?> ends)
    {
        var (entries, end, branches) = Walk(tree, first, start?.To);
        lines.Add(entries);
        starts.Add(start?.From);
        ends.Add(end);
        foreach (var branch in branches) Write(tree, branch.To.ModuleId, branch, lines, starts, ends);
    }

    /// <summary>The line that starts with <paramref name="first"/>, entered by <paramref name="entry"/>: its modules, the end it closes at, and the branches from it.</summary>
    private static (List<LineEntry> Entries, ExitReference? End, List<(ExitReference From, ExitReference To)> Branches) Walk(Tree tree, int first, ExitReference? entry)
    {
        var line = new List<LineEntry>();
        var branches = new List<(ExitReference From, ExitReference To)>();
        for (var module = first; ;)
        {
            var children = tree.Children[module];
            if (tree.Closings.TryGetValue(module, out var closing))
            {
                branches.AddRange(children);
                line.Add(Entry(module, entry, closing.From));
                return (line, closing.To, branches);
            }
            var next = Next(tree, module);
            branches.AddRange(children.Where(c => c != next));
            line.Add(Entry(module, entry, next?.From));
            if (next is not { } on) return (line, null, branches);
            module = on.To.ModuleId;
            entry = on.To;
        }
    }

    /// <summary>Where a line goes on from a module: by the end it did before, or else by its first left or right one; null when nothing is joined there, as any other end is for a branch.</summary>
    private static (ExitReference From, ExitReference To)? Next(Tree tree, int module)
    {
        var before = tree.Former.GetValueOrDefault(module)?.Exit;
        return tree.Children[module].Where(c => c.From.Place == before || IsEntry(c.From)).OrderByDescending(c => c.From.Place == before)
            .Cast<(ExitReference From, ExitReference To)?>().FirstOrDefault();
    }

    private static LineEntry Entry(int moduleId, ExitReference? entry, ExitReference? exit)
    {
        var isTurned = entry is not null ? entry.Side == ExitSide.Right : exit?.Place == ExitPlace.Left;
        var usual = isTurned ? ExitPlace.Left : ExitPlace.Right;
        return new() { ModuleId = moduleId, IsTurned = isTurned, ContinuesFrom = exit is null || exit.Place == usual ? null : exit.Place };
    }
}
