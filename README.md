# Tellurian Trains Drawing

An *open source* progressive web app for drawing model railway **end profiles**, **modules**, **localities**
and **layouts** for module meetings, such as those of FREMO and MMM.

- **End profiles**: draw the cross-section of a module end and see whether and how two ends fit:
  bolted, clamped or not at all.
- **Modules**: draw the baseboard sections, the track plan, the exits with their end profiles,
  operator spaces, public sides and duck-under areas.
- **Locality drawings**: draw the locality a layout is set up in: walls, pillars, doors and no-go zones.
- **Layout drawings**: drag modules into a locality drawing, join them end to end, and check
  joints, clearances, walking paths and operator spaces.

The app runs entirely in the browser and works offline. Your drawings stay on your device;
you share them as files, in any way you like.

The [Module Registry](https://moduleregistry.azurewebsites.net/) is optional. It makes cooperation easier, as a common
place to share standards, end profiles, modules and localities with their drawings, but everything works without it:
every kind of drawing can be saved, shared and reused as files. All data and drawing formats are openly specified:
see the JSON Schemas and examples in [schemas/](schemas/).

#### Status
Under development. The latest release runs at https://victorious-ocean-0a8bfd603.4.azurestaticapps.net. See the [specification](docs/Specification.md) and the
[implementation plan](docs/ImplementationPlan.md).

#### Technology
Blazor WebAssembly (AOT compiled) on .NET 11, hosted as a static web app on Azure.
