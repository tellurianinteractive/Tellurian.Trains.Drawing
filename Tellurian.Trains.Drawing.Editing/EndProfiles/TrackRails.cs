namespace Tellurian.Trains.Drawing.Editing.EndProfiles;

/// <summary>The rail system of an end profile's track as it is chosen in the end profile editor.</summary>
public enum TrackRails
{
    /// <summary>Two-rail track.</summary>
    TwoRail,

    /// <summary>Three-rail track.</summary>
    ThreeRail,

    /// <summary>A three-rail track that two-rail stock can also run on.</summary>
    TwoAndThreeRail,
}
