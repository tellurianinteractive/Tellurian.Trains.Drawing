namespace Tellurian.Trains.Drawing.Import.Skp.Tests;

/// <summary>
/// The SketchUp API for the tests, shared by them: the library found by <see cref="SketchUpLibrary.Find"/>. It isn't in
/// the repository and runs only on Windows x64, so the tests that need it are inconclusive without it (as in CI).
/// </summary>
internal static class TestSketchUp
{
    private static readonly Lazy<SketchUpSession?> Shared = new(() =>
        OperatingSystem.IsWindows() && SketchUpLibrary.Find() is { } library ? SketchUpSession.Open(library) : null);

    /// <summary>The session; the test is inconclusive when there is no SketchUp API.</summary>
    public static SketchUpSession Session => Shared.Value ?? throw new AssertInconclusiveException(
        $"No SketchUp API ({SketchUpLibrary.FileName}): give its folder in {SketchUpLibrary.EnvironmentVariable} or install SketchUp.");
}
