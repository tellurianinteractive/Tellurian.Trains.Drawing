# Track

The *Track* pane shows the selected track, drawn as a polyline: its length and its points.

- **Points**: the X and Y of each point, in millimetres from the corner chosen in **Measure from** in the *Edit* pane, the lower left one unless you choose another, counted into the module. Type them to fractions of a millimetre, or drag the points in the drawing. Click a number to select that point.
- **Add point** adds a point in the middle of the line after the selected point; move it to make the track bend. **Delete point** removes the selected point; a track keeps at least two.
- **Split** makes the track into tracks of their own, divided at every place where something meets it: its points, where other tracks branch off it, single and double slips, and where it crosses the module's outline. Not at flat crossings, where the two tracks go on. The parts stay joined end to end, so you can give them different gauges or station tracks.
- **Parallel track**: give the **c/c distance** and choose **Copy to the left** or **Copy to the right** to add a track parallel to this one, as seen going from point 1 to the last. The distance is kept along every line, at the bends too. Its ends are free, so join them as needed.
- **Gauge**: the gauges of the track, from those usual in the module's scale, e.g. H0, H0m and H0e. Tick two for a mixed-gauge track, standard and narrow gauge on three rails. Narrow gauge is drawn in a lighter tint, and a mixed-gauge track with a light line along it.
- **Future extension** marks that the track's end at the end plate isn't joined to other modules, e.g. since the module it continues on isn't built yet. The track is there and is drawn as usual, with a cross at that end. It needs no end profile there, end profiles aren't matched to it, and it doesn't count when the module is joined to another in a layout drawing.
- **Delete track** removes the track.

Right-click a track for its menu: **Split**, as above, and **Track…**, which shows this pane.

## Drawing tracks

Choose the *Track* tool and click the track's points. They snap to the ends of tracks, marked with rings, such as the inner end of the straight track from an end plate; to the points and lines of other tracks; and to the end profiles' track positions. A double-click, or Enter, finishes the track, Backspace removes the last point, and Escape abandons it.

A track that starts or ends on another track, at one of its points or between them, branches off it there: that is a turnout. When you move a point, the ends of tracks joined there follow, and a track branching off between the point and its neighbours keeps its place along that line.

Once a module has a track drawn or changed by hand, it is no longer redrawn from its template, so its end profiles and curve can't be changed in the *Ends* pane; undo brings that back.
