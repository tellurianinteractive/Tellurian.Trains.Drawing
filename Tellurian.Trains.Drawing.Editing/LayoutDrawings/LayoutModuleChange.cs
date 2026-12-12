namespace Tellurian.Trains.Drawing.Editing.LayoutDrawings;

/// <summary>What became of a module file taken into a layout drawing (<see cref="LayoutModules"/>).</summary>
public enum LayoutModuleChange
{
    /// <summary>The module wasn't in the layout drawing, and is now.</summary>
    Added,

    /// <summary>The layout drawing had the module, which now is as in the file; its place in the layout is kept.</summary>
    Updated,

    /// <summary>Not taken in: the module is of another scale than the layout.</summary>
    OtherScale,

    /// <summary>
    /// Not taken in: the layout drawing has the module from the Module Registry, which is the source of what it looks
    /// like. It is changed there, and then read back.
    /// </summary>
    IsFromRegistry,
}
