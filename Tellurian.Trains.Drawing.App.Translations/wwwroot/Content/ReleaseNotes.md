# Release Notes

## Release 0.32.2
Released 2026-12-31
- A layout drawing with several lines that aren't joined to each other opens again. Some failed to open with an error, depending on which modules had their name in a label beside them; nothing in them was lost.
- An imported module that is a straight followed by a curve, or a curve followed by a straight, gets its measures (length, straight, radius, angle and width) when its tracks follow that shape.

## Release 0.32.1
Released 2026-12-30
- When you select a track in the drawing, the panes scroll to its highlighted row in the *Tracks* pane.

## Release 0.32.0
Released 2026-12-30
- **A part of a track can be made a station track**, wherever you like, also on a long track that nothing meets and that **Split** can't divide. Choose the new tool **Track part**, or right-click the track and choose **Mark a part…**, mark where trains can stand, or type the distances, and choose the track. The rest of the track stays joined to it.
- The track selected in the drawing is highlighted in the *Tracks* pane.

## Release 0.31.1
Released 2026-12-30
- A curved module can be opened again after its sections were changed or it was drawn anew. Some were saved but then failed to open with an error; they open now as they are, with nothing lost.

## Release 0.31.0
Released 2026-12-29
- On the *New module* page, end B can be **None: no end plate**, for a module where the line ends. It is drawn with an end plate at end A only, and its tracks end at buffer stops.

## Release 0.30.1
Released 2026-12-29
- **Add end plate** in the *Outline* pane makes the selected line of the outline the end plate, from corner to corner, instead of asking for a position and a width. For a narrower plate, first add corners where it is to start and end.
- An end plate that is moved or made wider stops at the corner where its line ends, so it can no longer end up outside the module's outline.

## Release 0.30.0
Released 2026-12-28
- **Reports ▸ Modules by responsible person** replaces *Modules by owner*: it is grouped by the person who brings the modules to the meeting, who isn't always the owner. The owners are shown for each module.
- **Responsible person** can be given for each module of a layout drawing, under *Selected module*. <registry>For modules from a meeting in the Module Registry it is filled in with the participant the module is registered on; get the meeting's modules again to fill it in for those you already have.</registry>

## Release 0.29.2
Released 2026-12-28
- In Safari and Firefox, the *File* menu and its help tell how to choose the folder when a file is saved: it is a setting in the browser.

## Release 0.29.1
Released 2026-12-28
- The welcome page tells what Module Draw can do now, layout drawings and tracks on modules included, and links to a new page, *Why Module Draw?*

## Release 0.29.0
Released 2026-12-28
- **Module groups**: modules that follow each other in a line, e.g. those of a station, can be made a group with a name. Move or turn around any of them, and the whole group follows as one piece. A group has a row of its own in *Lines*, and a coloured band and its name in the drawing.
- Several modules in a layout drawing are selected with Ctrl (Cmd on a Mac) or Shift and a click, in *Lines* and in the drawing. They are taken out together, and moved and turned around as one piece when they follow each other in a line.
- **Reports ▸ Modules by owner** lists the modules placed in the layout by owner, on A4 pages to print.
- The corners of a zone have numbered handles to drag in the drawing, and a corner you click is chosen in the list of corners too. The same goes for furniture and no-go zones in a locality drawing.

## Release 0.28.4
Released 2026-12-23
- In Safari, **File ▸ Open** could wait forever after a file was chosen or the dialog was cancelled. The same correction applies wherever files are chosen, e.g. when importing.

## Release 0.28.3
Released 2026-12-18
- The text of a zone stays inside it also when the zone is shaped like an L, and is never larger than fits. The zone's area in square metres is written under it, and shown in the *Zone* pane. The locality's no-go zones show their area too.

## Release 0.28.2
Released 2026-12-18
- A zone in a layout drawing is moved by dragging it from where no module stands. Its measures can then be typed from where it is.
- While walking paths are added along the sides of the modules, another click on a side removes its path.

## Release 0.28.1
Released 2026-12-18
- **Draw ▸ Paths through duck-unders** adds a walking path through each duck-under of the modules already placed that has none, e.g. in layout drawings made before 0.28.0.

## Release 0.28.0
Released 2026-12-18
- In a layout drawing, the end letters of the modules are followed by the names of their end profiles, further in on the module. They can be switched off with **Show the end profile names** in *Properties*. The messages about ends that don't fit, and the joint and join panes, name both ends with their end profiles.
- A layout drawing has a **Draw** menu, after *Properties*, with **Walking paths** and **Zones**. The pane of what is drawn comes first in the side panel.
- **Zones** for the meeting: a *reserved area*, e.g. for another layout, and a *public area*, where visitors are permitted. They are drawn by their corners or added by measures. Their text is written as large as fits inside them, and their measures beside them, as are those of the locality's no-go zones. A module in a reserved area is an error, in a public area a warning.
- **Walking paths along the sides of the modules**: a click near a side of a module adds a path along it, outside the operator spaces. It is drawn as a strip, without a centre line, follows the module when the layout is changed, and a module joined or inserted next to it gets a path along the same side. Paths can still be drawn freely.
- A module with a **duck-under** gets a walking path through it, at right angles to the track, when it is placed. It is drawn faintly across the module too, so that it is clear where people pass under.

