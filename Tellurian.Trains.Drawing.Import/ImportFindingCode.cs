namespace Tellurian.Trains.Drawing.Import;

/// <summary>What an import finding is about. UIs can localise findings by code.</summary>
public enum ImportFindingCode
{
    /// <summary>The file couldn't be read as a drawing.</summary>
    UnreadableFile,
    /// <summary>The file doesn't state its units; they are taken to be millimetres.</summary>
    UnitsAssumed,
    /// <summary>Entities of a kind that isn't read, such as text or dimensions, were left out.</summary>
    EntitiesIgnored,
    /// <summary>No closed outline of a module was found.</summary>
    NoOutline,
    /// <summary>No tracks were found inside the outline.</summary>
    NoTracks,
    /// <summary>No track reaches the edge of the module, so it has no end plate.</summary>
    NoTrackAtEdge,
    /// <summary>Closed shapes such as text, which aren't part of the module, were left out.</summary>
    ShapesRemoved,
    /// <summary>Tracks hidden behind text were joined again across it.</summary>
    TracksJoinedAcrossText,
    /// <summary>A circle with a track through it was left out: it may be a turntable, which is drawn by hand.</summary>
    PossibleTurntable,
    /// <summary>A circle of a turntable's size that tracks meet is drawn as a turntable.</summary>
    TurntableDrawn,
    /// <summary>There are tracks in more than one part of the drawing; only the part with the most tracks is the module.</summary>
    SeveralModules,
    /// <summary>A section divider couldn't be used, e.g. because it doesn't reach the edge of the module at both ends.</summary>
    DividerIgnored,
    /// <summary>No closed outline of an end plate with a straight bottom was found.</summary>
    NoEndPlate,
    /// <summary>No tracks were found on an end plate: neither rails drawn above it nor a raised track bed.</summary>
    NoTrackBed,
    /// <summary>The rails of an end profile aren't drawn: rail top is taken to be the default track height above the track bed.</summary>
    RailTopAssumed,
    /// <summary>A track bed of an end profile is wide enough for several tracks, which are placed the usual distance apart.</summary>
    TrackSpacingAssumed,
    /// <summary>Openings in an end plate that aren't screw holes, such as for cables, were left out.</summary>
    OpeningsIgnored,
    /// <summary>The imported end profile has a problem the user should look at, e.g. a screw hole overlapping a track.</summary>
    EndProfileProblem,
}
