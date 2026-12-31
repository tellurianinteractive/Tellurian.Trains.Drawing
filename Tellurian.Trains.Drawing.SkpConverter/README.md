# skp2module

Converts SketchUp files (`.skp`) to Module Draw module drawings (`.module.json`) on your own PC. It runs the same
recognition as the DXF import in Module Draw: outline, end plates, section dividers, work areas and tracks. With a
catalogue it also gives the end plates their end profiles where it can. Afterwards, open the drawings in Module Draw to
check them and give the end profiles that are missing.

SketchUp files can't be read in the browser, so this is a separate program for Windows x64 PCs. It reads the files with
the SketchUp C API, `SketchUpAPI.dll`, which every **SketchUp installation** has
(`C:\Program Files\SketchUp\SketchUp <year>\SketchUpAPI.dll` is found by itself); it isn't in the repository. Without
SketchUp, the **SketchUp C SDK** for Windows (developer.sketchup.com, download with a Trimble ID) has it too. An API reads
files of its own SketchUp version and earlier; from SDK 2021, later ones too.

## Download and use

Module Draw links to the download on its *Import module* page: `downloads/skp2module-win-x64.zip` on the app's own site,
put there by CI (`.github/workflows/build-and-deploy.yml`) on every deploy, preview environments included. The zip holds
one self-contained `skp2module.exe` (about 13 MB, trimmed) that needs no .NET installed. The import page's help
(`HelpModuleImport.md` in the Translations project) is the users' guide.

- **Drop** a SketchUp file, or a folder of them, on `skp2module.exe`. It converts them, beside each file, and its window
  stays open until a key is pressed. Started with nothing, as by a double-click, it tells how to use it.
- Or run it in a command window, with the options below: `skp2module <file.skp | root folder> [options]`.

## Build from source

```
dotnet run --project Tellurian.Trains.Drawing.SkpConverter -- <file.skp | root folder> [options]
dotnet publish Tellurian.Trains.Drawing.SkpConverter -c Release
```

The publish gives the self-contained `skp2module.exe` in `bin/Release/net11.0/win-x64/publish/`, as CI does.

## Options

| Option | |
|---|---|
| `--out <folder>` | Where the drawings are written, with the subfolders kept below it; beside each SketchUp file when left out. |
| `--overwrite` | Replaces drawings that exist; otherwise they are skipped. |
| `--catalogue <file>` | A Module Draw catalogue (`.catalogue.json`), such as the one downloaded from the Module Registry. The module's standard is told from the widths of its end plates, and each plate gets the end profile of that standard that fits it (see *End profiles*). Without it, no end profiles are given. |
| `--scale <n>` | The modules' scale: 87 (H0) when left out, 160 for N, 45 for 0. A circle that holds locomotives of 5–25 m at this scale (the pit up to 20 % longer), and that tracks meet, is drawn as a turntable. |
| `--sdk <path>` | `SketchUpAPI.dll` or its folder. Else the `SKETCHUP_SDK` environment variable, then beside the program, then the latest SketchUp under Program Files. |

A folder is a root: the files in it and in all its subfolders are converted, except in subfolders whose names
start with `#` (and everything below them). The SketchUp API crashes on some files, which stops the program; run it
again and it goes on, skipping the file it crashed on (it leaves `<drawing>.module.json.converting` beside where the drawing
would be; delete it to try that file again). A folder gets a report, `skp2module-report.txt`, with what was found in each file. Exit code 0: all converted; 1: some
weren't; 2: nothing was done.

## The Module Registry's SketchUp drawings

The SketchUp drawings already in the Module Registry can be converted the same way, for the modules you may edit there:

```
skp2module --registry --out <folder> --catalogue <Registry catalogue> [--person <id> | --group <id>] [--drawn]
skp2module --upload <folder | file.module.json>
```

Both need your API key from the Registry in the environment variable `MODULE_REGISTRY_API_KEY` (for example
`setx MODULE_REGISTRY_API_KEY <key>`); it is never given on the command line.

- `--registry` downloads the SketchUp drawings of your modules (or with `--person` or `--group` those of a person or
  group whose modules you may edit) to `<folder>\skp` and writes their drawings to `<folder>`, named by the Registry's
  id and name, such as `901 Kurva 2.module.json`. Each drawing has the Registry's name, configuration label and id, and
  is converted in the module's own scale when the catalogue has it. Modules that already have a Module Draw drawing in the
  Registry are left out, unless `--drawn` is given. Nothing is uploaded.
- `--modules <file>` takes the modules from a JSON file instead of asking the Registry whose modules they are: a list
  in the format of `GET /api/modules`. A global administrator, who may edit every module, can so convert all the
  Registry's SketchUp drawings, with the list read from its database (read-only):

  ```sql
  SELECT m.Id AS id, m.FullName AS name, NULLIF(LTRIM(RTRIM(m.ConfigurationLabel)), '') AS configurationLabel,
         s.ShortName AS scale, ms.ShortName AS standard,
         CAST(CASE WHEN m.StationId IS NULL THEN 0 ELSE 1 END AS bit) AS isStation,
         CAST(CASE WHEN m.ModuleDrawingId IS NULL THEN 0 ELSE 1 END AS bit) AS hasDrawing,
         CAST(1 AS bit) AS hasSkpDrawing
  FROM dbo.Module m JOIN dbo.Scale s ON s.Id = m.ScaleId JOIN dbo.ModuleStandard ms ON ms.Id = m.StandardId
  WHERE m.SkpDrawingId IS NOT NULL
  ORDER BY m.Id
  FOR JSON PATH, INCLUDE_NULL_VALUES
  ```

  The drawings are still downloaded through the API with your key, so only those you may edit are converted.
