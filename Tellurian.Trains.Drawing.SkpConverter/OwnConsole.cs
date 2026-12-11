using System.Runtime.InteropServices;

namespace Tellurian.Trains.Drawing.SkpConverter;

/// <summary>
/// Whether skp2module has a console window of its own: started from Explorer, by a double-click or with files dropped on
/// it, rather than in a command window. The window then closes when it ends, so it waits for a key to let the user read
/// what it wrote.
/// </summary>
internal static partial class OwnConsole
{
    /// <summary>True when no other process, such as a command prompt, shares the console and its input is the keyboard.</summary>
    public static bool IsOwn => OperatingSystem.IsWindows() && !Console.IsInputRedirected && ConsoleProcessCount() == 1;

    /// <summary>Waits for a key when the console is the program's own; does nothing in a command window.</summary>
    public static void WaitIfOwn()
    {
        if (!IsOwn) return;
        Console.WriteLine();
        Console.WriteLine("Press a key to close.");
        Console.ReadKey(intercept: true);
    }

    private static uint ConsoleProcessCount()
    {
        var processes = new uint[2];
        return GetConsoleProcessList(processes, (uint)processes.Length);
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetConsoleProcessList(uint[] processList, uint processCount);
}
