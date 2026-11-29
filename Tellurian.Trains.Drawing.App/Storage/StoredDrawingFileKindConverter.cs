using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tellurian.Trains.Drawing.App.Storage;

/// <summary>
/// The kind of a draft or recent file as the workbench stores it: the camelCase of the kind's value in the files, e.g.
/// <c>"endProfile"</c> and, for the kinds renamed since, <c>"hall"</c> and <c>"hallPlan"</c>, so drafts and recent files
/// stored by earlier versions are read, and earlier versions read what this one stores. Read in any case.
/// </summary>
internal sealed class StoredDrawingFileKindConverter : JsonConverter<DrawingFileKind>
{
    public override DrawingFileKind Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        return DrawingFileFormat.KindOfValue(value) ?? (Enum.TryParse<DrawingFileKind>(value, ignoreCase: true, out var kind) && Enum.IsDefined(kind)
            ? kind
            : throw new JsonException($"'{value}' is not a kind of drawing file."));
    }

    public override void Write(Utf8JsonWriter writer, DrawingFileKind value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(JsonNamingPolicy.CamelCase.ConvertName(DrawingFileFormat.KindValue(value)));
    }
}
