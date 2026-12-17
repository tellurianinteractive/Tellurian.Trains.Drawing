using Tellurian.Trains.Drawing.Editing.Input;

namespace Tellurian.Trains.Drawing.Editing.LocalityDrawings;

/// <summary>The minimum aisle width of a locality, in centimetres since 0.27.1.</summary>
public static class LocalityDrawingExtensionsForAisles
{
    extension(LocalityDrawing locality)
    {
        /// <summary>
        /// This locality drawing, or a copy of it, with a minimum aisle width that was typed in centimetres into the field that
        /// took metres (<see cref="CentimetreWidths"/>) made what was meant.
        /// </summary>
        public LocalityDrawing WithAisleWidthTypedAsCentimetres() => CentimetreWidths.IsTypedAsCentimetres(locality.MinimumAisleWidth)
            ? locality.With(l => l.MinimumAisleWidth = CentimetreWidths.Meant(l.MinimumAisleWidth))
            : locality;
    }
}
