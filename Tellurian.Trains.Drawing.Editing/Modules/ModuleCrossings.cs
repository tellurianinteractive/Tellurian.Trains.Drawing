using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that mark the crossings of tracks drawn as polylines (<see cref="TrackCrossings"/>) as flat crossings or
/// as single or double slips (<see cref="ModuleDrawing.CrossingSlips"/>), e.g. after a module has been imported, where
/// the drawing shows every crossing as two lines. The tracks stay as drawn. A crossing is referred to by its index among
/// the drawing's crossings, which marking doesn't change.
/// </summary>
public static class ModuleCrossings
{
    /// <summary>The slips of <paramref name="crossing"/>; null for a flat crossing.</summary>
    public static CrossingSlips? SlipsOf(ModuleDrawing drawing, TrackCrossing crossing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(crossing);
        return drawing.CrossingSlips.FirstOrDefault(s => s.At.IsCloseTo(crossing.At, ModuleGeometry.CornerTolerance));
    }

    /// <summary>What <paramref name="crossing"/> is.</summary>
    public static CrossingKind KindOf(ModuleDrawing drawing, TrackCrossing crossing) => SlipsOf(drawing, crossing) switch
    {
        null => CrossingKind.Flat,
        { IsDouble: true } => CrossingKind.DoubleSlip,
        _ => CrossingKind.SingleSlip,
    };

    /// <summary>
    /// Makes crossing <paramref name="index"/> a <paramref name="kind"/>. A single slip keeps the side it had, and a new
    /// one starts in the first of the crossing's obtuse angles (<see cref="TrackCrossing.ObtuseAngles"/>).
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetKind(int index, CrossingKind kind) =>
        new EditCommand<ModuleFileContent>("Mark crossing", content =>
        {
            var drawing = content.Module.Drawing;
            if (Crossing(drawing, index) is not { } crossing) return content;
            var toward = SlipsOf(drawing, crossing)?.Toward ?? crossing.ObtuseAngles[0].Degrees;
            CrossingSlips? slips = kind switch
            {
                CrossingKind.Flat => null,
                CrossingKind.SingleSlip => new() { At = crossing.At, Toward = toward },
                CrossingKind.DoubleSlip => new() { At = crossing.At, Toward = toward, IsDouble = true },
            };
            return WithSlips(content, crossing, slips);
        });

    /// <summary>Moves the slip of single slip <paramref name="index"/> to the other obtuse angle; nothing changes for other crossings.</summary>
    public static IEditCommand<ModuleFileContent> OtherSide(int index) =>
        new EditCommand<ModuleFileContent>("Move slip", content =>
        {
            var drawing = content.Module.Drawing;
            if (Crossing(drawing, index) is not { } crossing || SlipsOf(drawing, crossing) is not { IsDouble: false } slips) return content;
            var current = new Angle(slips.Toward);
            var other = crossing.ObtuseAngles.MaxBy(a => Math.Abs((a - current).Signed.Degrees));
            return WithSlips(content, crossing, slips with { Toward = other.Degrees });
        });

    /// <summary>
    /// <paramref name="after"/>, where the drawing changed from <paramref name="before"/>, with each slip following its
    /// crossing: to where its two tracks now cross, the crossing nearest to where it was when they cross more than once,
    /// and on the same side, the obtuse angle nearest to the one it was in. A slip whose tracks no longer cross is taken
    /// away; undo brings it back. A slip that wasn't at a crossing before, as one just marked, stays where it is.
    /// </summary>
    public static ModuleFileContent Follow(ModuleFileContent before, ModuleFileContent after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var (old, drawing) = (before.Module.Drawing, after.Module.Drawing);
        if (drawing.CrossingSlips.Count == 0 || ReferenceEquals(old.TrackElements, drawing.TrackElements)) return after;
        var oldCrossings = TrackCrossings.Of(old);
        var newCrossings = TrackCrossings.Of(drawing);
        var followed = new List<CrossingSlips>();
        var isChanged = false;
        foreach (var slips in drawing.CrossingSlips)
        {
            var was = oldCrossings.FirstOrDefault(c => c.At.IsCloseTo(slips.At, ModuleGeometry.CornerTolerance));
            // A crossing still there stays, also when a track was split there and its part has another id.
            if (was is null || newCrossings.Any(c => c.At.IsCloseTo(slips.At, ModuleGeometry.CornerTolerance)))
            {
                followed.Add(slips);
                continue;
            }
            isChanged = true;
            if (newCrossings.Where(c => IsSamePair(c, was)).MinBy(c => c.At.DistanceTo(slips.At)) is not { } now) continue;
            var toward = new Angle(slips.Toward);
            var side = now.ObtuseAngles.MinBy(a => Math.Abs((a - toward).Signed.Degrees));
            followed.Add(slips with { At = now.At, Toward = side.Degrees });
        }
        if (!isChanged) return after;
        var changed = drawing.With(d => d.CrossingSlips = followed);
        return after with { Module = after.Module.With(m => m.Drawing = changed) };
    }

    private static bool IsSamePair(TrackCrossing a, TrackCrossing b) =>
        (a.FirstTrack == b.FirstTrack && a.SecondTrack == b.SecondTrack) || (a.FirstTrack == b.SecondTrack && a.SecondTrack == b.FirstTrack);

    private static TrackCrossing? Crossing(ModuleDrawing drawing, int index) =>
        TrackCrossings.Of(drawing) is var crossings && index >= 0 && index < crossings.Count ? crossings[index] : null;

    private static ModuleFileContent WithSlips(ModuleFileContent content, TrackCrossing crossing, CrossingSlips? slips)
    {
        var drawing = content.Module.Drawing;
        var others = drawing.CrossingSlips.Where(s => !s.At.IsCloseTo(crossing.At, ModuleGeometry.CornerTolerance));
        var changed = drawing.With(d => d.CrossingSlips = slips is null ? [.. others] : [.. others, slips]);
        return content with { Module = content.Module.With(m => m.Drawing = changed) };
    }
}
