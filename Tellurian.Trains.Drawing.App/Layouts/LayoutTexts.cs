using System.Globalization;
using Tellurian.Trains.Drawing.App.Translations;
using Tellurian.Trains.Drawing.Editing.LayoutDrawings;

namespace Tellurian.Trains.Drawing.App.Layouts;

/// <summary>How modules, their ends, joints and findings of a layout drawing are written in the user's language.</summary>
public sealed class LayoutTexts(Texts texts, LayoutDrawing plan)
{
    private const double MillimetresPerMetre = 1000;
    private const double MillimetresPerCentimetre = 10;

    /// <summary>The module's name in the lists (<see cref="Name"/>); a question mark when it isn't there any more.</summary>
    public string Module(int moduleId) => plan.Layout.FindModule(moduleId)?.Module is { } module ? Name(module) : "?";

    /// <summary>
    /// A module's name on one line, by the rule it is written on the module by (<see cref="ModuleNameLabel"/>): its name with
    /// its designation after it when it has a prefix and a number, e.g. "Tellby SFjä 7900", or the designation alone; else
    /// its title, without the owners.
    /// </summary>
    public static string Name(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (ModuleNameLabel.Text(module) is not { } text) return module.Title;
        return module.Prefix is not null && module.Number is not null && text.Subtitle is { } designation ? $"{text.Title} {designation}" : text.Title;
    }

    /// <summary>
    /// An end by its label in the module's drawing, which is drawn at it: "C". An end that isn't in the drawing any more, by its
    /// side, with its number when the side has more than one: "right end 2".
    /// </summary>
    public string End(ExitReference exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        var label = plan.Layout.FindModule(exit.ModuleId) is { } placed ? exit.Place.In(placed.Module.Drawing)?.Label : null;
        if (!string.IsNullOrWhiteSpace(label)) return label;
        var side = texts[$"LayoutEnd_{exit.Side}"];
        return exit.Number > 1 ? $"{side} {exit.Number.ToString(CultureInfo.CurrentCulture)}" : side;
    }

    /// <summary>An end with its module: "Grönköping, C".</summary>
    public string EndOfModule(ExitReference exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        return $"{Module(exit.ModuleId)}, {End(exit)}";
    }

    /// <summary>The name of an end's end profile: its designation in the layout drawing, else the name the module refers to it by; null when it has none.</summary>
    public string? EndProfile(ExitReference exit)
    {
        ArgumentNullException.ThrowIfNull(exit);
        if (plan.Layout.FindModule(exit.ModuleId) is not { } placed || exit.Place.In(placed.Module.Drawing) is not { EndProfile: { } reference } end) return null;
        return end.EndProfileFrom(plan.Layout.FindEndProfile)?.Designation ?? reference.Name;
    }

    /// <summary>An end with its module and its end profile: "Grönköping, C (FREMO H0 1)"; without the end profile when it has none.</summary>
    public string EndOfModuleAndProfile(ExitReference exit) =>
        EndProfile(exit) is { } profile ? $"{EndOfModule(exit)} ({profile})" : EndOfModule(exit);

    /// <summary>Why a module can't be put where the user wants it.</summary>
    public string Problem(PlacingProblem problem, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(problem);
        return texts.Format($"PlacingObstacle_{problem.Obstacle}", Module(moduleId), Module(problem.ModuleId));
    }

    /// <summary>The two ends that a joint joins, with their end profiles, and how they fit.</summary>
    public string Joint(SceneJoint joint)
    {
        ArgumentNullException.ThrowIfNull(joint);
        return $"{EndOfModuleAndProfile(joint.Check.First)} – {EndOfModuleAndProfile(joint.Check.Second)}: {Fit(joint)}";
    }

    /// <summary>How a joint fits, or how far apart its ends are when they don't meet.</summary>
    public string Fit(SceneJoint joint)
    {
        ArgumentNullException.ThrowIfNull(joint);
        return joint is { IsApart: true, Closure: { } closure } ? Gap(closure) : texts[$"Fit_{joint.Marker}"];
    }

    /// <summary>The gap where a loop or rejoining line closes.</summary>
    public string Gap(ClosureCheck closure)
    {
        ArgumentNullException.ThrowIfNull(closure);
        return texts.Format("ClosureGapOf", Number(closure.Gap.Distance, 1), Number(Math.Abs(closure.Gap.Dθ.Signed.Degrees), 2));
    }

