namespace Tellurian.Trains.Drawing.Import.Skp.Native;

/// <summary>The result of a SketchUp API function (<c>SUResult</c>), in the API's order.</summary>
internal enum SUResult
{
    None,
    NullPointerInput,
    InvalidInput,
    NullPointerOutput,
    InvalidOutput,
    OverwriteValid,
    Generic,
    Serialization,
    OutOfRange,
    NoData,
    InsufficientSize,
    UnknownException,
    ModelInvalid,
    ModelVersion,
    LayerLocked,
    Duplicate,
    PartialSuccess,
    Unsupported,
    InvalidArgument,
}
