# Schema change log

Changes to the drawing file schemas (spec EX-7). Within a major schema version, only backward-compatible
changes are allowed: additions that older readers can ignore. Changes that aren't additions are collected in one
new version per file kind, and files of the older version are upgraded when they are opened.

## 2026-12-28 (Models packages 1.10.1): who brings a module
In hall plan (layout drawing) files; no new schema version.
- **`responsiblePerson`** on a placed module, written only when known: the name of the person who brings the module to the
  meeting and is responsible for it there. Always a person, never a group, and not necessarily an owner (`moduleOwners`).
  Older readers ignore it.

## 2026-12-28 (Models packages 1.10.0): module groups
In hall plan (layout drawing) files; no new schema version.
- **`moduleGroups`** in the layout, written only when there are any: modules that belong together under a name, each group
  with `id`, `name` and `moduleIds` (placed modules that follow each other in one line, in its order). An editor moves
  them and turns them around as one piece. Where the modules stand doesn't depend on it, so older readers can ignore it.
  A reader must accept modules that no longer follow each other, since an older version may have moved them.

## 2026-12-18 (Models packages 1.8.0): reserved areas, walking paths of modules
In hall plan (layout drawing) files; no new schema version.
- **`reservedAreas`** in a layout drawing: areas of the locality reserved for something else at the meeting, e.g. another
  layout, where the modules shouldn't stand, each with `id`, `area` (a closed path in locality coordinates), and optional
  `label` and `note`. Unlike the locality's no-go zones they are for one meeting only. Older readers ignore them.
- **`attachment`** on a walking path, written only for a path that belongs to a module: `moduleId` (the placed module) and
  either `sideIndex` (the path runs along that side of the module drawing, outside its operator spaces) or `duckUnderIndex`
  (the path goes through that duck-under area, across the track). The path's `centreLine` is still written, worked out from
  where the module stands, so readers that don't know `attachment` draw it as before.

## 2026-12-16 (Models packages 1.7.0): straight sides of curves, floating module labels
In module and hall plan files; no new schema version.
- **`curveSides`** in a module's auto-draw parameters, written only when `Straight`: the long sides of a curve run
  straight from where the curve starts to where it ends, e.g. from end-plate corner to end-plate corner, instead of
  following it. Without it they follow the curve, as before. Older readers ignore it.
- **`labelPlacement`** on a placed module in a layout drawing, written only when not `Automatic`: whether the module's
  name is written on it (`OnModule`) or in a floating label (`Floating`); automatic writes it in a floating label when it
  can't be read on the module. **`labelPosition`**, written only when the planner has moved the label: the centre of the
  floating label, in the module's coordinates. **`labelSize`** in the layout drawing's settings: the height of the name in
  floating labels, mm (100 when not given). Older readers ignore them.

## 2026-12-15 (Models packages 1.6.0): number of legs
In module and hall plan files; no new schema version.
- **`numberOfLegs`** on a module drawing, written only when given: how many legs the module stands on, of all its
  sections together. A module with fewer than three is held up by the modules joined to it, and two joined to each other
  with fewer than two each can't stand. Without it the number is estimated (`ModuleLegs`): none for a duck-under or a
  module shorter than 500 mm, otherwise four. Older readers ignore it.

## 2026-12-11 (Models packages 1.2.3): future extensions, gauges, internal end plates
In module and hall plan files; no new schema version.
- **`isFutureExtension`** on a track element, written only when true: track to be continued on a module not yet built.
  Where it ends at an end plate it needs no end profile, it isn't reported as ending off the end profile's tracks, end
  profiles aren't matched to it, and it is drawn dashed. Older readers ignore it.
