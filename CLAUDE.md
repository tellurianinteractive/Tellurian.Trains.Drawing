# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Project

Progressive web app for drawing model railway **end profiles**, **modules**, **locality drawings** and **layout drawings** (all 2D). Blazor WebAssembly **standalone**, **AOT compiled** in Release, .NET 11, hosted on **Azure Static Web Apps**. No server code; data lives in the browser (IndexedDB) and is shared as JSON files.

Read these before changing behaviour:
- `docs/Specification.md` – requirements with stable IDs (CA, EP, MD, HA, HP, VA, RP, EX, AP, NF). Terminology: *locality* (the room a layout is set up in, not "hall" or "venue"), *locality drawing* (not "hall"), *layout drawing* (not "hall plan"), and *connected group* for the modules of a layout drawing that are joined to each other. A *section divider* (not "section joint") is where a module is divided into sections, so that *joint* means only where modules meet in a layout drawing; the model and file format still call it an internal joint (`internalJoints`).
- `docs/ImplementationPlan.md` – architecture, phases, traceability.

The domain follows the sibling repository **Module Registry** (`../Modules Registry App`, entities `Module`, `ModuleExit`, `ModuleEndProfile`, `ModuleStandard`, `ModuleOwnership`).

## Solution layout

`Tellurian.Trains.Drawing.slnx`. Shared settings in `Directory.Build.props` (target framework, version, analysers). This repository publishes no packages: the shared model, the drawing file format with its serialisation and the read-only view components are in the packages of the repository **Tellurian.Trains.Models** (`../Tellurian.Trains.Schedules` locally until its folder is renamed), all of one version: `Tellurian.Trains.Models.Drawings` (the drawn layout; namespaces root, `.Geometry`, `.Json` and `.Components`) and `Tellurian.Trains.Models.Layouts` (the operating layout; root and `.Json`). Dependencies run one way: `App → Components → Editing → Model → Models.Drawings → Models.Layouts`. The end profile with its parts, the catalogue (`Catalogue`, the one shared `ModuleStandard`, the suite's list of scales, add-ons, overrides, validation, and merging an imported catalogue: `StandardMerge`, `EndProfileImport`; there is no built-in catalogue, the user imports one, and tests use `TestData/sample.catalogue.json`), joint fit, the locality drawing (`LocalityDrawing` with its obstacles, doors and no-go zones, which have `int` ids), the module (the shared `Module` with its `ModuleDrawing`, exits, sides, sections, track elements, measurement and sections; exit sides are `ExitSide`) and the drawing values (`PathDrawing`, `PathCorners`, `Dimension`, `Circle`, …) are the shared model's (mutable classes for things with identity, edited with `With()`; immutable records for values). `DrawingFileSerializer` (in `.Json`) hands every file kind to the shared importer and exporter; Module Draw writes every file through `ModuleDrawFiles`, which passes its own version (`ModuleDrawVersion.Current`) as the `appVersion`. Locality drawings are written as `.locality.json` and layout drawings as `.layoutdrawing.json`; files named `.hall.json` and `.hallplan.json` (up to 0.12) and the legacy `.td*` names still open, and the `kind` in the files is still `Hall` and `HallPlan`. The layout drawing is the shared `LayoutDrawing`: its `Layout` is a `LayoutDrawingContent`, the operating `Layout` with the modules placed with `int` ids by `content.Place` (`PlacedModule`), `Lines`, `Joints`, end profiles, standards and overrides, and where it stands in its locality (`Locality`, written as `hall`, and `Anchors`, one per main line); it is written as `content.layout`, from which the planner takes `content.ToLayout()` (survey step 8). The planner's own data (settings, companies, timetable stretches, what it decides for a location) is not in a layout drawing. Gauges are given only on end-profile tracks, as a list (`EndProfileTrack.Gauges`, several for a mixed-gauge track); a standard has none. The global usings of each project (`SharedDrawingTypes.cs`) bring in the shared namespaces, with the aliases `Module`, `ModuleStandard`, `Scale` and `ExitSide`.
- Geometry – pure 2D math (poses, transforms, line/arc segments, distances), no domain knowledge – is `Tellurian.Trains.Models.Drawings.Geometry`. Change it in the Models repository, with its tests.
- `Tellurian.Trains.Drawing.Model` – what is Module Draw's own: auto-draw of modules (`AutoDraw/`: generator, templates, `ModuleRedraw`) and `ModuleDrawVersion`. Names, units (metres) and meaning of the shared types are a contract between four systems: change them in the Models repository (design in its `Documentation/ModelSurfaceAnalysis.md` and `OperationLocations.md`), never here.
- `Tellurian.Trains.Drawing.Editing` – UI-independent editor state: commands, undo/redo, scenes, snapping, tools, handles. The editor-independent parts it builds on (`Viewport`, `EndProfileSheet`, `EndProfileItem`, `LocalityDrawingItem`, `DoorSymbols`, `ModuleDimensions`, `NumberInput`, …) are in `Tellurian.Trains.Models.Drawings.Components`.
- `Tellurian.Trains.Drawing.Components` – Razor class library with the editor components (property fields, revision log, editor keyboard) and `CanvasPointerEventArgsExtensions.ToToolPointer`. The read-only views and what they draw with (`LocalityDrawingView`, `ModuleView`, `EndProfileView`, `EndProfileSheetView`, `DrawingCanvas`, the `*Content` renderers, `WorldText`, `DimensionLine`, `EmergencyExitSign`, with their CSS and `DrawingCanvas.razor.js`) are in `Tellurian.Trains.Models.Drawings` (namespace `.Components`), shared with the Module Registry (Blazor Server), so they must work in any render mode: no WebAssembly-only APIs, JS interop only after first render, read-only display without JS.
- `Tellurian.Trains.Drawing.App` – Blazor WASM PWA: shell, pages, IndexedDB storage, file access, service worker. No drawing components here.
- `Tellurian.Trains.Drawing.App.Translations` – **all** the app's texts in one place: short UI strings in `Resources/AppTexts.<language>.resx`, longer texts (information page, release notes) as Markdown in `wwwroot/Content/<Name>.<language>.md`, read through `ContentDocuments` over HTTP (`_content/Tellurian.Trains.Drawing.App.Translations/Content`). Same principle as the Timetable Planning app's `Planning.App.Translations`.
- `*.Tests` – MSTest.Sdk on Microsoft Testing Platform (version pinned in `global.json`); Components and App tests use bUnit.

Module Draw's model moved into the Models repository step by step (its `Documentation/LayoutsLayerSurvey.md` §7 and `CrossAppReview.md` §0): build new model, geometry, file format, validation and shared view code there, not here. Module auto-draw (spec MD-20) is Module Draw's (`Tellurian.Trains.Drawing.Model.AutoDraw`): the Registry does not auto-draw. The `AutoDrawRecord` a drawing stores stays in the shared model. The spatial index for selection and snapping is in Editing (`Spatial/SpatialIndex`). The tests of the file contract that need this repository's `schemas/`, `TestData/` or auto-draw (schema, migration and round-trip tests, the read-only view tests with auto-drawn modules) stay here and test the package.

## Commands

```bash
dotnet build Tellurian.Trains.Drawing.slnx
dotnet test --solution Tellurian.Trains.Drawing.slnx
dotnet run --project Tellurian.Trains.Drawing.App            # Debug, interpreter (fast)
dotnet publish Tellurian.Trains.Drawing.App -c Release        # AOT, needs the wasm-tools workload
```

## Rules

- Geometry and validation logic go in the libraries with unit tests, never in components.
- Units are millimetres and degrees. Module placements are rotated and translated, **never mirrored**; mirroring exists only for comparing end profiles.
- Heights are offsets from the standard's rail top (RÖK); 0 = standard height (normally 1300 mm).
- Use `System.Text.Json` source generation (trim/AOT safe); no reflection-based serialization.
- The module and end profile file formats are public contracts (spec EX-7): schema changes must be backward compatible within a major schema version and are logged. The JSON Schemas and examples in `schemas/` (not deployed) are generated from the code: after a deliberate change, run the Model tests (`SchemaGenerationTests`, which generate them with the package's `DrawingFileSchema`) with `TELLURIAN_UPDATE_SCHEMAS=1` and log it in `schemas/CHANGELOG.md`. The Module Registry builds its API from them.
- The Module Registry is **optional** (decided 2026-11-30): beneficial for cooperation and for sharing standards, end profiles, modules and locality data and drawings, but working without it is fully supported, because every drawing can be saved and shared as files, and the data and drawing formats are openly specified (`schemas/`). All documentation, help and UI texts present it that way, never as a requirement (spec §1).
- UI strings in English resources first; languages en, de, da, sv, nb (Tellurian.Localization). German addresses the user with "du", not "Sie": the users are hobbyists.
- Texts longer than a sentence or two, or with several paragraphs or headings, go in a Markdown document in the Translations project, not in RESX. Every document exists in all five languages (`Name.md` in English, `Name.sv.md` and so on); a test fails when one is missing.
- UI changes must be checked in a browser; the AOT Release build before releases.

- A module file is **one complete module with one drawing** (`Module.Drawing`). There are no variants here: a module that can be set up in several ways is several modules, and only the Module Registry knows that they belong together. Every module has its drawn tracks (track elements); the operation location is optional, and only an operation location has **station tracks**, the list of designated tracks with a function (decided 2026-11-21). A module of plain line is the line between operation locations and has none unless the user adds them.
- A layout drawing refers to a module's exit by side and number (`ExitPlace`: Left 1, Right 2), never by its label, and to a module by its id in the layout (`PlacedModule.Id`).

## Local NuGet Development

This repo consumes the `Tellurian.Trains.Models.*` packages, which may come from the local feed `C:\NuGets` during development. When iterating on them locally, bump the `<PackageReference Version="…" />` of both packages in `Tellurian.Trains.Drawing.Model.csproj` to the library's local patch version. CI will reject any local-only version with NU1101: the packages must be published to nuget.org before this app can ship with its changes.

Full workflow: user-level `local-nuget-development` skill.

## Release

CI (`.github/workflows/build-and-deploy.yml`) builds and tests every push and pull request. A push to `master` deploys when `<Version>` in `Directory.Build.props` has no tag `v<Version>`; it then tags and creates a GitHub release. Every release needs a section in `Tellurian.Trains.Drawing.App.Translations/wwwroot/Content/ReleaseNotes.md` (`## Release x.y.z`, `Released yyyy-MM-dd`, at least one bullet; `- Maintenance update.` for internal-only changes). Release notes are translated into every UI language: `ReleaseNotes.sv.md`, `.de.md`, `.da.md` and `.nb.md` beside it get the same releases and dates (translated headings, e.g. `## Version x.y.z`), using the app's own UI terms; a test fails when a translation is missing or out of step. The app shows the notes in the UI language, falling back to English. Pull requests from this repository get an Azure preview environment.

## Azure

Static Web App `tellurian-trains-drawing` in resource group `Tellurian.Trains` (location West Europe; Static Web Apps aren't available in North Europe). Defined in `infra/azuredeploy.json` together with the deploy identity `id-trainsdrawing-deploy`. GitHub Actions logs in with OpenID Connect (GitHub environments `production` and `preview`) and reads the deployment token at run time; no credentials are stored in GitHub. See `infra/README.md`.

## Code Review

Reviews and the definition of done follow the user-level `tellurian-review` skill, the strict baseline common to all Tellurian.Trains repos. Rules in this file add to it; where they contradict it, raise the conflict.