## Release 0.27.3
Released 2026-12-17
- Walking paths are as wide as their width in the drawing at every zoom level and when printed. They were as many screen pixels wide as their width in millimetres.
- An aisle between two modules is measured between the modules themselves, not from their operator spaces. An operator space that lies on another module, or overlaps another module's, is still pointed out.

## Release 0.27.2
Released 2026-12-17
- Maintenance update.

## Release 0.27.1
Released 2026-12-17
- <registry>When choosing *Whose modules* to work with in the Module Registry, the choice is remembered and made again the next time, also after the app has been closed. The modules last fetched for an owner are shown at once while they are fetched again, and also when the Registry can't be reached.</registry>
- The **Recent** menu starts with **Clear recent…**, which asks how many of the latest files to keep (10 unless you change it), and **Remove drafts…**, which removes the drafts that are saved, and those with unsaved changes too only when you tick that box.
- The minimum aisle width and the width of walking paths are given in centimetres, not metres. A width of 2 m or more in a saved layout drawing or locality drawing, typed in centimetres into the metre field, is read as centimetres: 80 m becomes 80 cm.
- While walking paths are drawn, the Delete key deletes the path just drawn. To choose a path and delete it with the Delete key, stop drawing first.
- In the module editor, right-click a track for its menu: **Split** divides it into tracks of their own at its points, where other tracks branch off it, at single and double slips and where it crosses the module's outline, but not at flat crossings; **Track…** shows the *Track* pane. **Split** is also in the *Track* pane. The parts stay joined, so they can be given different gauges or station tracks.

## Release 0.27.0
Released 2026-12-17
- Walking paths for the train drivers can be drawn in a layout drawing: click **Walking paths** in the top bar, then click the corners of a path. A path snaps with its side to the edges of the modules, and to other paths, so that paths are joined to each other.
- A walking path is as wide as the minimum clearance between the modules, and follows it when it is changed, unless it is given a width of its own; a path narrower than the minimum clearance is a warning in *Checks*. Click a path to change its width or label, or to delete it.

## Release 0.26.2
Released 2026-12-16
- A printed drawing fills the paper chosen when printing, e.g. A1 or A0, not only A4; in a layout drawing the tracks grow with the paper as everything else does.

## Release 0.26.1
Released 2026-12-16
- The menus in the top bar are plain texts like Start, Catalogue and Settings beside them, without arrows, and their items are plain lines, not buttons; a menu is as wide as its widest item.
- A new menu **Recent** in the top bar lists the drafts, last changed first, and the files opened lately: the drawing you worked on last, such as a layout drawing, is one choice away on every page. The recent files have moved there from the Start page.
- The **File** menu is in the top bar on every page, with **Open…** and the submenus **New** (module, end profile, locality drawing, layout drawing) and **Import** (module or end profile from DXF<registry>, modules from the Module Registry</registry>); an editor adds what concerns its drawing below them. The buttons on the Start page are gone.
- **Clear recent files** in the *Recent* menu forgets the files opened lately, without touching them.
- **Discard all drafts**, in the *Recent* menu and on the Start page, throws all drafts away at once; it asks first if some have unsaved changes.
- <registry>The Module Registry's items in the *File* menu are shown also without a valid API key, but can't be chosen until the key is accepted.</registry>
- <registry>A drawing saved in the Module Registry counts as saved, also when it was opened from a file.</registry>
- In a layout drawing, tracks are drawn one pixel wide on screen, and when printed as thin as the scale needs for the tracks of a station to be told apart, instead of making one blue band: the larger the locality, the thinner, down to about 0.08 mm.
- In a layout drawing's lists, a module is called as it is written on it: its name with its designation after it, e.g. *Tellby SFjä 7900*.

## Release 0.26.0
Released 2026-12-16
- A module's name is written on it, with its prefix and number, e.g. *SFjä 7900*, under the name instead of the owners; without a prefix the owners are under it as before. A name that would reach beyond a curved or irregular module is made smaller so that it stays on it.
- In a layout drawing, a name that can't be read on its module is written in a label beside it, with a line to the module, where it covers no module, obstacle or other label. Drag a label to where it fits best; it then follows its module. In the *Selected module* pane, **Name written** chooses between on the module, in a label, and where it fits, and **Place label anew** puts a moved label back. The text size of the labels is in the layout drawing's *Properties*.
- A curved module can be drawn with straight long sides, from end-plate corner to end-plate corner, under **Long sides** on the *New module* page. A side that comes too close to a track is noted.
- A module that isn't drawn from measures, such as a station drawn by hand or imported, has its length measured along its track from one end plate to the other, without reversing or sharp turns, and its name is centred on that track.

