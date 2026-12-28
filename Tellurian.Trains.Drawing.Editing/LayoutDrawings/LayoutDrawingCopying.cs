namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>Copies of layout drawings for editing how the modules are placed.</summary>
public static class LayoutDrawingCopying
{
    /// <summary>
    /// A copy for changing the plan: lines, joints, module groups, anchors and what else belongs to it are copied, while the modules, their
    /// end profiles and the locality, which can be many megabytes, are the very same and must not be changed. A change to a
    /// module is made to a full copy instead (<c>plan.With(…)</c>).
    /// </summary>
    public static LayoutDrawing EditedPlan(this LayoutDrawing plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var layout = plan.Layout;
        return new()
        {
            Id = plan.Id,
            Name = plan.Name,
            Note = plan.Note,
            Locality = plan.Locality,
            Layout = new()
            {
                Layout = layout.Layout,
                PreferredStandard = layout.PreferredStandard,
                Modules = [.. layout.Modules],
                Lines = [.. layout.Lines.Select(l => l.Copy())],
                Joints = [.. layout.Joints.Select(j => j.Copy())],
                ModuleGroups = [.. layout.ModuleGroups.Select(g => g.Copy())],
                EndProfiles = [.. layout.EndProfiles],
                Standards = [.. layout.Standards],
                Overrides = [.. layout.Overrides],
                FitTolerances = layout.FitTolerances,
                RailSystem = layout.RailSystem,
                PermitsTwoRailCompatibleModules = layout.PermitsTwoRailCompatibleModules,
            },
            Anchors = [.. plan.Anchors.Select(a => a.Copy())],
            AcceptedStandards = [.. plan.AcceptedStandards],
            PreferredAddOns = [.. plan.PreferredAddOns],
            Settings = plan.Settings,
            PublicAreas = [.. plan.PublicAreas.Select(a => a.Copy())],
            ReservedAreas = [.. plan.ReservedAreas.Select(a => a.Copy())],
            WalkingPaths = [.. plan.WalkingPaths.Select(p => p.Copy())],
            Acknowledgements = [.. plan.Acknowledgements.Select(a => a.Copy())],
            Revision = plan.Revision,
            RevisionLog = [.. plan.RevisionLog],
            ExternalReferences = plan.ExternalReferences is null ? null : new(plan.ExternalReferences),
            ExtensionData = plan.ExtensionData is null ? null : new(plan.ExtensionData),
        };
    }
}
