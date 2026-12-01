using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that draw a module's outline as a polygon (spec MD-22): move, insert and delete the corners of its sides,
/// and put an end plate on a straight line of a side. A side runs from one end plate's corner to the next; its corners in
/// between are the ends of its lines, and a corner between two straight lines can be moved, while the ends of an arc stay.
/// A side changed by hand is drawn by hand (<see cref="SideMode.Custom"/>), so the module is no longer redrawn from its
/// template. The sections are cut again from the new outline; a change that a section divider doesn't fit is refused.
/// </summary>
public static class ModuleOutline
{
    /// <summary>The corners of side <paramref name="side"/>: its start, the ends of its lines and arcs, and its end.</summary>
    public static IReadOnlyList<Point> Corners(ModuleDrawing drawing, int side)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (side < 0 || side >= drawing.Sides.Count) return [];
        var path = drawing.Sides[side].Path.ToPath();
        return path.Segments.Count == 0 ? [] : [path.Start, .. path.Segments.Select(s => s.End)];
    }

    /// <summary>
    /// Whether corner <paramref name="corner"/> of side <paramref name="side"/> can be moved or deleted: it is between the
    /// side's ends, which stay at the end plates, and between two straight lines.
    /// </summary>
    public static bool IsMovable(ModuleDrawing drawing, int side, int corner)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (side < 0 || side >= drawing.Sides.Count) return false;
        var steps = drawing.Sides[side].Path.Steps;
        return corner > 0 && corner < steps.Count && steps[corner - 1] is LineStep && steps[corner] is LineStep;
    }

    /// <summary>Whether line <paramref name="line"/> of side <paramref name="side"/> is straight, so a corner or an end plate can be put on it.</summary>
    public static bool IsStraight(ModuleDrawing drawing, int side, int line)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return side >= 0 && side < drawing.Sides.Count && line >= 0 && line < drawing.Sides[side].Path.Steps.Count && drawing.Sides[side].Path.Steps[line] is LineStep;
    }

    /// <summary>Moves corner <paramref name="corner"/> of side <paramref name="side"/> to <paramref name="to"/>.</summary>
    public static IEditCommand<ModuleFileContent> MoveCorner(int side, int corner, Point to) =>
        new EditCommand<ModuleFileContent>("Move outline corner", content => WithCornersMoved(content, [(side, corner, to)]) ?? content);

    /// <summary>Moves the selected corners by <paramref name="offset"/>.</summary>
    public static IEditCommand<ModuleFileContent> Move(IReadOnlyList<ModuleItem> items, Vector offset) =>
        new EditCommand<ModuleFileContent>("Move outline corners", content =>
        {
            var drawing = content.Module.Drawing;
            var moves = items.Where(i => i.Kind == ModuleItemKind.SideCorner && IsMovable(drawing, i.Joint, i.Point))
                .Select(i => (i.Joint, i.Point, Corners(drawing, i.Joint)[i.Point] + offset)).ToList();
            return moves.Count == 0 ? content : WithCornersMoved(content, moves) ?? content;
        });

    /// <summary>Puts a corner in the middle of straight line <paramref name="line"/> of side <paramref name="side"/>.</summary>
    public static IEditCommand<ModuleFileContent> InsertCorner(int side, int line) =>
        new EditCommand<ModuleFileContent>("Add outline corner", content =>
        {
            var drawing = content.Module.Drawing;
            if (!IsStraight(drawing, side, line)) return content;
            var corners = Corners(drawing, side);
            var steps = drawing.Sides[side].Path.Steps.ToList();
            steps.Insert(line, new LineStep(Point.Lerp(corners[line], corners[line + 1], 0.5)));
            return WithSide(content, side, steps) ?? content;
        });

    /// <summary>Deletes the selected corners that can be; the lines on either side of each become one.</summary>
    public static IEditCommand<ModuleFileContent> Delete(IReadOnlyList<ModuleItem> items) =>
        new EditCommand<ModuleFileContent>("Delete outline corners", content =>
        {
            var result = content;
            foreach (var item in items.Where(i => i.Kind == ModuleItemKind.SideCorner).OrderByDescending(i => i.Point))
            {
                if (!IsMovable(result.Module.Drawing, item.Joint, item.Point)) continue;
                var steps = result.Module.Drawing.Sides[item.Joint].Path.Steps.ToList();
                steps.RemoveAt(item.Point - 1);
                result = WithSide(result, item.Joint, steps) ?? result;
            }
            return result;
        });

    /// <summary>
    /// Puts an end plate <paramref name="width"/> mm wide on straight line <paramref name="line"/> of side
    /// <paramref name="side"/>, its middle <paramref name="along"/> mm from the line's start: the side becomes two, with the
    /// plate between them, facing out of the module. The plate has no end profile yet; it gets one in the Ends pane. Zones
    /// attached to the side keep to its first part. Nothing changes when the plate doesn't fit on the line.
    /// </summary>
    public static IEditCommand<ModuleFileContent> AddEndPlate(int side, int line, double along, double width) =>
        new EditCommand<ModuleFileContent>("Add end plate", content =>
        {
            var drawing = content.Module.Drawing;
            if (!IsStraight(drawing, side, line) || width <= 0) return content;
            var corners = Corners(drawing, side);
            var (a, b) = (corners[line], corners[line + 1]);
            var length = a.DistanceTo(b);
            if (along - width / 2 < Tolerance.Length || along + width / 2 > length - Tolerance.Length) return content;
            var direction = (b - a).Normalized;
            var (left, right) = (a + direction * (along - width / 2), a + direction * (along + width / 2));
            // Walking counter-clockwise, the outside is on the right; seen from outside, the plate's left corner comes first.
            var plate = new ModuleEndPlate
            {
                Id = drawing.EndPlates.Select(p => p.Id).DefaultIfEmpty().Max() + 1,
                Pose = new Pose(Point.Lerp(left, right, 0.5), (-direction.LeftNormal).Direction),
                Width = width,
            };
            var old = drawing.Sides[side];
            var steps = old.Path.Steps;
            var first = old.With(s =>
            {
                s.ToPlate = plate.Id;
                s.ToExit = null;
                s.Mode = SideMode.Custom;
                s.Path = new PathDrawing { Start = old.Path.Start, Steps = [.. steps.Take(line), new LineStep(left)] };
            });
            var second = old.With(s =>
            {
                s.FromPlate = plate.Id;
                s.FromExit = null;
                s.Mode = SideMode.Custom;
                s.Path = new PathDrawing { Start = right, Steps = [new LineStep(b), .. steps.Skip(line + 1)] };
            });
            var firstLength = first.Path.ToPath().Length;
            SideAttachment? Moved(SideAttachment? attachment) => attachment switch
            {
                null => null,
                { SideIndex: var i } when i > side => attachment with { SideIndex = i + 1 },
                { SideIndex: var i } when i == side && attachment.From >= firstLength => null,
                { SideIndex: var i } when i == side && attachment.To is { } to && to > firstLength => attachment with { To = firstLength },
                _ => attachment,
            };
            var changed = drawing.With(d =>
            {
                d.EndPlates = [.. d.EndPlates, plate];
                d.Sides = [.. d.Sides.Take(side), first, second, .. d.Sides.Skip(side + 1)];
                d.OperatorSpaces = [.. d.OperatorSpaces.Where(o => o.Attachment is null || Moved(o.Attachment) is not null).Select(o => o with { Attachment = Moved(o.Attachment) })];
                d.PublicSides = [.. d.PublicSides.Select(p => Moved(p.Attachment) is { } moved ? p with { Attachment = moved } : null).OfType<PublicSide>()];
            });
            return WithSectionsCut(content, changed) ?? content;
        });

    /// <summary>The content with the corners moved, each side drawn by hand; null when the new outline can't be used.</summary>
    private static ModuleFileContent? WithCornersMoved(ModuleFileContent content, IReadOnlyList<(int Side, int Corner, Point To)> moves)
    {
        var drawing = content.Module.Drawing;
        var sides = drawing.Sides.ToList();
        foreach (var group in moves.Where(m => IsMovable(drawing, m.Side, m.Corner)).GroupBy(m => m.Side))
        {
            var steps = sides[group.Key].Path.Steps.ToList();
            foreach (var (_, corner, to) in group) steps[corner - 1] = new LineStep(to);
            sides[group.Key] = sides[group.Key].With(s => { s.Path = s.Path with { Steps = steps }; s.Mode = SideMode.Custom; });
        }
        return WithSectionsCut(content, drawing.With(d => d.Sides = sides));
    }

    private static ModuleFileContent? WithSide(ModuleFileContent content, int side, IReadOnlyList<PathStep> steps)
    {
        var drawing = content.Module.Drawing;
        var sides = drawing.Sides.ToList();
        sides[side] = sides[side].With(s => { s.Path = s.Path with { Steps = [.. steps] }; s.Mode = SideMode.Custom; });
        return WithSectionsCut(content, drawing.With(d => d.Sides = sides));
    }

    /// <summary>
    /// The content with <paramref name="drawing"/>, its sections cut again from its outline along its section dividers;
    /// null when the outline can't be made or a divider no longer fits it.
    /// </summary>
    private static ModuleFileContent? WithSectionsCut(ModuleFileContent content, ModuleDrawing drawing)
    {
        SegmentPath? outline;
        try
        {
            outline = ModuleGeometry.Outline(drawing, content.FindEndProfile);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            return null;
        }
        if (outline is null || ModuleSections.WithJoints(drawing, outline, drawing.InternalJoints) is not { } cut) return null;
        return content with { Module = content.Module.With(m => m.Drawing = cut) };
    }
}