## Release 0.25.2
Released 2026-12-15
- In a layout drawing, a search box above the modules narrows the list to those whose name, designation, package, owners or station has every word typed, in any case and with or without accents. A module with a designation is listed by it, so "Salsborg" finds "HLin 0001 Salsborg förgrening".
- In the module editor, a selected end plate can be moved along its line by dragging it, made wider or narrower by dragging a corner or by **Plate width** in the *Ends* pane, and deleted with **Delete end plate**. The sides follow the plate's corners, and its ends stay where the tracks reach it.

## Release 0.25.1
Released 2026-12-15
- The menus *File* and *Properties* and *Undo* and *Redo* are in the blue top bar, in the order Start, File, Catalogue, Properties, Settings, and the drawing's name and whether it is saved in the browser are in the middle of it, after the menus on a narrow screen. The row under the top bar is gone, so the drawing gets more room.
- A track element that is part of no track in a module's list of tracks is no longer a problem: tracks such as sidings may be left out of the list. A track without track elements still is.

## Release 0.25.0
Released 2026-12-15
- Each editor has a menu bar above the drawing. *File* has what the *Archive* pane had, Save, Save as…, Discard draft and the rest, and *Print*. *Properties* has what you set when you start a drawing and seldom change, such as a module's name and owners or the locality a layout drawing uses. The *Archive* pane, the layout drawing's *Layout* and *Placing modules* panes and the module's *Properties* pane are gone, so the panes are for the drawing itself.
- In a layout drawing, *Undo* and *Redo* are in the menu bar, and how a chosen joint or free end fits is in a *Joining* pane, shown only then. The lines come right after the drawing, and the modules not placed after them.
- In a layout drawing a module is either in the layout or in the list of modules not placed, never in between. A module that can't be placed any more, e.g. one left alone in a line of its own or one whose end has gone from its drawing, goes back to the list of modules not placed, also in a drawing saved before. The others stay where they are. The note that a module has lost its place is gone.

## Release 0.24.1
Released 2026-12-15
- Every end of a module has a letter, A, B, C …, written at it in the module editor and in layout drawings. In a layout drawing an end is called by its letter alone, e.g. *Charlottendal, C*, so you no longer have to guess which end is meant. An end plate that a track reaches gets its letter also before it has an end profile.
- A drawing is never saved in a file of another kind of drawing, such as a layout drawing in a locality drawing's file: you are asked where to save it, with a name of its own kind.
- The release notes no longer mention changes that were later changed again.

## Release 0.24.0
Released 2026-12-15
- A module has a number of legs, in its properties. Left empty, it is estimated: none for a duck-under or a module shorter than 500 mm, otherwise four.
- In a layout drawing, two modules joined to each other that both have fewer than two legs are a warning, as they can't stand.

## Release 0.23.2
Released 2026-12-15
- In the module editor, *No end profile* is first in the list of end profiles of an end plate, where it is easy to find when you want to take one away.
- A track marked as *Future extension* is drawn as any other track, with a cross at its end at the end plate, which isn't joined to other modules.

## Release 0.23.1
Released 2026-12-14
- In a layout drawing, modules are joined at every end plate that tracks reach, also before the end plates have been given end profiles, as in a module imported from a drawing. How the tracks line up is then checked instead. Before, such a module couldn't be joined to anything.
- When a module can't be put somewhere, the message tells the actual reason.
- Modules are joined with their tracks in line, also when a track isn't in the middle of its end profile. 1F480 and 1F280, which both have the track 140 mm from one side, now fit each other; before, they were marked as not fitting and placed 100 mm wrong sideways.
- Two end profiles fit (green) when at least two screw holes line up, the landscape matches, and the tracks have the same gauge and distance centre to centre. Without the landscape the joint is yellow, and without the screw holes it needs clamps. Two equal asymmetric end profiles turned against each other are yellow.

## Release 0.23.0
Released 2026-12-14
- In a layout drawing, *Joined to* at the chosen module under *Lines* tells which end it is joined to, and you can choose any other free end, e.g. one of the three ends of a station. The module moves there at once, with what is joined to it.
- A module that is added is always joined to the line. The box for starting a separate line is apart from the others, and each line has a box of its own for adding a module last.

