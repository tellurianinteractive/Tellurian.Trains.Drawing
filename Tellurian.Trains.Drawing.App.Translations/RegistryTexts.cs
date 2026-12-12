using System.Text.RegularExpressions;

namespace Tellurian.Trains.Drawing.App.Translations;

/// <summary>
/// Leaves out what texts say about the Module Registry for those who don't use it (decided 2026-12-12): without a valid API
/// key, only how to get one is told. Documents and UI texts mark it with <c>&lt;registry&gt;…&lt;/registry&gt;</c>: a word, a
/// sentence, a list item or several paragraphs.
/// </summary>
/// <param name="isShown">Whether the user uses the Registry: the settings have a valid API key.</param>
public sealed partial class RegistryTexts(Func<bool> isShown)
{
    /// <summary>Whether what is said about the Registry is shown now.</summary>
    public bool IsShown => isShown();

    /// <summary><paramref name="text"/> as it is to be shown now, without the marks.</summary>
    public string Shown(string text) => Shown(text, IsShown);

    /// <summary><paramref name="text"/> without the marks, and without what they enclose unless <paramref name="isShown"/>.</summary>
    public static string Shown(string text, bool isShown)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!text.Contains("<registry>", StringComparison.Ordinal)) return text;
        if (isShown) return text.Replace("<registry>", "", StringComparison.Ordinal).Replace("</registry>", "", StringComparison.Ordinal);
        // What is left of a line that had only such text, such as the mark of a list item or heading, goes too.
        return EmptiedLine().Replace(Marked().Replace(text, Removed), "").Replace(Removed, "", StringComparison.Ordinal).TrimEnd();
    }

    /// <summary>Stands where something was left out, until the lines that became empty are removed.</summary>
    private const string Removed = "\uE000";

    [GeneratedRegex("[ ]?<registry>.*?</registry>", RegexOptions.Singleline | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Marked();

    [GeneratedRegex("^[ ]*(?:[-*]|#+)?[ ]*\\uE000+[ ]*(?:\\r?\\n|\\z)", RegexOptions.Multiline | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EmptiedLine();
}
