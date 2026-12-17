using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>The shape of a walking path (HP-18), for measuring and snapping.</summary>
public static class WalkingPathExtensions
{
    extension(WalkingPath path)
    {
        /// <summary>The centre line as lines, for measuring.</summary>
        public Polyline CentrePolyline => path.CentreLine.Tessellate(Tolerance.AreaChord);

        /// <summary>Where the path starts and where each of its steps ends.</summary>
        public IEnumerable<Point> Corners => path.CentreLine.ToPath().Segments.Select(s => s.End).Prepend(path.CentreLine.Start);
    }
}