- **`gauges`** on a track element, written only when given: the distances between its rails, mm, one or more for a
  mixed-gauge track sharing a rail (decision 13 of the Models repository's `CrossAppReview.md`). Without it the track is of
  the module's standard gauge. `isNarrowGauge` is still read, as the scale's first narrow gauge, and no longer set where
  gauges are given. Older readers ignore it.
- **`isInternal`** on an end plate, written only when true: the plate joins a particular other module without a standard
  end profile, such as the next part of a station built as several modules.
- **`endProfile`** of an exit is **no longer required**, and not written for an exit without one: on an internal end
  plate, or where the end profile isn't known yet. In a layout drawing such a joint is checked by how the tracks line up
  (purple when they do). This relaxes the schema: every file valid before is still valid, but a reader older than Models
  1.2.3 can't read a file with an exit without an end profile.

## 2026-12-08 (Models packages 1.1.8): numbers written rounded
No change of the schemas. Numbers in every drawing file are written rounded to four decimals, a ten-thousandth of a
millimetre or a degree, so the noise of floating-point arithmetic is left out (`250.00000000000006` is written as
`250`); the examples are written again so. Readers read them as before; a drawing read back from a file is the same as
the one written within 0.01 mm (spec NF-8).

## 2026-12-07 (Models packages 1.1.6): default end profiles
Addition only, in end profile files, catalogues, and the end profiles embedded in module and hall plan files; no new
schema version.
- **`isDefault`** on an end profile, written only when true: the end profile to choose when several of the same scale,
  plate width and number of tracks fit, such as when a drawing is converted. At most one end profile is the default for
  each scale, plate width and number of tracks. The Module Registry sets it; older readers ignore it.

## 2026-12-06 (Models packages 1.1.6): turntables
Addition only, in module and hall plan files; no new schema version.
- **`turntable`**, a new kind of track element (`"type": "turntable"`): `center` (a point), `diameter` (mm) and, for a
  turntable with fixed places for tracks, `trackAngles`: the directions from the centre where tracks meet its rim, degrees
  counter-clockwise from the module's x axis. Without `trackAngles`, tracks may meet it anywhere. Tracks meet the rim at
  right angles; it has no routes of its own and belongs to no station track. Module Draw makes it when it
  imports a drawing with a circle of a turntable's size that tracks meet, and draws it as a circle. An older reader that
  meets one doesn't know the kind and can't read the file, so such files need Models packages 1.1.6 or later; files
  without turntables are unchanged.

## 2026-12-04 (Models packages 1.1.6): slips at crossings of tracks drawn as lines
Addition only, in module and hall plan files; no new schema version.
- **`crossingSlips`** on a module's drawing: the crossings of tracks drawn as polylines that are slips, each with `at`
  (where the tracks cross), `toward` (degrees, the direction into the obtuse angle of a single slip; for a double slip
  into one of its two) and `isDouble`. The tracks stay as drawn, and a crossing without slips is a flat crossing. It is a
  list of its own, not track elements, so older readers ignore it; Module Draw writes it, empty when there are none.

## 2026-12-02 (Models packages 1.1.4): the rail system is the module end's
Addition only, in module and hall plan files; no new schema version.
- **`railSystems`** on a module's exit: what the end is wired for, `TwoRail`, `ThreeRail` or both, which decides only which
  modules it can be joined to (decision 22 of the Models repository's `CrossAppReview.md`). Module Draw writes it for every
  new exit. Missing, as in older files, means what the exit's end-profile tracks say (`railSystem` and
  `isTwoRailCompatible`), so older files keep their meaning. Older readers ignore it and still see the end profile's rail
  system.
- **`railSystem`** and **`isTwoRailCompatible`** on an end profile's track are kept and still read, but only for exits
  without `railSystems`; Module Draw no longer edits them, and end profiles are compared without them. They are to be
  removed with the next major schema version.

## 2026-12-01 (Models packages 1.1.4): straight track from the ends of a module drawn without through tracks
Addition only, in module and hall plan files; no new schema version.
- **`endTrackLength`** in a module's auto-draw parameters (`autoDraw.parameters`): with `numberOfThroughTracks` 0, how long
  the straight track is that each end profile's track gets from its end plate into the module, mm. Written only when set;
  missing means the drawer's default (Module Draw: 20 mm). Older readers ignore it; the drawn tracks are in the file anyway.

## 2026-12-01 (Models packages 1.1.4): several end profiles on one end plate
Addition only, in module and hall plan files; no new schema version.
- **`onPlateOf`** on an exit of a module's auto-draw parameters (`autoDraw.parameters.exits`): the label of the exit whose
  end plate the exit is on, beside that exit's end profile, each at its own `plateOffset`. Written only when set; missing,
  as in older files, means an exit with an end plate of its own. Older readers draw such an exit on a plate of its own
  when they redraw from the parameters; the drawn module itself, with its exits on one plate (`plateId`), is unchanged.

## 2026-11-30 (Models packages 1.1.1): a standard has no gauges
No new schema version: files of both shapes are read.
- **`gauges`** on a module standard (in catalogue, module and layout drawing files) is no longer part of the schema and is
  no longer written. Gauges are given only on the tracks of end profiles (`gauges` on an end profile's track), where a
  track can have several, e.g. a mixed standard and narrow gauge track. Files that have `gauges` on a standard are read as
  before, and the property is dropped. Older readers, for which it was optional, read the new files as standards without
  stated gauges.

## 2026-11-30 (Models packages 1.0.6): two- and three-rail tracks, and the layout's rail system
Additions only; no new schema version.
- **`isTwoRailCompatible`** on an end profile's track (every file kind that has end profiles): true for a three-rail track
  that two-rail stock can also run on, a two- and three-rail track. Written only when true; older readers see a
  three-rail track. Such a track fits a track of either rail system at a joint.
- **`railSystem`** in a layout drawing's layout block: `TwoRail` (the default when missing) or `ThreeRail`, and
  **`permitsTwoRailCompatibleModules`**: whether a two-rail layout takes modules with two- and three-rail tracks; missing
  means false. A joint whose ends the layout doesn't take is incompatible, and such modules are reported.

## 2026-11-30 (Models packages 1.0.6): end plates drawn before their end profiles
Additions only, in module and hall plan files; no new schema version.
- **`endPlates`** in a module drawing: the end plates as parts of the drawing (ModuleDrawing §4.2), each with **`id`**
  (unique in the drawing), **`pose`** (the centre of the plate on its joint face, heading out of the module) and
  **`width`**. A plate without exits has no end profile yet. Missing in older files: there each exit has a plate of
  its own, centred on it and as wide as its end profile, as before.
- **`plateId`** and **`plateOffset`** on an exit: the drawn end plate it is on, and how far its end profile's centre line
  is from the centre of the plate, in end view X (positive towards the plate's right corner, as seen from outside), mm.
  The exit's `pose` is still written. The part of an end profile beyond its plate isn't drawn and doesn't count when
  two ends are checked for fit; where two plates of different widths meet, only the stretch where both are is compared.
- **`fromPlate`** and **`toPlate`** on a side: the drawn plates it runs between; they take precedence over **`fromExit`**
  and **`toExit`**, which are now optional and left out at a plate without exits.
- **`plateWidth`** in the auto-draw parameters and **`plateOffset`** on an auto-draw exit; an auto-draw exit with an
  empty `endProfile` and no `endProfileId` is a plate without an end profile when `plateWidth` is given.

## 2026-11-30 (Models packages 1.0.1): localities in catalogues
Additions only, in catalogue files; no new schema version.
- **`localities`** in a catalogue: the localities, such as the Module Registry's meeting venues (`CatalogueLocality`), each with
  **`id`**, **`name`**, optional **`address`**, **`country`** (ISO 3166 two-letter code), **`externalReferences`** (the Registry's
  entry has `localityId`) and **`drawing`**, a locality drawing as in a locality drawing file's content, missing when the
  locality isn't drawn yet. Older readers keep the property unchanged.

## 2026-11-30 (Models packages after 0.9.4)
Additions only, in every file kind that has end profiles (end profile, module, catalogue and hall plan files); no new
schema version.
- **`kind`** on a screw hole: `JointBolt` (the default when missing) or `GuidePin`.
- **`isOptional`** on a screw hole: true for a hole the standard recommends but doesn't require; missing means false.
  Only mandatory joint bolt holes count when two ends are checked for being bolted together.
- **`dowels`** on an end profile is deprecated: files written before are read with their dowels as guide pin holes
  (`kind` `GuidePin`) after the screw holes, and `dowels` is no longer written. Older readers see guide pin holes
  as screw holes.

## Version 3 of module and hall plan files (Schedules 5.0.0, 2026-11-28)
Module and hall plan files only; end profile, catalogue and hall files stay at version 2. Version 2 files are read and
upgraded (`DrawingMigrations.ModuleToVersion3`, `HallPlanToVersion3`).
- A module no longer has **`hasNormalGauge`** and **`hasNarrowGauge`**: its gauges and rail systems are those of its
  exits' end profiles.
- A module no longer has **`isDuckunder`** and **`isEndOfLine`**: they follow from the drawing (duck-under areas, one
  exit).
- A hall plan's layout block no longer has the planner's own data (**`settings`**, **`companies`**,
  **`timetableStretches`**, **`dispatchStretches`**, **`topologyPositions`**, and on a location its timings, phone
  number, instructions, hide flags, staffing, start labels, split dispatch list and passenger interchange, and on a
  track its route); the planner keeps them. A station and an industrial area may have **`hasSignals`**.

## Version 2 (complete; released with the next release of Module Draw)
All five file kinds: end profile, module, catalogue, hall and hall plan files. Version 1 files are read and
upgraded; files are written as version 2. From here on, version 2 changes only by additions.

### 2026-11-28 (Schedules packages after 4.4.1)
Additions only.
- **`trackHeight`** on an end profile (every file kind that has end profiles): the height from the underside of the
  track, where it stands on the end plate (with or without built-in ballast), to rail top of the tracks that state
  none of their own, mm. Missing means 4 mm, so
  older files read as before. Rail top stays at Y = 0, 1300 mm above the floor, whatever the height.
- **`height`** on an end profile's track: the track's own height from its underside to rail top, mm; missing means the
  end profile's `trackHeight`.

### 2026-11-26 (Schedules packages 4.4.0)
Additions only.
- **`extendsStandardId`** on a module standard (module, catalogue and hall plan files): the id of the standard it
  extends, if any. The Module Registry's catalogue states it, and an extension is offered the end profiles of the
  standards it extends.
- **`operatesFromYear`** and **`operatesToYear`** on a company in the hall plan's layout (Schedules 4.1–4.3): the years the company operates.
- **`excludeShadowYardsFromStationTracks`** in the validation settings of the hall plan's layout (Schedules 4.2.0): shadow yards can be
  left out of the track check.

### 2026-11-23 (version 2 is complete)
Survey step 11, Schedules packages 4.0.27.
- **Version 2 files are read as they are.** Files that development builds wrote as version 2 in earlier shapes are no
  longer brought to today's shape (`UpgradeDraft` in Module Draw and the draft step of `Importers.Drawing` are gone).
- **`isSpeedEntered`** on a track stretch of the hall plan's layout (addition): whether the planner entered the speed,
  so that a newer hall plan doesn't change it.

### 2026-11-22 (the hall plan is a layout in a hall)
Survey step 8, Schedules packages 4.0.26. Hall plans are read and written by `Importers.Drawing` and `Exporters.Drawing`;
the hall plan is the shared model's `HallPlan`, and its layout the contract's `Layout`, which the planner takes.
- **New shape of `content`**: `id`, `name`, `note`, `hall`, `layout`, `anchors`, `acceptedStandards`, `preferredAddOns`,
  `settings`, `publicAreas`, `walkingPaths`, `acknowledgements`, `revision`, `revisionLog`, `externalReferences`.
- **`layout`** is the contract's layout, written with the layout's own options (default values left out): the modules
  as `modules` (`{ "id": 1, "module": { … } }`, ids of the layout), the operation locations once in `operationLocations`
  (a module refers to its location by `operationLocationId`), `lines`, `joints`, `endProfiles`, `standards`,
  `overrides`, `fitTolerances` (was `settings.fit`), `preferredStandard` (was `primaryStandard` and `scale`), and
  `sourceId` and `sourceRevision`, the hall plan's id and revision. It also carries the planner's settings.
- **Modules are referred to by their id in the layout**, a whole number, in place of their GUID: in line entries,
  joints, anchors and acknowledgements. A track of a placed module has an id of the layout's and keeps its id in the
  drawing as `sourceId` (new, also in the module schema, where it is not written).
- **`anchors`** in place of the layouts: one per main line, with `lineId`, `moduleId`, `pose`, `isLocked` and
  `dimensions` (was `anchorDimensions`). A connected group is a main line and the branches that start from it.
- Lines, public areas, walking paths and acknowledgements have whole numbers as `id`.
- `settings.rotationStep` is gone: it is a setting of the editor.
- **Hall plan files before this shape are refused**, not migrated: no released version of Module Draw made one.
- The schemas say that what is drawn is in millimetres and degrees, and track and platform lengths, centres and
  distances in metres (all file kinds).

### 2026-11-22 (the module's format in the shared model)
Survey step 6b, Schedules packages 4.0.23. Earlier files, also version 2 files written by development builds, are read
and upgraded.
- **A side refers to its exits by side and number**: `fromExit` and `toExit` are `{ "side": "Left", "number": 1 }` in
  place of exit labels, as a hall plan refers to exits. In module files and in the modules embedded in a hall plan.
- **Track elements have whole numbers as `id`**, unique within the drawing, in place of GUIDs; earlier files are
  numbered 1, 2 and so on in the order of the list.
- **A track has `isLengthEntered` and `isStubEntered`** in place of the drawing's `tracksWithEnteredLength` and
  `tracksWithEnteredStub`.
- **The standard carries its id**: `standard.id` in place of the module's `standardId`.
- New: the module's `speedLimit`, km/h of the prototype, set by the owner; left out when there is none.

### 2026-11-21 (the module in the shared model)
Modules are read and written by the Schedules packages `Importers.Drawing` and `Exporters.Drawing` (4.0.22): Module
Draw's module is the shared model's `Module`, which the planner uses too (survey step 6a).
- **A module has no `theme`**: the text is removed when an earlier file is read, until what a module's theme means is
  settled with the Module Registry.
- A module's `id`, `standardId` and `drawing` are optional in the schema, since the planner's modules have none. Module
  Draw still writes all three in a module file and in a hall plan. A drawing with nothing in it isn't written.
- The module's properties are written in another order: the shared model's first (name, owners, standard, location,
  tracks), then Module Draw's, with `id` still first and `drawing` still last.

### 2026-11-21 (the hall in the shared model)
Halls are read and written by the Schedules packages `Importers.Drawing` and `Exporters.Drawing` (4.0.19); decision 10
of `CrossAppReview.md` (an entity inside a document has an `int` id unique within it).
- **Obstacles, doors and no-go zones have whole numbers as `id`**, unique among their kind in the hall, in place of
  GUIDs. In hall files and in the hall embedded in a hall plan. Earlier files are numbered 1, 2 and so on in the order
  of each list.
- **A hall plan's `obstacleId`** (in the anchor dimensions, `first` and `second`) is the obstacle's new number.
- Files in the earlier shape are still read, also version 2 files written by development builds.

### 2026-11-21 (catalogue, standards and gauges in the shared model)
The catalogue, its standards and add-ons and the end profiles are read and written by the Schedules packages
`Importers.Drawing` and `Exporters.Drawing` (4.0.16); decisions 11 to 13 of `CrossAppReview.md`.
- **An end-profile track has `gauges`**, a list of widths in mm, in place of `gauge`: one, or more for a dual-gauge
  track. In end profile files and wherever end profiles are embedded (module files, catalogues, hall plans).
- **A standard has `gauges`**, a list with `width`, optional `name` (e.g. "H0m") and `prototypeWidth`, the normal gauge
  first, in place of `normalGauge` and `narrowGauge`.
- **A standard's `scale` is the shared model's scale** (`{ "shortName": "H0" }`) in place of its short name as text, as a
  module's `standard` already was.
- A standard's properties beyond `id`, `shortName` and `scale` are optional: `railSystem`, `railTopHeight`,
  `operatorSpaceDepth`, `trackColor` and `countries` are left out when not stated (an empty country list means every
  country, as before), and their defaults apply where they are used.
- A scale's `denominator` may have decimals (1:43.5); a scale has no gauge.
- Files in the earlier shape are still read, also version 2 files written by development builds.

### 2026-11-21 (the shared layout model 4.0)
- **The tracks of a module that is an operation location are written with the location**, as
  `operationLocation.tracks`; `module.tracks` is written only for a module of plain line. A file with the tracks on
  the module and none in its location, as development builds of version 2 wrote it, is still read: the tracks become
  the location's.
- `isSignal` is removed from every kind of location (the planner no longer has it).
- New, from the shared model, and not written in a module or hall plan file today: `controlledById` and
  `cargoServedFromId` on a location, `heldAtId` on a lock key, and `operationLocationId` on a module (used where a
  module refers to a location written elsewhere, as in a layout).
- An empty `regionIds` is no longer written.

### 2026-11-19 (the shared layout model 0.3: the kinds of location are types)
- **An operation location is one of four types**, `Station`, `SignalControlled`, `IndustrialArea` and `Other`, told
  apart by `kind`, the first property. Each has only what its kind can have: `isShadow`, `isManned`, `hasTurntable`,
  `staffPosts`, `shiftCount`, `startLabels`, `splitDispatchByDirection`, `isPassengerInterchange` and `regionIds` only
  a station, `trainsCanCross` only a signal controlled location. A `kind` written in another case (`station`), not
  first, or missing (a station) is still read.
- **What is decided for a location in a layout is part of it**, from the planner: `id`, `owner`, `phoneNumber`,
  `instructions`, `isSignal`, `hideMeets`, `hidePassings`, `lockKey` (with `name`), `timings`
  (`minimumStopMinutes`, `locoRunaroundRealMinutes`, `trainClearanceRealMinutes`), `tracks` and `externalReferences`.
  A module file leaves them as they are when a location is added; a module's tracks are `tracks` of the module.
- **A track** has `previousLocationId`, `nextLocationId` and `appliesInBothDirections`, the route through its location
  that the planner decides, and `usage` is an empty text when not given. A track made from designated track elements of
  a version 1 file is written with `isScheduled: false`, as before: a track is scheduled unless it says otherwise.
- **The types of the shared model are described once in `$defs`**, as this library's own: `OperationLocation`,
  `StationTrack`, and `SharedModuleStandard` and `SharedScale` where the name is also this library's.

### 2026-11-19 (the module of the shared layout model)
- **A module is the module of the shared layout model**, the package `Tellurian.Trains.Schedules.Model.Layouts`,
  with this library's own parts added. In a module, in its own file or embedded in a hall plan:
  - `fremoNumber` is renamed `number`.
  - `owners` (a list with `name` and `prefix`) is removed. `prefix` is a property of the module: the prefix of the
    first owner. `moduleOwners` is one text with the names of all owners, separated by a comma and a space.
  - `standard` was a reference with `id` and `name`. Its `id` is moved to `standardId`, the id of the standard in
    this library's catalogue. `standard` is now the shared model's: `shortName` (the earlier `name`) and `scale`
    with `shortName`. Its own `id`, and the `id` and `denominator` of the scale, are the Module Registry's and are
    not written by this library.
  - `scale` (a text) is removed from the module. The scale is `standard.scale.shortName`.
  - `hasFremoDesignation` and `configurationLabel` are new, from the shared model. `packageLabel` and
    `operationLocation` are where they were.
  - `name` is required, as in the shared model. It is an empty text when the module is identified by prefix and
    number only.
  - `id` is written first and `drawing` last.
- **The list of tracks is `tracks` of the module**, not `stationTracks` of the drawing. A track's `id` is a whole
  number, unique within the module, from 1; it was a GUID. `isLengthEntered` and `isStubEntered` are removed from the
  track: the drawing has `tracksWithEnteredLength` and `tracksWithEnteredStub`, two lists of track ids. A track is the
  shared model's track without additions, so it also has `keyName`.
- **The track elements of a drawing are `trackElements`**, not `tracks`. Their `stationTrackId` is the whole number
  of a track. An element that referred to a track that isn't in the list refers to none.
- **Auto-draw `parameters`:** `fremoNumber` is renamed `number`; `owners` is replaced by `prefix` and `moduleOwners`,
  as in the module; `configurationLabel` is carried again and copied to the module.
- **Enum values are written as in the code**, e.g. `Left`, `SignalControlled`, `LeftToRight`, and `Module` as the
  `kind` of the envelope, in every file kind. This follows the shared layout model. Property names are camelCase as
  before, and the `type` of a track element or a path step is unchanged (`flex`, `line`). Values in the earlier
  form, e.g. `left`, are still read, in any case; the version 2 schemas list only the values as they are written.
- **Hall files are at version 2.** Their shape is unchanged; only their enum values are written in the new form.
  `hall.v2.json` replaces `hall.v1.json`, which is kept for files that still have version 1.
- When a version 1 file is upgraded, each distinct designation of its track elements becomes a track numbered from 1
  in the order they occur. Version 2 files written by development builds before this change are read and brought to
  this shape: their tracks are numbered from 1 in the order of the list.

### 2026-11-19 (one drawing per module, operation location, hall plan lines)
- **A module has one drawing.** `module.drawing` (an object) replaces `module.variants` (a list). The drawing has no
  `id`, `name` or `isDefault`. A module that can be set up in several ways is several modules, each with a file of
  its own; only the Module Registry knows that they belong together. When a version 1 file is upgraded, the default
  variant, or else the first, becomes the drawing, and other variants are left out.
  - `measures` of a module file is one object, not a list with one item per variant.
  - The Registry's entry of a module's `externalReferences` has `moduleId` directly: the `registryModuleId` of the
    variant that became the drawing. The `variants` list of the entry, written by development builds, is gone.
  - `configurationLabel` is removed from the auto-draw `parameters`.
  - A line entry of a hall plan has no `variantId`.
- **Operation location.** A module has an optional `operationLocation`: `name`, `signature`, `countryCode` (ISO 3166-1
  alpha-2), `kind` (`station`, `signalControlled`, `industrialArea`, `other`), `isShadow`, `trainsCanCross`,
  `isChangingTrainDirectionPossible`, `hasTurntable`, `isTerminus`, `isHarbour`, `hasCargoExchange`,
  `hasPassengerExchange`, `isKeyRequired` and `centre` (metres along the main track from the left end; missing means
  the middle). A module without it is plain line. This is an addition.
- **Shared layout model.** The operation location and the properties of a track in `stationTracks` (all but `id`,
  `isLengthEntered` and `isStubEntered`) are the types of the package `Tellurian.Trains.Schedules.Model.Layouts`, which the planner,
  the Module Registry and Dispatch use too. Their names, units (metres) and meaning are that contract's, and are not
  changed here. Every module has the list of tracks, whether it is an operation location or not.
- **Hall plan lines are lists of modules that are turned or not.** A line entry has `isTurned` in place of
  `entryExit` and `exitExit`: not turned, the module's left exit joins the previous module and its right exit the
  next. For a module with three or more exits, `continuesFrom` (`side`, `number`) says which exit the line continues
  from. When a version 1 plan is upgraded, an entry is turned when it was entered at a right exit.
- **A hall plan refers to an exit by side and number**, e.g. right 2: the second exit with direction `right`, in the
  order of the module's exits. `side` and `number` replace `exitLabel` in `startAt` and `endAt` of a line and in
  `first` and `second` of a joint, and the anchor's reference point has `exit` (`side`, `number`) in place of
  `exitLabel`. Exit labels are text for the reader only; nothing in a plan depends on them.
- Auto-drawn modules have their tracks in `stationTracks` (generator version 1.2): one main, scheduled track per
  generated track, called 1, 2 and so on, with its length. This is content, not a change of the schema.
- Version 2 files written by development builds before this date are read and brought to this shape.

### 2026-11-18 (external references, owners, left and right)
- **External references.** Modules, end profiles, standards, hall plans and catalogues have an optional
  `externalReferences`: an object with one entry per system, each owned by its system and written back unchanged
  (README, "External references"). It replaces the Registry ids of version 1:
  - a variant's `registryModuleId` is moved to the module's `externalReferences.moduleRegistry.moduleId`
    (2026-11-19: of the variant that becomes the module's drawing);
  - an end profile's `registryId` is moved to `externalReferences.moduleRegistry.endProfileId`;
  - a standard's `registryId` is moved to `externalReferences.moduleRegistry.standardId`;
  - `registryModuleId` is removed from the auto-draw `parameters`.
- **Owners** have `name` and `prefix` only. `share`, `registryPersonId` and `registryGroupId` are removed, also in
  the auto-draw `parameters`, and are dropped when a version 1 file is upgraded.
- **Exit directions** are `left`, `right`, `up`, `down` and `undefined`. `west` becomes `left` and `east` becomes
  `right`, also in the auto-draw `parameters`. `up` and `down` are new. Exit labels are not changed.
- **Unknown properties are kept.** This library now writes back the properties it doesn't know, on every object
  except points and poses. This is not a change of the schemas.

### 2026-11-18 (tracks as a list)
- **A list of tracks per module.** A module's drawing has an optional `stationTracks`: the tracks as train planning
  sees them, each with `id`, `designation`, `displayOrder`, `isScheduled`, `isLockable`, `isMain`, `isStub`, `length`,
  `platformLength`, `direction` (`both`, `leftToRight`, `rightToLeft`), `speedLimit` (km/h) and `usage`.
  **`length` and `platformLength` are in metres**, as in the Module Registry and in train planning; everything else in
  a module file is still in millimetres. `isLengthEntered` and `isStubEntered` say that the user has entered the value;
  otherwise the app works `length` and `isStub` out from the drawing at every save. A module without the list is
  plain line.
- **Track elements refer to a track of the list** by `stationTrackId`, in place of their own `designation` and
  `isMainTrack`, which are removed. When a version 1 file is upgraded, each distinct designation becomes
  a track, a main track if one of its elements was, and its elements point to it. Elements without a designation get
  no track, and their `isMainTrack` is dropped.
- A turnout, crossing or double slip is shared by the tracks that meet in it and refers to one of them.
- Module standards have an optional `foulingDistance` (mm): the centre distance at which trains on two tracks pass
  each other freely. A track's `length` ends there, at the fouling point, not at the points of a turnout. When it is
  missing, the track distance of the standard's default double-track end profile is used. This is an addition.

## Version 1
Version 1 was a draft while these changes were made.

### 2026-11-18 (external references in halls)
- Halls (and the hall embedded in a hall plan) have an optional `externalReferences`, as the other kinds have in
  version 2. Readers that don't know it ignore it, so hall files stayed at version 1 with this change. (They went to
  version 2 on 2026-11-19, with the enum values written as in the code.)

### 2026-11-17 (section lines with bends)
- Internal joints (in modules, and in the modules embedded in a hall plan) have an optional `bends`: the points where
  the section line bends between `start` and `end`, in order. Missing or empty means a straight line, as before. The
  sections are cut from the module's outline by these polylines. Readers that don't know it ignore it.
- Internal joints always fit: their end profiles are never compared (spec MD-4a, EP-8).

### 2026-11-17 (module entrances)
- Doors in halls (and in the hall embedded in a hall plan) have an optional `isModuleEntrance`: true when modules can
  be carried in and out of the hall through the door (spec HA-7). Missing means false. Readers that don't know it
  ignore it.

### 2026-11-16 (module identification)
- Modules have an optional `fremoNumber` (1–9999, Registry `FremoNumber`), and owners an optional `prefix`
  (the owner's FREMO prefix, e.g. `SFjä`, Registry `FremoOwnerSignature`). The first owner's prefix and the number
  form the FREMO designation, e.g. `SFjä 0012`. Readers that don't know them ignore them.
- A module's `name` and an owner's `name` are no longer required; they may be empty. A module needs a name unless it
  has a FREMO number with the first owner's prefix. Writers still write both, as empty strings when not given.
- The auto-draw `parameters` have `fremoNumber` and `owners`.

### 2026-11-16 (end profile short name)
- End profiles have an optional `shortName`, e.g. `B96`, printed along the end plate in module drawings.
  When it is missing, the `designation` is used. Readers that don't know it ignore it.

### 2026-11-16 (exit orientation, Endewender)
- The auto-draw `parameters` of a module variant have `isEndProfileSwitcher` (the module is an *Endewender*,
  Registry flag). Readers that don't know it ignore it.
- Auto-draw generator version 1.1: an exit at the far end of the main path gets `orientation: mirrored` when its
  end profile is asymmetric, unless the module is an Endewender. The meaning of `orientation` is unchanged.
- An exit's `endProfile` may belong to another standard of the module's scale than the module's own standard.

### 2026-11-15 (file names)
- Drawing files are plain JSON files. Suggested names end with the kind and `.json`: `.endprofile.json`,
  `.module.json`, `.hall.json`, `.hallplan.json`, `.catalogue.json`. Readers identify a file by `format` and `kind`,
  not by its name. The earlier extensions (`.tdendprofile`, `.tdmodule`, `.tdhall`, `.tdhallplan`, `.tdcatalogue`)
  are still read. The content is unchanged; only the schemas' descriptions name the new file endings.

### 2026-11-15 (revision log, countries)
- End profiles, modules, halls and hall plans have a `revisionLog`: one entry per person who saved the drawing,
  with `name` and the last `date` (`yyyy-MM-dd`) they saved it, newest first. Readers that don't know it ignore it.
- Module standards have `countries`: the ISO 3166 two-letter codes of the countries the standard applies to
  (e.g. `["SE"]` for MMM-2R and MMM-3R); empty when it applies everywhere.

### 2026-11-14 (end profile plate)
- End profiles have an optional `plate`: the end plate as entered, a `start` point, `segments` of kind `line`
  (`end`), `arc` (`center`, `end`) or `fillet` (`radius`,
  optional `side`: `above` or `below`, the side of the edge its centre is on), and the `bottom`. When present, `outline` and
  `groundLine` are generated from it and still written, so readers that don't know `plate` are unaffected.

### 2026-11-14
- First version of the end profile, module and catalogue schemas, with the file envelope.
- Module files embed their end profiles and include the derived measures per variant.
- First version of the hall and hall plan schemas. Hall plans embed the hall, modules, end profiles,
  standards and overrides; module poses are computed from each layout's anchor and not stored.