## Release 0.22.0
Released 2026-12-14
- In a layout drawing, the list of modules and the lists of lines are side by side, and each scrolls by itself, so that a module is dragged a short way from one to the other.
- Drag a module from its line back to the list of modules to take it out.
- The buttons for adding modules are under *Add modules*, which is folded when there are modules.

## Release 0.21.0
Released 2026-12-14
- A layout is built by lists: under *Lines*, each line and each branch has a list of its modules. Drag modules in from the list of modules, up and down, and between lines, or use the arrows. The drawing follows the lists.
- Modules can be put in any order, whether they fit or not. How each joint fits is only marked, for you to look at when you want to.
- The lists stay as you order them, and a station that is moved takes its branches along.
- In the drawing, drag a module or the anchor mark to move everything that is joined to it, and drag the round arrow at the anchor module to turn it.

## Release 0.20.0
Released 2026-12-14
- Drag a module to move everything that is joined to it. Click a joint to split it or to insert a module there. A placed module can be turned around, change places with its neighbour or be taken out.
- Every joint is marked with how it fits, and *Checks* lists what is wrong, such as modules that overlap and aisles that are too narrow.
- *Order of the modules* lists the placed modules in the order they are joined, with their branches.
- *Set-up measures* tell where to put a group of modules, measured from walls or pillars. *Print* gives the locality with all modules on one page.

## Release 0.19.0
Released 2026-12-12
- In a locality drawing, pillars, furniture and no-go zones of any shape are placed and sized exactly by typing their measures. A rectangle has a width, depth and rotation, and is placed by its centre or by the corner you have measured from the walls; any other shape has a table of its corners. Corners are numbered in the drawing.
- *Add by measures* adds a pillar, furniture or a no-go zone without clicking in the drawing.
- The table of walls shows all digits of X and Y.

## Release 0.18.0
Released 2026-12-12
- *New layout drawing…* on the start page: choose a locality drawing, and add modules from files, a ZIP archive or a folder. Select a module to correct it in the module editor, and take the changes back to the layout drawing with *Update the layout drawing*.
- <registry>In a layout drawing, *Get from a meeting…* gets all modules registered for a meeting, also those without a drawing, which you can draw. A corrected module is saved in the Module Registry and read back into the layout drawing.</registry>
- <registry>*Modules in the Module Registry…* on the start page: search for an owner, open a module’s drawing from the Registry or create a missing one, and upload it, without files in between.</registry>
- <registry>*Save in the Module Registry as…* in the *Archive* pane saves a drawing of your own as that of an end profile, module or meeting venue registered there.</registry>
- <registry>The API key in *Settings* is checked with the Module Registry when you save it. Functions and help for the Registry are shown only with a valid key.</registry>
- Two corners or points of a drawing can be in the same place, for example while you type the X and Y of a new corner one at a time; this stopped the page before. A line without length is listed in the problems list, or for an end profile under *Derived properties*, until you move or delete one of its points.

## Release 0.17.1
Released 2026-12-11
- An error in a page no longer stops the app: the page says *Something went wrong* and offers *Report the problem*. The report has the error and, if you agree, the drawing as last saved automatically. Download it and create an issue on GitHub, filled in with the error; drag the report file into it. A report is kept, also after a reload, until you delete it: the bug button in the top bar opens it.

## Release 0.17.0
Released 2026-12-11
- A module whose end profile only touches its end plate, such as two end profiles that don't both fit on one plate, opens again instead of stopping the app. The problems list tells which end has a track outside its end plate.
- On a module with drawn tracks, such as one imported from a DXF or SketchUp file, an end profile you choose, add or change for an end plate is placed where its tracks meet the tracks drawn to the plate, also turned round when that is how it fits. A 46 mm and a 57 mm double track on the same plate each get their own end profile.
- *Internal end plate* in the *Ends* pane: for a plate that joins a particular other module, such as the next part of a station built as several modules, without a standard end profile. It needs no end profile, and in a layout drawing its joint will be checked by how the tracks line up.
- *Gauge* in the *Track* pane: the gauges of a track, e.g. H0, H0m or H0e, and two for mixed-gauge track on three rails. Narrow gauge is drawn in a lighter tint.
- *Future extension* in the *Track* pane: a track to be continued on a module not yet built needs no end profile where it ends at an end plate.
- Saving a drawing whose file was changed on disk, e.g. by OneDrive, first tries again to save it in place, and asks where to save it only if that fails.
- SketchUp users can download the *skp2module* tool from the *Import module from DXF* page and drop their SketchUp files on it to get module drawings.
- The page title is in the language you have chosen, also on pages that had none, and the page for an unknown address is translated.

## Release 0.16.3
Released 2026-12-11
- Saving a drawing whose file was changed on disk since it was opened no longer fails: the app asks where to save it instead. File error messages no longer end with "undefined".

