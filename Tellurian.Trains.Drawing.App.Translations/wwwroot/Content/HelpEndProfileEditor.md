# Edit

The end profile is the shape of a module's end: its outline, the position and height of the tracks, and the screw holes. The board fitted at the end of a module is the end plate; it is cut and drilled to the end profile, and many modules share the same end profile.

Draw the end profile as seen from outside the module, with rail top at height 0 and the track centre at 0.

## Tools

- **Select**: click to select, drag to move. Shift keeps the move straight, Alt turns snapping off.
- **Upper edge**: click the points of the upper edge from left to right. Enter finishes, Backspace removes the last point and Escape cancels. With **Arcs** ticked, the next parts are arcs that continue smoothly from the part before. The new upper edge replaces the old one.
- **Track**: click where a track goes; its rail top is always at the rail-top line.
- **Screw hole**: click where a screw hole goes; it snaps to edges, other holes and the grid. A new hole is for a joint bolt. When it is selected, choose under **Used for** whether it is for a joint bolt or a guide pin, and tick **Optional** for a hole the standard recommends but doesn't require. Guide pin holes are filled grey and optional holes are drawn dotted. Only mandatory joint bolt holes count when a layout drawing checks whether two ends can be bolted together: at least two of them must line up.

The line at the bottom of the pane tells what the chosen tool does.

## Buttons

- **Undo** and **Redo**, also with Ctrl+Z and Ctrl+Y.
- **Delete** removes what is selected, also with the Delete key.
- **Mirror screw holes** copies the screw holes to the other side of the centre line, so that they are symmetric. Holes that already have a mirror image are not doubled.
- **Symmetric from left** and **Symmetric from right** make the end profile symmetric in one step, with no calculation: its centre line is put in the middle of the plate, and the plate edge, tracks and screw holes of the chosen side are mirrored to the other side, replacing what was there. Use it for an end profile that is drawn off its centre line or is a millimetre or two uneven. It can be undone.
- **Reapply holes** removes all screw and guide pin holes and adds those of the end profile chosen in **Holes from**, an end profile of the same standard. Holes that don't fit wholly within the plate are left out. It can be undone.

**Print**, in the *File* menu, prints the end profile on a landscape page with its dimensions.

## Moving around

Turn the mouse wheel to zoom in or out at the pointer, which stays in place; on a touchpad, pinch or scroll. Hold Ctrl and drag to move the drawing: the pointer becomes a hand. A Ctrl click without dragging still adds to the selection. Dragging with the middle mouse button or with Space held down moves the drawing too, and so do the scrollbars along its edges. Click the button in the drawing's upper right corner to see the whole drawing.

## Keyboard

The keys work wherever you are on the page, except while you type in a field.

- **1**–**4** choose a tool, in the order of the buttons. **0** shows the whole drawing.
- **Ctrl+Z** undoes and **Ctrl+Y** redoes (⌘ on a Mac).
- **Delete** or **Backspace** deletes what is selected.
- **Arrow keys** move what is selected 1 mm, with **Shift** 10 mm.
- **Escape** stops what you are doing: first a drag or a shape you draw, then the tool (back to Select), then the selection.
- **Ctrl**+click adds to the selection.

The arrow in the upper right corner of each pane collapses it to its heading, to focus on what you are doing, and expands it again. Collapsed panes stay so, also in the other editors.