- Open the drawings in Module Draw, check them and give the end profiles that are missing.
- `--upload` sends the drawings in the folder and its subfolders, or one file, to the modules they name in the Registry,
  which then takes the module's measures and exits from the drawing. A drawing that names no Registry module is
  skipped; the Registry refuses one whose revision isn't higher than the drawing it has.

## Line modules drawn from the Registry's measures

Many line modules have neither a drawing nor a SketchUp drawing in the Registry, but are simple enough to be drawn from
their measures (straight length, radius, angle, width, number of tracks and exits), as Module Draw auto-draws them:

```
skp2module --autodraw --out <folder> --catalogue <Registry catalogue> [--person <id> | --group <id> | --modules <file>] [--overwrite]
skp2module --upload <folder>
```

`--autodraw` takes the line modules you may edit that have neither kind of drawing (stations and modules with a SketchUp
drawing are left out: those are converted), reads each one's data from the Registry and writes its drawing to `<folder>`,
named and identified by the Registry's module as with `--registry`. Nothing is guessed, and a module is drawn only when:

- **its end profiles are known**: a registered exit keeps its end profile when the catalogue has it drawn. An exit without
  an end profile, or with one the catalogue lacks, and a module without registered exits (which gets two, or one at an end
  of line), get the default end profile (`isDefault`) of the module's standard, or of one it extends, for its number of
  through tracks. Where there are several defaults, such as MMM's single track 1F280, 1F480 and 1F680, the one as wide as
  the module (within 6 mm) is taken; a module with no width, or a width of none of them, isn't drawn. Nor is one with an
  exit whose end profile isn't drawn in the catalogue;
- **it is drawn whole**: not a turntable, a junction or a module without measures to draw it from;
- **its data agrees**: one exit on a module not flagged as end of line, two on one that is, or a number of through tracks
  other than its end profiles have, leaves it out.

The report, `autodraw-report.txt`, says for each module what end profiles it got, or why it wasn't drawn. Upload the
drawings with `--upload`. `--modules` takes the list from a file as with `--registry`; for all the Registry's modules, leave
out the `WHERE` of the query above and give `hasSkpDrawing` as `SkpDrawingId IS NOT NULL`.

## What is read

All shown edges, also those in groups and components, placed where they are. Hidden edges, soft edges and what is
hidden or on a hidden tag are left out; text and dimensions aren't edges. Heights are dropped: a 3D model is seen from
above with everything below the top, which the report notes. The station models in `TestData/` (3D, up to 110 mm deep)
convert to the same modules as their 2D DXF exports.

A turntable is a circle that holds locomotives of 5–25 m at the scale (`--scale`) and that tracks meet. It is drawn as a
true circle with the angles where tracks meet its rim: on its regular spacing in whole degrees when most tracks follow
one (a track within 1° of it is moved onto it), otherwise at right angles to the rim. A line from the rim to a side no
other track reaches is a section divider, going on straight through the turntable to the opposite edge.

A module with two end plates gets a main path, its centre line, when the plates show it: a straight when they face each
other in line, a single curve of one radius when they are at an angle and equally far from the corner the curve turns
round, or a straight and a curve when the tracks follow them. Its measures (length, straight, radius, angle, width) are
taken along it, and the Module Registry takes them on upload. Other shapes get no main path: the Registry then refers to
the drawing for the dimensions, or keeps those entered when they fit the drawn length.

The module's name is the file's name. Each file gives one module.

## End profiles

With `--catalogue`, the module gets its end profiles, and its standard, from the catalogue. Each end plate is fitted on
its own, so a module may join two standards, such as an MMM-FREMO transition with a 337 mm and a 546 mm plate:

- **End profile of each plate**: of the drawn end profiles of the scale (`--scale`), those within the plate and as wide
  as it, within 6 mm, whose tracks meet the most of the tracks that end on it; track positions must agree within 0.5 mm,
  which tells the double track gaps apart (46 mm in FREMO H0, 57 mm in MMM, both taken from the catalogue's end
  profiles). Of several, those of the standard the plate's width and track gap point to, and of them the one marked as
  the default for its scale, width and number of tracks (`isDefault`, set in the Module Registry). A track that no end
  profile meets may go on into a neighbouring module; the report says so.
- **By the track gap**: a plate as wide as no end profile, with two tracks whose gap is that of a standard's double
  track end profiles, gets the widest of those that lie within the plate and meet all its tracks. The report says so.
  Not on plates with more tracks, as of stations, where it would be a guess.
- **Standard**: the Registry's in `--registry` mode; otherwise the one standard all plates point to (by their end
  profiles, else their widths and track gaps). A module with plates of two standards gets none; give it in Module Draw.
- Where none fits, or several fit and not one of them is the default, the plate is left without one, and the report
  says which. Module Draw lists the plates without end profiles among a module's problems.
