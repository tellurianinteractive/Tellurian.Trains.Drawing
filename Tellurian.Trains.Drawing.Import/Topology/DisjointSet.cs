namespace Tellurian.Trains.Drawing.Import.Topology;

/// <summary>Groups of whole numbers that are joined one pair at a time (union–find).</summary>
internal sealed class DisjointSet(int count)
{
    private readonly int[] _parent = [.. Enumerable.Range(0, count)];

    /// <summary>The number that stands for the group of <paramref name="item"/>.</summary>
    public int Find(int item)
    {
        while (_parent[item] != item)
        {
            _parent[item] = _parent[_parent[item]];
            item = _parent[item];
        }
        return item;
    }

    /// <summary>Joins the groups of <paramref name="a"/> and <paramref name="b"/>.</summary>
    public void Join(int a, int b) => _parent[Find(a)] = Find(b);
}
