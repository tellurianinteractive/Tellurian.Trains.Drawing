// The shared model of the suite (Tellurian.Trains.Models.Drawings and .Layouts), and auto-draw, which is Module Draw's.
global using Tellurian.Trains.Models.Layouts.Json;
global using Tellurian.Trains.Models.Drawings;
global using Tellurian.Trains.Models.Drawings.Json;
global using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;
global using ModuleStandard = Tellurian.Trains.Models.Drawings.ModuleStandard;
global using Scale = Tellurian.Trains.Models.Layouts.Scale;
global using static Tellurian.Trains.Models.Drawings.ModuleStandardExtensions;
global using Module = Tellurian.Trains.Models.Drawings.Module;
global using ExitSide = Tellurian.Trains.Models.Layouts.ExitSide;
global using Tellurian.Trains.Drawing.Model.AutoDraw;
// The view components and their drawing and viewing types, shared with the Module Registry.
global using Tellurian.Trains.Models.Drawings.Components;
// Module Draw's own version, written in the files it saves.
global using Tellurian.Trains.Drawing.Model;
