namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>
/// What each module of a layout drawing is joined to on the way to the anchor of its group: the end that it stands against, which
/// the user can choose another one for. The anchor itself is joined to nothing in this sense.
/// </summary>
public sealed class LayoutAttachments
{
    private readonly Dictionary<int, LayoutAttachment> _attachments = [];
    private readonly LayoutJoints _joints;

    private LayoutAttachments(LayoutJoints joints) => _joints = joints;

    /// <summary>The attachments in <paramref name="plan"/>.</summary>
    public static LayoutAttachments Of(LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var joints = LayoutJoints.Of(plan.Layout);
        var attachments = new LayoutAttachments(joints);
        foreach (var anchor in plan.Anchors)
        {
            var seen = new HashSet<int> { anchor.ModuleId };
            var queue = new Queue<int>(seen);
            while (queue.TryDequeue(out var moduleId))
                foreach (var joint in joints.Of(moduleId).Where(j => !j.IsClosing))
                {
                    var own = joint.First.ModuleId == moduleId ? joint.First : joint.Second;
                    var other = joint.Other(own);
                    if (!seen.Add(other.ModuleId)) continue;
                    attachments._attachments[other.ModuleId] = new(own, other);
                    queue.Enqueue(other.ModuleId);
                }
        }
        return attachments;
    }

    /// <summary>What the module <paramref name="moduleId"/> is joined to; null for an anchor.</summary>
    public LayoutAttachment? Find(int moduleId) => _attachments.GetValueOrDefault(moduleId);

    /// <summary>The free ends that the module <paramref name="moduleId"/> can be joined to instead: those of all modules that don't follow it, the ones of the module it is joined to now first.</summary>
    public IReadOnlyList<ExitReference> Targets(int moduleId)
    {
        var now = Find(moduleId)?.To.ModuleId;
        return [.. _joints.Members.Where(m => !Follows(m, moduleId)).OrderByDescending(m => m == now).SelectMany(_joints.FreeExits)];
    }

    /// <summary>Whether a module is, or is joined by way of, <paramref name="other"/>.</summary>
    private bool Follows(int moduleId, int other)
    {
        for (int? at = moduleId; at is int id; at = Find(id)?.To.ModuleId)
            if (id == other) return true;
        return false;
    }
}

/// <summary>A module's joint towards the anchor of its group.</summary>
/// <param name="To">The end it is joined to.</param>
/// <param name="By">Its own end there.</param>
public sealed record LayoutAttachment(ExitReference To, ExitReference By);