    /// <summary>A wall or obstacle that is measured to.</summary>
    public string Element(LocalityElementReference element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element switch
        {
            { Kind: LocalityElementKind.Wall, WallIndex: int wall } => texts.Format("WallBetweenCorners", wall + 1, wall + 1, (wall + 1) % Math.Max(plan.Locality.WallCount, 1) + 1),
            { ObstacleId: int id } when plan.Locality.FindObstacle(id) is { } obstacle => Obstacle(obstacle),
            _ => "?",
        };
    }

    /// <summary>A point of the module <paramref name="moduleId"/> that its position is given by.</summary>
    public string Reference(AnchorReferencePoint reference, int moduleId)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (reference.Exit is not { } exit) return "?";
        var end = End(ExitReference.To(moduleId, exit));
        return reference.Corner is { } corner ? texts.Format($"ReferenceCorner_{corner}", end) : texts.Format("ReferenceCentre", end);
    }

    /// <summary>What a finding says.</summary>
    public string Finding(LayoutFinding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);
        if (finding.WalkingPathId is int path)
            return texts.Format($"LayoutFinding_{finding.Code}", WalkingPath(path), plan.Clearance is double clearance ? Centimetres(clearance) : "?", finding.Value is double width ? Centimetres(width) : "?");
        if (finding is { IsAboutFit: true, Exit: { } first, OtherExit: { } second })
            return texts.Format($"LayoutFinding_{finding.Code}", EndOfModuleAndProfile(first), EndOfModuleAndProfile(second));
        var other = finding.OtherModuleId is int id ? Module(id) : finding.Item is int item ? Item(finding.Code, item) : finding.Exit is { } exit ? End(exit) : string.Empty;
        var value = finding.Value is not double measure ? string.Empty : finding.Code == LayoutFindingCode.NarrowAisle ? Centimetres(measure) : Number(measure, 1);
        return texts.Format($"LayoutFinding_{finding.Code}", finding.ModuleId is int module ? Module(module) : "?", other, value, finding.Angle is double angle ? Number(angle, 1) : string.Empty);
    }

    /// <summary>A walking path by its label, or else by its number: "Walking path 2".</summary>
    public string WalkingPath(int id) => plan.FindWalkingPath(id) is { Label: { } label } ? label : texts.Format("WalkingPathNumber", id);

    /// <summary>A length in metres to the centimetre, without its unit.</summary>
    public static string Metres(double millimetres) => Number(millimetres / MillimetresPerMetre, 2);

    /// <summary>A width of an aisle or walking path in centimetres, without its unit.</summary>
    public static string Centimetres(double millimetres) => Number(millimetres / MillimetresPerCentimetre, 1);

    /// <summary>A set-up measure in metres to the millimetre.</summary>
    public static string Measure(double millimetres) => $"{Number(millimetres / MillimetresPerMetre, 3)} m";

    private static string Number(double value, int decimals) => NumberInput.Format(value, decimals, CultureInfo.CurrentCulture);

    private string Item(LayoutFindingCode code, int index)
    {
        var locality = plan.Locality;
        return code switch
        {
            LayoutFindingCode.InDoorZone => index < locality.Doors.Count ? locality.Doors[index].Label ?? texts[$"DoorKind_{locality.Doors[index].Kind}"] : "?",
            LayoutFindingCode.InNoGoZone => index < locality.NoGoZones.Count ? locality.NoGoZones[index].Reason : "?",
            LayoutFindingCode.InReservedArea or LayoutFindingCode.InPublicArea => Zone(new(code == LayoutFindingCode.InReservedArea ? ZoneKind.Reserved : ZoneKind.Public, index)),
            _ => index < locality.Obstacles.Count ? Obstacle(locality.Obstacles[index]) : "?",
        };
    }

    /// <summary>The module a walking path belongs to, and how: "Along Tellby", "Through the duck-under of Tellby".</summary>
    public string Attachment(WalkingPathAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        return texts.Format(attachment.DuckUnderIndex is null ? "WalkingPathAlongModule" : "WalkingPathThroughDuckUnder", Module(attachment.ModuleId));
    }

    /// <summary>A zone by its label, or else by its kind: "Reserved area".</summary>
    public string Zone(ZoneReference zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return plan.FindZone(zone) is { Label: { } label } ? label : texts[$"ZoneKind_{zone.Kind}"];
    }

    private string Obstacle(Obstacle obstacle) => obstacle.Label ?? $"{texts[$"ObstacleKind_{obstacle.Kind}"]} {obstacle.Id.ToString(CultureInfo.CurrentCulture)}";
}