## Release 0.16.2
Released 2026-12-11
- Maintenance update.

## Release 0.16.1
Released 2026-12-08
- The radius and angle of a curved module are written under the track, turned like the module's name, so they no longer cover the name and owner.
- Drawings are saved with numbers rounded to four decimals, so 499.99999999999994 mm is saved as 500. Files open as before, and an end profile imported from a file saved by this version is not taken for a change of the one in your catalogue.

## Release 0.16.0
Released 2026-12-07
- *Import end profile from DXF…* on the start page draws an end profile of your catalogue anew from the standard's drawing, saved as a DXF file: the shape of the end plate with its arcs, its tracks and its screw holes. <registry>The end profile keeps its designation, standard and Module Registry reference, and the page shows it beside the end profile as it is now. Open it in the editor to check it, and upload it to the Module Registry from there, also to replace a drawing the Registry already has.</registry>

## Release 0.15.0
Released 2026-12-07
- *Import module from DXF…* on the start page makes a module drawing from a module drawn in a CAD program, such as SketchUp, and saved as a DXF file: its outline, end plates, sections, work areas and tracks. Each end plate then gets its end profiles, chosen from those of the standard that fit the tracks drawn to it.
- Where two tracks cross, select the crossing and choose in the *Crossing* pane whether it is a flat crossing, a *Single slip* or a *Double slip*; *Other side* moves a single slip to the other obtuse angle. Slips are drawn as bars beside the tracks.
- Turntables: an imported circle of a turntable's size that tracks meet is drawn as a turntable. Select it to change its *Diameter* and *Track angles*, or drag its rim to move it; tracks end on its rim at right angles.
- *Show end profiles* in the *Edit* pane draws each end profile beside its end plate, as seen from outside the module, and *End profile missing* beside each plate without one, also when printed, so the drawing can be sent to the module's owner to confirm or correct.
- An end plate without an end profile is listed in the problems list until it gets one.

## Release 0.14.0
Released 2026-12-02
- Tracks of a module are drawn with the *Track* tool, point by point, as lines between points. Points snap to the ends of tracks, to points and lines of other tracks and to the end profiles' track positions; double-click or Enter finishes the track. A track that starts or ends on another track, also between its points, branches off it as a turnout.
- The *Track* pane lists the selected track's points, to tenths of a millimetre, where points can be typed, added and deleted. Points can also be dragged in the drawing; tracks joined there follow.
- *Parallel track* in the *Track* pane copies the selected track to the left or right at a given c/c distance, kept also at the bends.
- *Snap grid* and *Measure from* in the *Edit* pane: points snap to a grid of the chosen spacing, and positions are typed and shown in millimetres from a corner of the module, the lower left one unless you choose another.
- The outline of a module is drawn as any polygon with the *Outline* tool and pane: add corners, drag or type them, and delete them. *Add end plate* puts an end plate on any straight side, also an angled one.
- In the *Ends* pane, end profiles are placed *From upper edge*, the same measure at both ends, and several end profiles can sit on one plate with *Add end profile*.
- A station module can be made without through tracks: choose *Operation location* on the *New module* page, or untick *Draw through tracks* in the *Ends* pane. Each end profile track then gets a short *Straight track from the ends* (20 mm unless you change it), whose inner end is where the station's tracks are joined.
- The *Track plan* pane shows the total length of the module's tracks. The tracks are checked: turnouts that can't be built, tracks that end at an end plate off the end profile's tracks, and end profile tracks with no track joined, e.g. *End B, upper track has no track connected*. Problems are listed in the problems list and marked in the drawing.
- A module whose tracks or outline you have drawn by hand is no longer redrawn from its template.
- The rail system belongs to each end of a module, not to the end profile: in the *Ends* pane, tick *Two-rail*, *Three-rail* or both for how the end is wired. Ends in older files keep what their end profile said.
- The end profile editor can make a profile *Symmetric from left* or *Symmetric from right*.
- Every pane can be collapsed to its heading with the arrow in its upper right corner, and stays collapsed, also in the other editors. A warning sign on a pane tells that there is something to fix in it.
- A loading ring shows while your work is restored when the app starts.

## Release 0.13.1
Released 2026-12-01
- In the end profile editor, *Measure from* *Rail top and centre line* measures sideways from the middle of the plate as it is now, so the centre stays in the middle after one side of the plate is widened. Heights are still from rail top.
- *Reapply holes* in the *Edit* pane of the end profile editor removes all screw and guide pin holes and adds those of the end profile chosen in *Holes from*, an end profile of the same standard. Holes that don't fit wholly within the plate are left out.
- The divider between the drawing and the panes in the editors can be dragged, or moved with the arrow keys, to give the panes more or less width; double-click goes back to the standard width. The width is remembered, and with more width the panes stack in columns, so there is less to scroll.
- A new app icon.

