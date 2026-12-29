# Ends

The *Ends* pane shows each end of the module and its end profile.

- **End A**, **End B**: choose another end profile of the module's scale, also of another standard, e.g. FREMO at one end and MMM at the other. The module is drawn again with the new end profile; the end plate keeps its width.
- **Flip** turns the end plate the other side out, so that an asymmetric end profile's high side is on the other side of the track. Only asymmetric end profiles can be flipped.
- **Rail system**: tick *Two-rail*, *Three-rail* or both for how this end is wired. It only decides which modules the end can be joined to; inside the module it is just tracks. An end wired for both fits a two-rail and a three-rail module, but a two-rail layout takes it only when it permits such modules. A new end is two-rail, or as its standard says; an end in a file saved before this setting existed shows what its end profile said.
- **Endewender**: ticked when the asymmetric end profile is on different sides of the track at the two ends. It follows when you flip an end; ticking it flips end B.

## End plates without end profiles

A module can be drawn with its end plates before it has end profiles: on the *New module* page, choose *None yet: end plates only* and give the width of the plates. A plate that no track reaches yet is listed here as **End plate 1**, **End plate 2**.

For a module where the line ends, choose *None: no end plate* for end B on the *New module* page. The module gets an end plate at end A only and a straight edge at the other end, and its tracks end at buffer stops before that edge.

Each end has a letter, A, B, C …, written at it inside the module, and listed here as e.g. **End C**. In a layout drawing, an end is called by its letter, so the letters in the drawing are those in the lists. An end plate gets its letter as soon as a track reaches it, also before it has an end profile.

- Click an end plate in the drawing to select it, and choose its end profile here. Choose *No end profile* to take it away again.
- **From upper edge** places the end profile along its plate, to fractions of a millimetre: how far the end profile's upper edge is from the module's upper edge. The upper edge is the same side of the module at both ends, the top edge when the module is drawn with its first end to the left, so you measure the same way at every end. A plate's first end profile is placed at the upper edge, at 0, and another end profile chosen in its place keeps its distance.
- An end profile may be narrower or wider than its plate. The part beyond the plate isn't drawn, and isn't checked when modules are joined in a layout drawing. A track outside the plate is reported.
- A plate without an end profile is listed among the drawing's problems until it gets one. A module converted from a SketchUp file with a catalogue already has the end profiles that fit its plates; the plates where none or several fit are left for you to give here.
- On a module whose tracks are drawn, such as one converted from a SketchUp or DXF file, an end profile you choose, add or change is placed where all its tracks meet tracks drawn to the plate that no other end profile on it meets, also turned round when that is how it fits. Only when no such place exists is it placed as described above. Tracks marked as a *Future extension* aren't matched.
- **Internal end plate**: tick it for a plate that joins a particular other module, such as the next part of a station built as several modules, without a standard end profile, often with tracks crossing it at an angle. It needs no end profile and isn't listed among the problems. In a layout drawing its joint is checked by how the tracks line up instead: as many tracks, at the same places and angles.

## Moving, widening and deleting an end plate

Click an end plate in the drawing to select it; its corners get handles.

- Drag the plate to move it along its line, or use the arrow keys. Drag one of its corners to make it wider or narrower on that side; corners snap to the outline's corners. **Plate width** makes it as wide as you type, keeping its middle. Where the outline goes on straight beside the plate, the plate stops at the corner where that line ends.
- The sides that meet the plate follow its corners, and its ends stay where the tracks reach it, so its end profiles keep their place on the tracks.
- Only a plate met by straight sides can be moved or widened; a plate between curved sides keeps its place.
- **Delete end plate**, or the Delete key, takes the selected plate and its ends away: the module's side goes straight across where it was. The tracks stay as they are drawn. A module's last end plate can't be deleted.

## Several end profiles on one plate

An end plate can carry several end profiles side by side, e.g. the line and a siding of another standard. **Add end profile** below a plate's end profiles adds one more, below the lowest, as a copy of the last one, listed as an end of its own, e.g. *End C*. Choose its end profile and give its **From upper edge**: with a 296 mm wide end profile at 0, the next one at 300 leaves 4 mm between them. Choose *No end profile* to take one away again.

The tracks of all the end profiles on a plate run through to the other end, paired in order across the module. A track without a counterpart at the other end isn't drawn; draw it by hand.

## Tracks between the end profiles

A module is drawn with its tracks straight through between the end profiles' track positions. A station's tracks seldom run so, so untick **Draw through tracks** to draw the module without them, and draw its tracks yourself. Each end profile track then gets a short straight track from the end plate, **Straight track from the ends**, 20 mm unless you change it, as the piece soldered at the end plate; its inner end, marked with a ring, is where the station's tracks are joined, and changing the length moves it with the tracks joined there. Unticking it lasts when you change or add end profiles, and it can be undone. On the *New module* page, **Operation location (station)** draws a new module that way from the start and makes it a station.

## Section dividers

When the module is drawn again, its section dividers keep their place along the track and their distance from the centre of the end plates, and its name and other properties are kept. With the tracks in the middle of the end plate, single or double track, the bends of the dividers stay as they are. When an end profile has its tracks off the centre, the bends move relative to the tracks, and you are asked before the change.

**Flip curve** in the *Edit* pane makes a curved module turn the other way; its dividers are mirrored with it.

Only modules drawn from a template can get another end profile or curve; the ends of other modules can still be flipped. Every change can be undone.
