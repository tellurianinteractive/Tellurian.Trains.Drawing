# skp2module

Converts SketchUp files (`.skp`) to Module Draw module drawings (`.module.json`) on your own PC. It runs the same
recognition as the DXF import in Module Draw: outline, end plates, section dividers, work areas and tracks. With a
catalogue it also gives the end plates their end profiles where it can. Afterwards, open the drawings in Module Draw to
check them and give the end profiles that are missing.

SketchUp files can't be read in the browser, so this is a separate Windows x64 program. It needs the SketchUp C API,
`SketchUpAPI.dll`, which isn't in the repository:

- the **SketchUp C SDK** for Windows (developer.sketchup.com, download with a Trimble ID), or
- a **SketchUp installation**: `C:\Program Files\SketchUp\SketchUp <year>\SketchUpAPI.dll` is found by itself.

An API reads files of its own SketchUp version and earlier; from SDK 2021, later ones too. Use the latest SDK for files
from recent SketchUp versions.

## Use

```
dotnet run --project Tellurian.Trains.Drawing.SkpConverter -- <file.skp | root folder> [options]
dotnet publish Tellurian.Trains.Drawing.SkpConverter -c Release
```

The publish gives one `skp2module.exe` (about 4 MB) in `bin/Release/net11.0/win-x64/publish/`. It needs the .NET 11
runtime, as on the PC where the conversion is done; copy it anywhere and run `skp2module <file.skp | root folder>`.

| Option | |
|---|---|
| `--out <folder>` | Where the drawings are written, with the subfolders kept below it; beside each SketchUp file when left out. |
| `--overwrite` | Replaces drawings that exist; otherwise they are skipped. |
| `--catalogue <file>` | A Module Draw catalogue (`.catalogue.json`), such as the one downloaded from the Module Registry. The module's standard is told from the widths of its end plates, and each plate gets the end profile of that standard that fits it (see *End profiles*). Without it, no end profiles are given. |
| `--scale <n>` | The modules' scale: 87 (H0) when left out, 160 for N, 45 for 0. A circle that holds locomotives of 5–25 m at this scale (the pit up to 20 % longer), and that tracks meet, is drawn as a turntable. |
| `--sdk <path>` | `SketchUpAPI.dll` or its folder. Else the `SKETCHUP_SDK` environment variable, then beside the program, then the latest SketchUp under Program Files. |

A folder is a root: the files in it and in all its subfolders are converted, except in subfolders whose names
start with `#` (and everything below them). A folder gets a report, `skp2module-report.txt`, with what was found in each file. Exit code 0: all converted; 1: some
weren't; 2: nothing was done.

## What is read

All shown edges, also those in groups and components, placed where they are. Hidden edges, soft edges and what is
hidden or on a hidden tag are left out; text and dimensions aren't edges. Heights are dropped: a 3D model is seen from
above with everything below the top, which the report notes. The station models in `TestData/` (3D, up to 110 mm deep)
convert to the same modules as their 2D DXF exports.

A turntable is a circle that holds locomotives of 5–25 m at the scale (`--scale`) and that tracks meet. It is drawn as a
true circle with the angles where tracks meet its rim: on its regular spacing in whole degrees when most tracks follow
one (a track within 1° of it is moved onto it), otherwise at right angles to the rim. A line from the rim to a side no
other track reaches is a section divider, going on straight through the turntable to the opposite edge.

The module's name is the file's name. Each file gives one module.

## End profiles

With `--catalogue`, the module gets its standard and end profiles from the catalogue:

- **Standard**: the standard of the scale (`--scale`) whose own drawn end profiles are as wide as one or more of the end
  plates, within 6 mm, when no plate is as wide as the end profiles of another standard. In H0 today: FREMO/H0-RE (296,
  500, 546 mm) and MMM (280, 337, 480, 680 mm). A module with plates of other widths, or of two standards, gets none.
- **End profile of each plate**: of the standard's drawn end profiles, those within the plate and as wide as it whose
  tracks meet the most of the tracks that end on it. Of several, the one marked as the default for its scale, width and
  number of tracks (`isDefault`, set in the Module Registry). A track that no end profile meets may go on into a
  neighbouring module; the report says so.
- Where none fits, or several fit and not one of them is the default, the plate is left without one, and the report
  says which. Module Draw lists the plates without end profiles among a module's problems.