## Release 0.13.0
Released 2026-11-30
- The *Catalogue* page has tabs for *Standards* (each with its add-ons below it), *End profiles* (with overrides) and *Localities*, and lists everything by scale (the largest first), then standard, then end profile or locality, as do the lists to choose from elsewhere.
- <registry>*Fetch from the Module Registry* imports at once, without a preview to choose from: the Registry is the truth, and errors are corrected there.</registry>
- *Storage in this browser* is now on the welcome page instead of in *Settings*, since it concerns all your data in the browser: drafts, recent files, catalogue and settings.
- <registry>The catalogue has *Localities*: *Fetch from the Module Registry* also brings in the meeting venues in the country in *Settings*, with their locality drawings. *Create drawing* draws a venue that has no drawing yet, keeping its name, address and Registry reference.</registry>
- <registry>A locality drawing can be saved in your catalogue with *Save to my catalogue*, and a drawing of one of the Registry's venues uploaded with *Upload to the Module Registry*, if the Registry allows you to edit the venue.</registry>
- A screw hole in an end profile is for a *joint bolt* or a *guide pin*, and can be marked *optional* when the standard recommends it but doesn't require it. Guide pin holes are filled grey and optional holes drawn dotted. Dowels in earlier files open as guide pin holes.
- A layout drawing counts only mandatory joint bolt holes when it checks whether two ends can be bolted together, and two holes that line up are now enough (earlier three).
- Locality drawings are saved as *.locality.json* and layout drawings as *.layoutdrawing.json*. Files named *.hall.json* or *.hallplan.json* (up to version 0.12) still open, and are saved under the new name.
- Every file Module Draw saves carries the version of Module Draw that saved it.
- The shared model, file format and drawing views now come from the Tellurian.Trains.Models packages, shared with the other Tellurian Trains apps. Files are read and written as before.
- An end profile or locality drawing saved with *Save as…* under a new designation or name becomes a new end profile or locality drawing with an id of its own, and both appear under recent files. <registry>The original file is left as it was, and the Module Registry gets the new one as a new end profile or locality drawing.</registry> Modules keep their id.
- A module can be drawn with its end plates before it has end profiles: on the *New module* page, choose *None yet: end plates only* and give the width of the plates. In the module editor, click an end plate and choose its end profile in the *Ends* pane. An end profile may be narrower or wider than its plate: the part beyond the plate isn't drawn and isn't checked when modules are joined in a layout drawing.
- Another end profile at an end keeps the width of the end plate; earlier the module got the width of the new end profile.
- A track of an end profile is *Two-rail*, *Three-rail* or *Two- and three-rail*: a three-rail track that two-rail stock can also run on. A layout drawing is two-rail unless it says three-rail, and a two-rail layout takes two- and three-rail modules only when it permits them. Joints check the rail systems of both ends against the layout, and modules that don't suit the layout's rail system are reported.
- The menu bar stays at the top of the window when you scroll a long page.

## Release 0.12.0
Released 2026-11-28
- The end profile editor gives the *Track height*, and for each track its *Height from underside of track*, instead of the plate's edges below rail top. Changing the track height moves the part of the plate the track rests on.
- The end profile editor warns about tracks that overlap (except a dual-gauge track sharing a rail), screw holes that overlap each other or a track, and a track that doesn't rest on the plate.
- <registry>When the Module Registry can't be reached, the message tells why: no network, the browser blocked the answer, no answer in time, or an error from the Registry.</registry>
- <registry>When importing end profiles, a newer version of a profile you already have is ticked from the start, and profiles from the Module Registry are always updated from it.</registry>
- A new version of the file format, shared with the other Tellurian Trains apps: whether a module has a duck-under, is an end of line and which gauges it has are worked out from the drawing instead of being stored. Files from earlier versions are read as before.

## Release 0.11.1
Released 2026-11-26
- Buttons that read or save data show a spinner while they work, and the page's other such buttons wait until they are done.
- <registry>Standards from the Module Registry merge with yours of the same name, so the catalogue never has two standards with the same name. The Registry's data takes precedence.</registry>
- <registry>A standard that extends another, e.g. from the Module Registry, offers the end profiles of the standard it extends.</registry>
- A standard in your catalogue has only a short name, a scale and countries; the gauge is given for each track in the end profiles. <registry>After fetching from the Module Registry, its standards are no longer listed as problems.</registry>
- A new end profile suggests the gauge of the standard's existing end profiles.

