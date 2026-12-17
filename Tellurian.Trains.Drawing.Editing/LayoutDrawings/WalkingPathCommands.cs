using Tellurian.Trains.Drawing.Editing.Commands;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>The commands that draw and change the walking paths of a layout drawing (HP-18). A command that can't be done changes nothing.</summary>
public static class WalkingPathCommands
{
    /// <summary>Adds a walking path along <paramref name="centreLine"/>, as wide as the default; one without length isn't added.</summary>
    public static IEditCommand<LayoutDrawing> Add(PathDrawing centreLine)
    {
        ArgumentNullException.ThrowIfNull(centreLine);
        return new EditCommand<LayoutDrawing>("Add walking path", plan =>
        {
            if (centreLine.Steps.Count == 0 || centreLine.ToPath().Length < Tolerance.Length) return plan;
            var edited = plan.EditedPlan();
            edited.Add(new WalkingPath { CentreLine = centreLine with { IsClosed = false } });
            return edited;
        });
    }

    /// <summary>Removes the walking path with <paramref name="id"/>.</summary>
    public static IEditCommand<LayoutDrawing> Remove(int id) => Change("Remove walking path", id, (plan, path) => plan.WalkingPaths.Remove(path));

    /// <summary>Gives the walking path with <paramref name="id"/> a width of its own, mm, or the default with null.</summary>
    public static IEditCommand<LayoutDrawing> SetWidth(int id, double? width) =>
        Change("Walking path width", id, (_, path) => path.Width = width is double w && w > 0 ? w : null);

    /// <summary>Gives the walking path with <paramref name="id"/> a label, or none.</summary>
    public static IEditCommand<LayoutDrawing> SetLabel(int id, string? label) =>
        Change("Walking path label", id, (_, path) => path.Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim());

    private static EditCommand<LayoutDrawing> Change(string description, int id, Action<LayoutDrawing, WalkingPath> change) =>
        new(description, plan =>
        {
            if (plan.FindWalkingPath(id) is null) return plan;
            var edited = plan.EditedPlan();
            if (edited.FindWalkingPath(id) is not { } path) return plan;
            change(edited, path);
            return edited;
        });
}
