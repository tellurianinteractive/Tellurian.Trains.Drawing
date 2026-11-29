using Tellurian.Trains.Drawing.Editing.Tools;

namespace Tellurian.Trains.Drawing.Components;

/// <summary>Pointer events of the shared drawing canvas as the editor tools take them.</summary>
public static class CanvasPointerEventArgsExtensions
{
    extension(CanvasPointerEventArgs pointerEvent)
    {
        /// <summary>The event for an editor tool, with a hit and snap reach of <paramref name="tolerance"/> millimetres.</summary>
        public ToolPointer ToToolPointer(double tolerance)
        {
            ArgumentNullException.ThrowIfNull(pointerEvent);
            return new(pointerEvent.World, tolerance)
            {
                Button = pointerEvent.Button switch { 1 => PointerButton.Middle, 2 => PointerButton.Secondary, _ => PointerButton.Primary },
                IsAdditive = pointerEvent.IsAdditive,
                IsConstrained = pointerEvent.ShiftKey,
                IsSnapSuppressed = pointerEvent.AltKey,
            };
        }
    }
}
