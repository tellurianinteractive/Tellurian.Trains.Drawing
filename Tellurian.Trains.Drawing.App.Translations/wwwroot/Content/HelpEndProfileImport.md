# Import end profile from DXF

An end profile of your catalogue can be drawn anew from the standard's own drawing: choose the **end profile**, then **Choose DXF file**. The drawing gives the shape of the end plate, its tracks and its screw holes; the end profile keeps its designation and standard<registry>, and its Module Registry reference</registry>. Compare the result with the end profile as it is now, then press **Open in the editor**. Check it there and save it<registry>, and upload it to the Module Registry if it is the Registry's</registry>.

A drawing in DWG format is first saved as DXF, e.g. with the free ODA File Converter.

## How the drawing is read

- The **end plate** is the largest closed outline with a straight bottom. Its lines and arcs are kept as drawn. A recess in the bottom, such as a cable passage, is left out.
- **Screw holes** are circles in the plate up to 20 mm across. Larger circles and other openings, such as cable holes, are left out.
- **Tracks** come from rails drawn above the plate, when there are any; they give rail top and gauge. Without them, each raised, level stretch of the plate's top at least a sleeper wide is a track bed, and rail top is taken to be 4 mm above it. A track bed wide enough for several tracks gets them the usual distance apart, 46 mm in H0.
- Measures and text are left out.

The standard's drawing is what counts: where it differs from the end profile in your catalogue, the drawing is right.
