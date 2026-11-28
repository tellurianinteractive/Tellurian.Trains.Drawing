using System.Text.Json.Nodes;

using Tellurian.Trains.Schedules.Model.Drawings.Files;
namespace Tellurian.Trains.Drawing.Model.Files;

/// <summary>
/// The migrations from schema version 2 to 3 (schemas/CHANGELOG.md), for tests that run every kind's migration: module
/// and hall plan files no longer write a module's gauge, duck-under and end-of-line flags, which the drawing and its
/// end profiles give (Schedules 5.0.0). The shared importers (<c>Importers.Drawing</c>) have the steps these call.
/// </summary>
internal static class SchemaVersion3
{
    public static IReadOnlyList<DrawingFileMigration> Migrations { get; } =
    [
        new(DrawingFileKind.Module, 2, content =>
        {
            Tellurian.Trains.Schedules.Importers.Drawing.DrawingMigrations.ModuleToVersion3((content as JsonObject)?["module"]);
            return content;
        }),
        new(DrawingFileKind.HallPlan, 2, content =>
        {
            Tellurian.Trains.Schedules.Importers.Drawing.DrawingMigrations.HallPlanToVersion3(content);
            return content;
        }),
    ];
}
