# Import module from DXF

A module drawn in a CAD program can be made into a module drawing: choose the module's **standard**, then **Choose DXF file**. The drawing is read only from its lines, so how it is drawn matters. Check the result, give the end plates their end profiles and press **Create**; the module then opens in the editor like any other.

## Before you export from SketchUp

These steps give the best result:

1. **One module per file.** Hide the other modules before exporting. Where two modules are drawn together, their joint can't be told from a section divider.
2. **Top view and parallel projection**: *Camera → Standard Views → Top* and *Camera → Parallel Projection*.
3. **Wireframe**: *View → Face Style → Wireframe*. With faces shown, lines behind them, such as tracks behind text, are left out of the export.
4. **Hide what isn't the module**: text, measures, legs, buildings, rails and scenery, e.g. by putting them on a tag that you turn off. Text over the tracks is handled, but it is the most uncertain part.
5. **Export** with *File → Export → 2D Graphic*, file type *DXF*, and in its options *Full scale (1:1)* and millimetres.

## How the drawing is read

- **Tracks** are drawn as one line per track, their centre lines. Turnouts are lines meeting in a point; they are imported as straight lines as drawn, and you can draw them as turnouts afterwards.
- A track that reaches the **edge** of the module ends at an end plate; one that ends 3 mm or less from the edge counts as reaching it. A track that ends further in gets a **buffer stop**.
- **Section dividers** are straight lines across the module from edge to edge, which the tracks cross.
- An **operator space** is a closed area beside the module, sharing an edge with it, with no tracks in it. A line across it divides it into two.
- Everything outside the module and its operator spaces, such as measures, is left out, and so are closed shapes such as letters. A circle with a track through it is reported: it may be a turntable, which you draw by hand.
- The module lies as drawn, with its origin at its leftmost end plate. Turn it in the editor if the operator side should face the other way.

## End profiles

Each straight stretch of the outline where tracks reach the edge becomes an **end plate**, numbered in the drawing. The tracks without end profile are numbered too, where they reach the plate, and the tracks of the end profile chosen in the list are filled. Under **End profiles**, give each plate its end profiles:

- Only end profiles of the standard's scale whose tracks meet the tracks drawn to the plate are offered, placed where they fit. Those meeting the most tracks come first, then those within the plate. *Mirrored* means that the end profile fits only the other side out; *wider than the end plate* that it reaches beyond the plate.
- A plate can have several end profiles. **Add end profile** adds the chosen one; another one is offered for the tracks that are left.
- A track can be left without an end profile, e.g. one that continues into a module that always stands beside it.

End profiles can also be given or changed later, in the *Ends* pane of the editor.