## Release 0.11.0
Released 2026-11-26
- <registry>*Fetch from the Module Registry* on the *Catalogue* page brings in the Registry's standards and end profiles for your scale and country, to choose from as when you import a catalogue file.</registry>
- <registry>End profiles the Registry has no drawing of are marked *no drawing*. *Create drawing* draws one from the template, keeping its designation and Registry reference; until then it can't be used on a module.</registry>
- <registry>An end profile you have drawn yourself, with the same designation, standard and scale as one the Registry has no drawing of, becomes the Registry's when you fetch: it keeps your drawing, and modules that use it are moved to it when you open them.</registry>
- <registry>*Upload to the Module Registry* in the *Archive* pane saves an end profile drawing in the Registry as a new revision. It needs your API key in *Settings*, and the Registry must allow you to manage end profiles.</registry>

## Release 0.10.0
Released 2026-11-24
- The app has no catalogue of its own any more: the catalogue is yours. Import a catalogue file (.catalogue.json) on the *Catalogue* page, e.g. one from your club; it brings its scales, standards, add-ons and compatibility overrides with the end profiles you choose. Every entry can be edited and deleted.
- End profiles in a module that your catalogue lacks are listed in the *Archive* pane, where you can save them to the catalogue.
- Module editor, *Sections* pane: *Number of sections* divides the module into sections of the same length along the track, on a curve also of the same angle. *Make equal* evens out the sections the module has. A section divider on a curve can also be placed by its *Angle from the start of the curve*.
- Only an operation location has tracks in the *Tracks* pane; a module of plain line gets none unless you add them. The designation of each track is written in the drawing.
- Under a title with a prefix, which already tells who owns the module, the owners' names are left out.
- Keyboard shortcuts work wherever you are on the page in every editor, except while you type in a field: 1–9 choose a tool, 0 fits the drawing, Ctrl+Z and Ctrl+Y undo and redo, Delete deletes, the arrow keys move the selection 1 mm (10 mm with Shift) and Escape stops. The help of each editor lists them.
- A new version of the file format, shared with the other Tellurian Trains apps. Files from earlier versions are read as before and saved in the new version.
- A drawing that can't be read tells why, instead of stopping the editor.
- After *Flip curve*, the view is fitted to the whole module again.

## Release 0.9.0
Released 2026-11-18
- Module editor: a new *Ends* pane. Give end A or end B another end profile of the module's scale, and the module is drawn again with it. *Flip* turns an asymmetric end profile's plate the other side out; *Endewender* follows by itself.
- *Flip curve* in the *Edit* pane makes a curved module turn the other way. Section dividers keep their place along the track; with tracks off the centre of the end plate, you are asked first, since their bends move.
- When you open a module, end profiles that have changed in your catalogue are updated in it. The *Archive* pane tells which; save the module to keep them in its file.
- The title of an end profile drawing leaves out words that are repeated, e.g. *FREMO/H0-RE B96L* instead of *FREMO/H0-RE H0 FREMO H0 B96L*.
- Help: a *?* on the start page, the catalogue, the settings and every pane of the editors opens help about it, and many fields have a hint below them.
- The texts say *end profile* throughout, not *plate*; the help explains how the end profile relates to the board at the module's end.
- The information page tells what this pre-release can do now, and what isn't ready yet.

## Release 0.8.0
Released 2026-11-17
- Module editor: divide a module into sections. Choose *Section divider* and click where the module is divided; a straight section divider is added across the track there. Sections don't have to be equally long, and their lengths along the track are shown.
- Select a section divider to type its exact distance from the start along the track, or the exact position of each of its points. Add points to make the section divider bend, and drag section dividers and points in the drawing; the ends stay on the module's edge.
- Sections always fit each other; end profiles are compared only where modules meet in a layout drawing.
- The module's identification is changed beside the drawing and can be undone.

## Release 0.7.2
Released 2026-11-17
- *Settings* tells how to make the browser you use keep your settings and drafts, e.g. as an exception in Firefox's privacy settings, with this site's address to copy.
- Export your settings and language to a file, and import them again if the browser has forgotten them, or in another browser.
- The information page tells where your settings and drafts are kept.

## Release 0.7.1
Released 2026-11-17
- The app asks the browser to keep your settings and drafts as soon as it starts. *Settings* shows whether the browser keeps them, and can ask it again.

## Release 0.7.0
Released 2026-11-17
- Locality drawing editor: *New locality drawing…* on the start page starts from a rectangle. Draw other walls, drag corners and walls, or type the corners, wall lengths and arcs in the *Walls* pane. Its measures are in metres; you can also type e.g. 450 mm.
- Add round and square pillars, furniture, doors, emergency exits and no-go zones. Select an item to resize it with its handles, and drag inside it to move it. A snap grid, 0.1 m unless you choose another, makes rectangles easy to draw.
- Doors stay in their wall. A selected door shows its distances from the corners to the opening, which you can also type.
- Mark the doors through which modules can be carried in and out; they get a blue double arrow. Emergency exits are green, with an emergency exit sign pointing towards the exit. Labels are always readable on top.
- The locality drawing shows its floor area and its effective floor area: without pillars, furniture, the areas kept free in front of doors and no-go zones.
- *Print* prints the locality drawing on a landscape page, with its size and floor areas in the middle.
- Numbers are shown and typed the way your language writes them, e.g. 12,5 in Swedish and 12.5 in English.
- A button in the upper right corner of every drawing fits the whole drawing in view again, also for module drawings.

