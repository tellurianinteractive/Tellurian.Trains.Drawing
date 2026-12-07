namespace Tellurian.Trains.Drawing.Editing.Modules;

/// <summary>What a crossing of two tracks is (<see cref="ModuleCrossings"/>).</summary>
public enum CrossingKind
{
    /// <summary>The tracks cross; no train turns from one to the other.</summary>
    Flat,

    /// <summary>A slip in one of the two obtuse angles lets trains turn from one track to the other there.</summary>
    SingleSlip,

    /// <summary>Slips in both obtuse angles.</summary>
    DoubleSlip,
}
