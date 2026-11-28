using Tellurian.Trains.Schedules.Model.Drawings.Modules;

namespace Tellurian.Trains.Drawing.Model.AutoDraw;

/// <summary>An exit with its end profile found in the catalogue (or inferred).</summary>
internal sealed record ResolvedExit(string Label, ExitSide Direction, EndProfile Profile)
{
    public double PlateWidth { get; } = EndProfileAnalysis.PlateWidth(Profile);
}