## Release 0.6.0
Released 2026-11-16
- New module: end B can have another end profile than end A, also of another standard of the same scale, e.g. FREMO at one end and MMM at the other. Mark the module as an Endewender when an asymmetric end profile changes side. An asymmetric end profile, such as FREMO-H0-B96, is now mirrored at end B, so that its high side stays on the same side of the track and two such modules fit without mismatch.
- Module drawings show the kind of end profile the way DWG and SKP drawings do: the form of the end profile is folded into the module at each end, dark where the profile is above rail top and light where it is below. The end profile's name is written along each end, inside the module.
- End profiles have a short name, e.g. *B96*, shown in module drawings. Without one, the designation is shown.
- Module drawings fill the window, with the file actions beside them, and can be printed: *Print* prints the drawing alone with the module's name, fitted to a landscape page.
- A module is identified by the owner's FREMO prefix and a FREMO number, e.g. *SFjä 012*, by a name, or by both. A FREMO number needs the prefix; without one, the module needs a name. The owner's full name can be given too; it may be someone other than you. Enter them in *New module*, and change them in the *Properties* pane beside the module drawing. The app shows the FREMO designation with the name.
- The module's FREMO designation, e.g. *SFjä 7900*, or else its name, is written on the module, with the owner's name in smaller text under it. It runs along the track, centred between the ends, above the track as you read it.

## Release 0.5.0
Released 2026-11-15
- Drawings are saved as plain JSON files, named after the kind, e.g. *Station Nord.module.json* or *FREMO-H0-B96.endprofile.json*. They open in any JSON editor. Files saved with the earlier extensions (.tdmodule, .tdendprofile and so on) still open.
- Open and import accept any JSON file; the app reads the kind from the content. Other JSON files in a folder or ZIP archive are skipped.
- Scale setting: choose the scale you work in, and only standards and end profiles of that scale are offered, together with your country.

## Release 0.4.0
Released 2026-11-15
- <registry>Settings page, under Settings in the top menu: your user name, the country you work in, and your Module Registry API key. Settings are kept in your browser, also after updates, and are never saved in files.</registry>
- Revision log: when you save a drawing, your user name and the date are recorded in it, one entry per person with the last date. The log is shown in the properties panel. Without a user name nothing is recorded, and the problems indicator shows a warning.
- Standards that apply only in some countries, such as MMM in Sweden, are offered only when you choose one of those countries in the settings; their add-ons and end profiles likewise. Drawings that use them open as usual. Your own standards can name their countries.
- The start page no longer shows the version number; it is in the top bar.

## Release 0.3.0
Released 2026-11-15
- The information page is now the first page, with the sections General and Browser support. The start page with drafts and recent files is under Start in the top menu.
- Release notes in the app: click the bullhorn next to the version number. They are shown in your language.
- Problems indicator in the top bar: a green check, or a red sign with the number of problems in your own catalogue entries (standards, add-ons and compatibility overrides). Click a problem to open the entry and correct it.
- Choose the language with flags in the top bar.
- The app has a name in each language: Module Draw, Modulritaren, Modulzeichner and Modultegneren.
- German texts address you with "du".
- Icons also work offline.

## Release 0.2.0
Released 2026-11-15
- First public pre-release, for trying out. The app is now called **Module Draw**.
- An information page when the app starts, also opened from "Module Draw" in the top menu.
- End profile editor: draw the end profile's upper edge from a dimensioned drawing with lines, arcs and fillets (with the side of the fillet's centre), place tracks and screw holes, with automatic dimensions measured from rail top or the end profile's lower left corner.
- Print an end profile on a landscape A4 page, with paper-sized dimensions and the title "Standard Scale Designation".
- Create modules from templates, with a wait message while the module is drawn, and view end profiles, modules and locality drawings.
- Catalogue of standards and end profiles with your own standards, add-ons and overrides; import end profiles from files.
- Resume work: Save, Edit and Discard buttons for each draft. Drafts are saved automatically in your browser; save your drawings to files to keep and share them.
- Works offline and can be installed as an app; texts in English, Swedish, German, Danish and Norwegian.

## Release 0.1.0
Released 2026-11-13
- First deployment of the app skeleton: installable and works offline.
