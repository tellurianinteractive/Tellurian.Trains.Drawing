# skp2module

Converts SketchUp files (`.skp`) to Module Draw module drawings (`.module.json`) on your own PC. It runs the same
recognition as the DXF import in Module Draw: outline, end plates, section dividers, work areas and tracks. Afterwards,
open the drawings in Module Draw to check them and give the end profiles of their end plates.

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
| `--sdk <path>` | `SketchUpAPI.dll` or its folder. Else the `SKETCHUP_SDK` environment variable, then beside the program, then the latest SketchUp under Program Files. |

A folder is a root: the files in it and in all its subfolders are converted, except in subfolders whose names
start with `#` (and everything below them). A folder gets a report, `skp2module-report.txt`, with what was found in each file. Exit code 0: all converted; 1: some
weren't; 2: nothing was done.

## What is read

All shown edges, also those in groups and components, placed where they are. Hidden edges, soft edges and what is
hidden or on a hidden tag are left out; text and dimensions aren't edges. Heights are dropped: a 3D model is seen from
above with everything below the top, which the report notes. The station models in `TestData/` (3D, up to 110 mm deep)
convert to the same modules as their 2D DXF exports.

The module's name is the file's name. Each file gives one module.
