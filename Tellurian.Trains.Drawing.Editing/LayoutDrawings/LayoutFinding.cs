using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>What is found when the placed modules are checked (VA-1 to VA-11).</summary>
public enum LayoutFindingCode
{
    /// <summary>Two ends don't fit each other (VA-1).</summary>
    JointDoesNotFit,

    /// <summary>The tracks of two ends don't meet, where an end has no end profile.</summary>
    JointTracksDoNotAlign,

    /// <summary>Two ends fit, but their end profiles differ.</summary>
    JointHasMismatch,

    /// <summary>Two ends are joined with clamps.</summary>
    JointNeedsClamps,

    /// <summary>Two joined modules have too few legs to stand together (<see cref="ModuleLegs.TooFewTogether"/>).</summary>
    TooFewLegs,

    /// <summary>The rails of two joined ends are at different heights (VA-10); the value is the step in mm.</summary>
    HeightStep,

    /// <summary>The gap where a loop or rejoining line closes is too large (VA-5); the value is the distance in mm, and the angle the error in degrees.</summary>
    ClosureGap,

    /// <summary>An end that a joint names isn't drawn, so the module can't be placed.</summary>
    ExitNotDrawn,

    /// <summary>A module stands on another one (VA-6).</summary>
    ModulesOverlap,

    /// <summary>A module goes through or stands outside the walls.</summary>
    OutsideWalls,

    /// <summary>A module stands on a pillar or furniture.</summary>
    OnObstacle,

    /// <summary>A module stands where a door must be kept free.</summary>
    InDoorZone,

    /// <summary>A module stands in a no-go zone.</summary>
    InNoGoZone,

    /// <summary>It is narrower between two modules, or the spaces for their operators, than the least aisle width (VA-7); the value is the width in mm.</summary>
    NarrowAisle,

    /// <summary>The spaces for the operators of two modules overlap (VA-11).</summary>
    OperatorSpacesOverlap,

    /// <summary>A module stands in the space for another one's operators.</summary>
    OperatorSpaceOnModule,

    /// <summary>The space for a module's operators goes through a wall.</summary>
    OperatorSpaceOutsideWalls,

    /// <summary>There is a pillar or furniture in the space for a module's operators.</summary>
    OperatorSpaceOnObstacle,

    /// <summary>A walking path is given a width narrower than the minimum clearance between the modules (HP-18); the value is its width in mm.</summary>
    NarrowWalkingPath,

    /// <summary>A module stands in an area reserved for something else at the meeting (<see cref="ReservedArea"/>); the item is its id.</summary>
    InReservedArea,

    /// <summary>A module stands where visitors are permitted (<see cref="PublicArea"/>); the item is its id.</summary>
    InPublicArea,
}

/// <summary>One thing found when the placed modules are checked.</summary>
/// <param name="Code">What it is.</param>
/// <param name="ModuleId">The module it is about; null when it is about a walking path.</param>
/// <param name="At">Where it is in the locality.</param>
/// <param name="OtherModuleId">The other module, when it is about two.</param>
/// <param name="Exit">The end, when it is about a joint.</param>
/// <param name="Item">The index of the obstacle, door or no-go zone in the locality's list of them, or the id of the reserved or public area.</param>
/// <param name="Value">A measure in mm, by the code.</param>
/// <param name="Angle">An angle in degrees, by the code.</param>
/// <param name="To">The other end of a distance from <paramref name="At"/>.</param>
/// <param name="WalkingPathId">The walking path it is about.</param>
/// <param name="OtherExit">The other end, when it is about a joint: the end of <paramref name="OtherModuleId"/> that <paramref name="Exit"/> is joined to.</param>
public sealed record LayoutFinding(LayoutFindingCode Code, int? ModuleId, Point At, int? OtherModuleId = null, ExitReference? Exit = null, int? Item = null, double? Value = null, double? Angle = null, Point? To = null, int? WalkingPathId = null, ExitReference? OtherExit = null)
{
    /// <summary>Whether it is about how the end profiles or tracks of two joined ends fit, so that it is told by the ends and their end profiles.</summary>
    public bool IsAboutFit => Code is LayoutFindingCode.JointDoesNotFit or LayoutFindingCode.JointTracksDoNotAlign or LayoutFindingCode.JointHasMismatch or LayoutFindingCode.JointNeedsClamps;

    /// <summary>Whether the layout can't be set up like this; otherwise it is a warning, which can be as intended.</summary>
    public bool IsError => Code is not (LayoutFindingCode.JointHasMismatch or LayoutFindingCode.JointNeedsClamps or LayoutFindingCode.TooFewLegs or LayoutFindingCode.NarrowAisle
        or LayoutFindingCode.OperatorSpacesOverlap or LayoutFindingCode.OperatorSpaceOnModule or LayoutFindingCode.OperatorSpaceOutsideWalls or LayoutFindingCode.OperatorSpaceOnObstacle
        or LayoutFindingCode.NarrowWalkingPath or LayoutFindingCode.InPublicArea);
}
