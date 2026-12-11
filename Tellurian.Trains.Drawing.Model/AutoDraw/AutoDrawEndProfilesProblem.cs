namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>Why <see cref="AutoDrawEndProfiles.Deduce"/> couldn't give a module's exits their end profiles.</summary>
public enum AutoDrawEndProfilesProblem
{
    /// <summary>Every exit got an end profile.</summary>
    None,

    /// <summary>The module's standard isn't in the catalogue.</summary>
    UnknownStandard,

    /// <summary>An exit's end profile is in the catalogue but not drawn, so its plate and tracks are unknown.</summary>
    EndProfileNotDrawn,

    /// <summary>The number of through tracks isn't known, or is none, so no default end profile can be chosen.</summary>
    UnknownNumberOfTracks,

    /// <summary>No default end profile of the standard has the module's number of tracks.</summary>
    NoDefault,

    /// <summary>Several default end profiles have the module's number of tracks, and its width tells none of them.</summary>
    SeveralDefaults,
}
