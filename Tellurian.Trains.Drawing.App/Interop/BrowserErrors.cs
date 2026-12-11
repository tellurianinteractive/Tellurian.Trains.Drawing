using Microsoft.JSInterop;

namespace Tellurian.Trains.Drawing.App.Interop;

/// <summary>Messages of errors raised in the browser, fit to show to the user.</summary>
public static class BrowserErrors
{
    /// <summary>
    /// The browser's message without the JavaScript stack, which Blazor appends after a line break
    /// (as "undefined" for browser errors that have none).
    /// </summary>
    public static string Message(JSException exception) => FirstLine(exception.Message);

    public static string FirstLine(string message)
    {
        var end = message.IndexOfAny(['\r', '\n']);
        return (end < 0 ? message : message[..end]).Trim();
    }
}
