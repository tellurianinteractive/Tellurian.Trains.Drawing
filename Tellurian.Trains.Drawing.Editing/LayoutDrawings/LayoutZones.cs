using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>The kinds of zone that a layout drawing has for one meeting, as opposed to the locality's permanent no-go zones.</summary>
public enum ZoneKind
{
    /// <summary>Reserved for something else at the meeting, e.g. another layout (<see cref="ReservedArea"/>): no module should stand there.</summary>
    Reserved,

    /// <summary>Where visitors are permitted (<see cref="PublicArea"/>): modules standing there are in their way.</summary>
    Public,
}

/// <summary>A zone of a layout drawing by its kind and its id among the zones of that kind.</summary>
public sealed record ZoneReference(ZoneKind Kind, int Id)
{
    /// <inheritdoc/>
    public override string ToString() => $"{Kind}:{Id}";
}

/// <summary>A zone of a layout drawing as it is shown.</summary>
/// <param name="Reference">Which it is.</param>
/// <param name="Area">A closed path in locality coordinates, mm.</param>
/// <param name="Label">What it is for, shown in it.</param>
public sealed record LayoutZone(ZoneReference Reference, PathDrawing Area, string? Label);

/// <summary>The zones of a layout drawing for one meeting: reserved areas and public areas.</summary>
public static class LayoutZones
{
    extension(LayoutDrawing plan)
    {
        /// <summary>All zones, the reserved ones first.</summary>
        public IEnumerable<LayoutZone> Zones() =>
            plan.ReservedAreas.Select(a => new LayoutZone(new(ZoneKind.Reserved, a.Id), a.Area, a.Label))
                .Concat(plan.PublicAreas.Select(a => new LayoutZone(new(ZoneKind.Public, a.Id), a.Area, a.Label)));

        /// <summary>The zone <paramref name="reference"/>; null when there is none.</summary>
        public LayoutZone? FindZone(ZoneReference? reference) => reference is null ? null : plan.Zones().FirstOrDefault(z => z.Reference == reference);

        /// <summary>The zone that <paramref name="point"/> is in, the smallest when it is in several; null when it is in none.</summary>
        public LayoutZone? ZoneAt(Point point) =>
            plan.Zones().Select(z => (Zone: z, Outline: z.Area.Tessellate(Tolerance.AreaChord)))
                .Where(z => z.Outline.Contains(point))
                .OrderBy(z => Math.Abs(z.Outline.SignedArea))
                .Select(z => z.Zone)
                .FirstOrDefault();
    }
}

/// <summary>The commands that add and change the zones of a layout drawing. A command that can't be done changes nothing.</summary>
public static class ZoneCommands
{
    /// <summary>Adds a zone of <paramref name="kind"/> with <paramref name="area"/>; an area that isn't closed isn't added.</summary>
    public static IEditCommand<LayoutDrawing> Add(ZoneKind kind, PathDrawing area, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(area);
        return new EditCommand<LayoutDrawing>("Add zone", plan =>
        {
            if (area.Steps.Count < 2) return plan;
            var edited = plan.EditedPlan();
            Add(edited, kind, area with { IsClosed = true }, label);
            return edited;
        });
    }

    /// <summary>Gives the zone <paramref name="zone"/> another area.</summary>
    public static IEditCommand<LayoutDrawing> SetArea(ZoneReference zone, PathDrawing area)
    {
        ArgumentNullException.ThrowIfNull(area);
        return Change("Zone area", zone, (_, reserved) => reserved.Area = area, (_, visitors) => visitors.Area = area);
    }

    /// <summary>Moves the zone <paramref name="zone"/> by <paramref name="offset"/> mm, without turning it.</summary>
    public static IEditCommand<LayoutDrawing> Move(ZoneReference zone, Vector offset) =>
        Change("Move zone", zone, (_, reserved) => reserved.Area = Moved(reserved.Area, offset), (_, visitors) => visitors.Area = Moved(visitors.Area, offset));

    /// <summary>The area <paramref name="area"/> moved by <paramref name="offset"/> mm.</summary>
    internal static PathDrawing Moved(PathDrawing area, Vector offset) => PathDrawing.From(area.ToPath().Transformed(new Transform(Angle.Zero, offset)));

    /// <summary>Gives the zone <paramref name="zone"/> a label, or none.</summary>
    public static IEditCommand<LayoutDrawing> SetLabel(ZoneReference zone, string? label)
    {
        var text = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        return Change("Zone label", zone, (_, reserved) => reserved.Label = text, (_, visitors) => visitors.Label = text);
    }

    /// <summary>Makes the zone <paramref name="zone"/> one of <paramref name="kind"/>, with the same area and label; it gets the next id of that kind.</summary>
    public static IEditCommand<LayoutDrawing> SetKind(ZoneReference zone, ZoneKind kind)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return new EditCommand<LayoutDrawing>("Zone kind", plan =>
        {
            if (zone.Kind == kind || plan.FindZone(zone) is not { } found) return plan;
            var edited = plan.EditedPlan();
            Remove(edited, zone);
            Add(edited, kind, found.Area, found.Label);
            return edited;
        });
    }

    /// <summary>Removes the zone <paramref name="zone"/>.</summary>
    public static IEditCommand<LayoutDrawing> Remove(ZoneReference zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return new EditCommand<LayoutDrawing>("Remove zone", plan =>
        {
            if (plan.FindZone(zone) is null) return plan;
            var edited = plan.EditedPlan();
            Remove(edited, zone);
            return edited;
        });
    }

    private static void Add(LayoutDrawing plan, ZoneKind kind, PathDrawing area, string? label)
    {
        if (kind == ZoneKind.Reserved) plan.Add(new ReservedArea { Area = area, Label = label });
        else plan.Add(new PublicArea { Area = area, Label = label });
    }

    private static void Remove(LayoutDrawing plan, ZoneReference zone)
    {
        if (zone.Kind == ZoneKind.Reserved) plan.ReservedAreas.RemoveAll(a => a.Id == zone.Id);
        else plan.PublicAreas.RemoveAll(a => a.Id == zone.Id);
    }

    private static EditCommand<LayoutDrawing> Change(string description, ZoneReference zone, Action<LayoutDrawing, ReservedArea> reserved, Action<LayoutDrawing, PublicArea> visitors)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return new(description, plan =>
        {
            if (plan.FindZone(zone) is null) return plan;
            var edited = plan.EditedPlan();
            if (zone.Kind == ZoneKind.Reserved) reserved(edited, edited.ReservedAreas.First(a => a.Id == zone.Id));
            else visitors(edited, edited.PublicAreas.First(a => a.Id == zone.Id));
            return edited;
        });
    }
}
