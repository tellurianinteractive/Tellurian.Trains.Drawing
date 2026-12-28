using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>
/// The commands that draw a module's outline as a polygon (spec MD-22): move, insert and delete the corners of its sides,
/// and make a straight line of a side an end plate. A side runs from one end plate's corner to the next; its corners in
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

    /// <summary>Whether line <paramref name="line"/> of side <paramref name="side"/> is straight, so a corner can be put on it, or it can be made an end plate.</summary>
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
    /// Makes straight line <paramref name="line"/> of side <paramref name="side"/> an end plate, from corner to corner, so the
    /// plate is always a part of the outline: the side becomes two, with the plate between them, facing out of the module. A
    /// line that begins or ends its side makes the new plate meet the next one at their corners, with a side without length
    /// between them. The plate has no end profile yet; it gets one in the Ends pane. Zones attached to the side keep to the
    /// longer of their parts beside the plate.
    /// </summary>
    public static IEditCommand<ModuleFileContent> AddEndPlate(int side, int line) =>
        new EditCommand<ModuleFileContent>("Add end plate", content =>
        {
            var drawing = content.Module.Drawing;
            if (!IsStraight(drawing, side, line)) return content;
            var corners = Corners(drawing, side);
            // Walking counter-clockwise, the outside is on the right; seen from outside, the plate's left corner comes first.
            var (left, right) = (corners[line], corners[line + 1]);
            var width = left.DistanceTo(right);
            if (width < Tolerance.Written) return content;
            var plate = new ModuleEndPlate
            {
                Id = drawing.EndPlates.Select(p => p.Id).DefaultIfEmpty().Max() + 1,
                Pose = new Pose(Point.Lerp(left, right, 0.5), (-(right - left).Normalized.LeftNormal).Direction),
                Width = width,
            };
            var old = drawing.Sides[side];
            var steps = old.Path.Steps;
            var first = old.With(s =>
            {
                s.ToPlate = plate.Id;
                s.ToExit = null;
                s.Mode = SideMode.Custom;
                s.Path = new PathDrawing { Start = old.Path.Start, Steps = line == 0 ? [new LineStep(left)] : [.. steps.Take(line)] };
            });
            var second = old.With(s =>
            {
                s.FromPlate = plate.Id;
                s.FromExit = null;
                s.Mode = SideMode.Custom;
                s.Path = new PathDrawing { Start = right, Steps = line == steps.Count - 1 ? [new LineStep(right)] : [.. steps.Skip(line + 1)] };
            });
            var plateStart = first.Path.ToPath().Length;
            var plateEnd = plateStart + width;
            var sideEnd = old.Path.ToPath().Length;
            SideAttachment? Moved(SideAttachment? attachment)
            {
                if (attachment is null || attachment.SideIndex < side) return attachment;
                if (attachment.SideIndex > side) return attachment with { SideIndex = attachment.SideIndex + 1 };
                var to = attachment.To ?? sideEnd;
                var before = Math.Min(to, plateStart) - attachment.From;
                var after = to - Math.Max(attachment.From, plateEnd);
                if (Math.Max(before, after) < Tolerance.Written) return null;
                return before >= after
                    ? attachment with { To = Math.Min(to, plateStart) }
                    : attachment with { SideIndex = side + 1, From = Math.Max(attachment.From, plateEnd) - plateEnd, To = attachment.To is null ? null : to - plateEnd };
            }
            var changed = drawing.With(d =>
            {
                d.EndPlates = [.. d.EndPlates, plate];
                d.Sides = [.. d.Sides.Take(side), first, second, .. d.Sides.Skip(side + 1)];
                d.OperatorSpaces = [.. d.OperatorSpaces.Where(o => o.Attachment is null || Moved(o.Attachment) is not null).Select(o => o with { Attachment = Moved(o.Attachment) })];
                d.PublicSides = [.. d.PublicSides.Select(p => Moved(p.Attachment) is { } moved ? p with { Attachment = moved } : null).OfType<PublicSide>()];
            });
            return WithSectionsCut(content, changed) ?? content;
        });

    /// <summary>
    /// Whether end plate <paramref name="plateId"/> can be moved along its line and made wider or narrower: the sides meet
    /// it with straight lines, which follow its corners. A side that meets it with an arc would change its curve.
    /// </summary>
    public static bool CanChangeEndPlate(ModuleDrawing drawing, int plateId)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return drawing.EndPlate(plateId) is not null && drawing.Sides.All(s =>
            (s.FromPlate != plateId || s.Path.Steps is [LineStep, ..]) && (s.ToPlate != plateId || s.Path.Steps is [.., LineStep]));
    }

    /// <summary>
    /// How far end plate <paramref name="plate"/>'s left and right corners can go outwards along its line: to the corner where
    /// the line ends, when the outline goes on straight beside the plate, or not at all where it meets another plate. Beyond
    /// that the outline would fold back on itself, with the plate outside it. Without limit where the outline turns at the
    /// plate's corner, since it then follows the corner.
    /// </summary>
    private static (double Left, double Right) RoomBeside(ModuleDrawing drawing, ModuleEndPlate plate)
    {
        var (left, right) = (double.PositiveInfinity, double.PositiveInfinity);
        for (var i = 0; i < drawing.Sides.Count; i++)
        {
            var corners = Corners(drawing, i);
            if (corners.Count < 2) continue;
            if (drawing.Sides[i].FromPlate == plate.Id) right = Room(corners[0], corners[1], plate.Pose.Left);
            if (drawing.Sides[i].ToPlate == plate.Id) left = Room(corners[^1], corners[^2], -plate.Pose.Left);
        }
        return (left, right);

        static double Room(Point corner, Point next, Vector outwards)
        {
            var length = corner.DistanceTo(next);
            if (length < Tolerance.Written) return 0;
            var along = (next - corner).Dot(outwards);
            var isStraightOn = along > 0 && corner.DistanceTo(next - outwards * along) < Tolerance.Written;
            return isStraightOn ? length : double.PositiveInfinity;
        }
    }

    /// <summary>
    /// Makes end plate <paramref name="plateId"/> <paramref name="width"/> mm wide, keeping its middle, but no wider on
    /// either side than to the corner where its line ends (<see cref="RoomBeside"/>).
    /// </summary>
    public static IEditCommand<ModuleFileContent> SetEndPlateWidth(int plateId, double width) =>
        new EditCommand<ModuleFileContent>("Change end plate width", content =>
            content.Module.Drawing.EndPlate(plateId) is { } plate && WithEndPlateChanged(content, plateId, (plate.Width - width) / 2, (width - plate.Width) / 2) is { } changed ? changed : content);

    /// <summary>
    /// Moves the selected end plates along their lines, and the selected corners of end plates, making them wider or
    /// narrower, by as much of <paramref name="offset"/> as is along the plate. The sides that meet them follow their corners;
    /// their ends keep where they are on the tracks (<see cref="WithEndPlateChanged"/>).
    /// </summary>
    public static IEditCommand<ModuleFileContent> MoveEndPlates(IReadOnlyList<ModuleItem> items, Vector offset) =>
        new EditCommand<ModuleFileContent>("Move end plates", content =>
        {
            var result = content;
            foreach (var plateItems in items.Where(i => i.PlateOrCornerPlateId is not null).GroupBy(i => i.Joint))
            {
                if (result.Module.Drawing.EndPlate(plateItems.Key) is not { } plate) continue;
                var along = offset.Dot(plate.Pose.Left);
                var whole = plateItems.Any(i => i.Kind == ModuleItemKind.EndPlate);
                if (whole)
                {
                    var room = RoomBeside(result.Module.Drawing, plate);
                    along = Math.Max(-room.Left, Math.Min(room.Right, along));
                }
                var left = whole || plateItems.Contains(ModuleItem.OfPlateCorner(plate.Id, 0)) ? along : 0;
                var right = whole || plateItems.Contains(ModuleItem.OfPlateCorner(plate.Id, 1)) ? along : 0;
                result = WithEndPlateChanged(result, plate.Id, left, right) ?? result;
            }
            return result;
        });

    /// <summary>
    /// The content with end plate <paramref name="plateId"/>'s left corner moved <paramref name="leftMove"/> mm and its right
    /// corner <paramref name="rightMove"/> mm along it (towards <see cref="Pose.Left"/>): the sides that meet it start or end
    /// at its new corners, a line that gets no length is left out, things attached to a side keep their place, and its ends
    /// keep theirs, a new offset on the plate. A corner stops where the plate's line ends (<see cref="RoomBeside"/>). Null when the plate can't be changed or gets no width, or the outline can't be
    /// used.
    /// </summary>
    private static ModuleFileContent? WithEndPlateChanged(ModuleFileContent content, int plateId, double leftMove, double rightMove)
    {
        var drawing = content.Module.Drawing;
        if (drawing.EndPlate(plateId) is not { } plate || !CanChangeEndPlate(drawing, plateId)) return null;
        var room = RoomBeside(drawing, plate);
        (leftMove, rightMove) = (Math.Max(leftMove, -room.Left), Math.Min(rightMove, room.Right));
        var width = plate.Width + rightMove - leftMove;
        if (width < Tolerance.Written || Math.Abs(leftMove) + Math.Abs(rightMove) < Tolerance.Length) return null;
        var shift = (leftMove + rightMove) / 2;
        var moved = plate.With(p => { p.Pose = p.Pose with { Position = p.Pose.Position + p.Pose.Left * shift }; p.Width = width; });
        Point NewCorner(Point old) => old.DistanceTo(plate.LeftCorner) <= old.DistanceTo(plate.RightCorner) ? moved.LeftCorner : moved.RightCorner;

        var sides = drawing.Sides.ToList();
        var startMoves = new Dictionary<int, double>();
        for (var i = 0; i < sides.Count; i++)
        {
            var side = sides[i];
            if (side.FromPlate != plateId && side.ToPlate != plateId) continue;
            var start = side.Path.Start;
            var steps = side.Path.Steps.ToList();
            if (side.FromPlate == plateId)
            {
                var oldLength = side.Path.ToPath().Length;
                start = NewCorner(start);
                if (steps.Count > 1 && steps[0] is LineStep first && first.End.DistanceTo(start) < Tolerance.Written) steps.RemoveAt(0);
                startMoves[i] = new PathDrawing { Start = start, Steps = [.. steps] }.ToPath().Length - oldLength;
            }
            if (side.ToPlate == plateId && steps[^1] is LineStep last)
            {
                var end = NewCorner(last.End);
                steps[^1] = new LineStep(end);
                var points = Corners(new PathDrawing { Start = start, Steps = [.. steps] });
                if (steps.Count > 1 && points[^2].DistanceTo(end) < Tolerance.Written) steps.RemoveAt(steps.Count - 1);
            }
            sides[i] = side.With(s => { s.Path = new PathDrawing { Start = start, Steps = [.. steps] }; s.Mode = SideMode.Custom; });
        }

        SideAttachment? Kept(SideAttachment? attachment)
        {
            if (attachment is null || !startMoves.TryGetValue(attachment.SideIndex, out var startMove)) return attachment;
            var length = sides[attachment.SideIndex].Path.ToPath().Length;
            return attachment with
            {
                From = Math.Clamp(attachment.From + startMove, 0, length),
                To = attachment.To is { } to ? Math.Clamp(to + startMove, 0, length) : null,
            };
        }

        var changed = drawing.With(d =>
        {
            d.EndPlates = [.. d.EndPlates.Select(p => p.Id == plateId ? moved : p)];
            d.Sides = sides;
            d.Exits = [.. d.Exits.Select(e => e.PlateId != plateId ? e : e.With(x =>
            {
                x.PlateOffset -= shift;
                x.Pose = moved.ExitPose(x.PlateOffset);
            }))];
            d.OperatorSpaces = [.. d.OperatorSpaces.Select(o => o with { Attachment = Kept(o.Attachment) })];
            d.PublicSides = [.. d.PublicSides.Select(p => p with { Attachment = Kept(p.Attachment)! })];
        });
        return WithSectionsCut(content, changed);
    }

    /// <summary>
    /// Whether end plate <paramref name="plateId"/> can be deleted: one side ends at it and another starts there, which
    /// become one side. The last plate of a module whose outline goes round from it back to it can't.
    /// </summary>
    public static bool CanDeleteEndPlate(ModuleDrawing drawing, int plateId)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        if (drawing.EndPlate(plateId) is null) return false;
        var ending = Enumerable.Range(0, drawing.Sides.Count).Where(i => drawing.Sides[i].ToPlate == plateId).ToList();
        var starting = Enumerable.Range(0, drawing.Sides.Count).Where(i => drawing.Sides[i].FromPlate == plateId).ToList();
        return ending is [var before] && starting is [var after] && before != after;
    }

    /// <summary>
    /// Deletes the selected end plates that can be (<see cref="CanDeleteEndPlate"/>), with their ends: the side that ends at
    /// a plate and the one that starts there become one, with a straight line where the plate was. Things attached to the
    /// sides keep their place.
    /// </summary>
    public static IEditCommand<ModuleFileContent> DeleteEndPlates(IReadOnlyList<ModuleItem> items) =>
        new EditCommand<ModuleFileContent>("Delete end plates", content =>
        {
            var result = content;
            foreach (var plateId in items.Where(i => i.Kind == ModuleItemKind.EndPlate).Select(i => i.Joint).Distinct())
                result = WithoutEndPlate(result, plateId) ?? result;
            return result;
        });

    private static ModuleFileContent? WithoutEndPlate(ModuleFileContent content, int plateId)
    {
        var drawing = content.Module.Drawing;
        if (!CanDeleteEndPlate(drawing, plateId)) return null;
        var before = Enumerable.Range(0, drawing.Sides.Count).Single(i => drawing.Sides[i].ToPlate == plateId);
        var after = Enumerable.Range(0, drawing.Sides.Count).Single(i => drawing.Sides[i].FromPlate == plateId);
        var (first, second) = (drawing.Sides[before], drawing.Sides[after]);
        var firstLength = first.Path.ToPath().Length;
        var across = Corners(first.Path)[^1].DistanceTo(second.Path.Start);
        // A side without length, where the plate met another one at their corners, adds no line.
        static IEnumerable<PathStep> StepsOf(ModuleSide side) => side.Path.ToPath().Length < Tolerance.Written ? [] : side.Path.Steps;
        var joined = first.With(s =>
        {
            s.ToPlate = second.ToPlate;
            s.ToExit = second.ToExit;
            s.Mode = SideMode.Custom;
            s.Path = new PathDrawing { Start = first.Path.Start, Steps = [.. StepsOf(first), new LineStep(second.Path.Start), .. StepsOf(second)] };
        });
        // The joined side takes the first one's place; the second one's is taken out.
        int NewIndex(int old) => old == after ? NewIndex(before) : old > after ? old - 1 : old;
        SideAttachment? Kept(SideAttachment? attachment) => attachment switch
        {
            null => null,
            { SideIndex: var i } when i == after => attachment with
            {
                SideIndex = NewIndex(i),
                From = attachment.From + firstLength + across,
                To = (attachment.To ?? second.Path.ToPath().Length) + firstLength + across,
            },
            { SideIndex: var i } when i == before => attachment with { SideIndex = NewIndex(i), To = attachment.To ?? firstLength },
            _ => attachment with { SideIndex = NewIndex(attachment.SideIndex) },
        };
        var changed = drawing.With(d =>
        {
            d.EndPlates = [.. d.EndPlates.Where(p => p.Id != plateId)];
            d.Exits = [.. d.Exits.Where(e => e.PlateId != plateId)];
            d.Sides = [.. d.Sides.Select((s, i) => i == before ? joined : s).Where((_, i) => i != after)];
            d.OperatorSpaces = [.. d.OperatorSpaces.Select(o => o with { Attachment = Kept(o.Attachment) })];
            d.PublicSides = [.. d.PublicSides.Select(p => p with { Attachment = Kept(p.Attachment)! })];
        });
        return WithSectionsCut(content, changed);
    }

    private static IReadOnlyList<Point> Corners(PathDrawing path) =>
        path.ToPath() is { Segments.Count: > 0 } segments ? [segments.Start, .. segments.Segments.Select(s => s.End)] : [path.Start];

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
