namespace Tellurian.Trains.Drawing.Editing.EndProfiles;

/// <summary>A track's <see cref="TrackRails"/>, stored as its rail system and whether it is two-rail compatible.</summary>
public static class EndProfileTrackExtensionsForRails
{
    extension(EndProfileTrack track)
    {
        /// <summary>The track's rail system as chosen in the editor.</summary>
        public TrackRails Rails =>
            track.IsTwoAndThreeRail ? TrackRails.TwoAndThreeRail
            : track.RailSystem == RailSystem.ThreeRail ? TrackRails.ThreeRail
            : TrackRails.TwoRail;

        /// <summary>A copy of the track with the rail system <paramref name="rails"/>.</summary>
        public EndProfileTrack WithRails(TrackRails rails) => track.With(edited =>
        {
            edited.RailSystem = rails == TrackRails.TwoRail ? RailSystem.TwoRail : RailSystem.ThreeRail;
            edited.IsTwoRailCompatible = rails == TrackRails.TwoAndThreeRail;
        });
    }
}
