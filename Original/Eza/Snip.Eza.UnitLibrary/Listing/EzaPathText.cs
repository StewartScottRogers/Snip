using System.Globalization;
using System.Text;

namespace Snip.Eza.Listing;

/// <summary>How eza 0.23.5 prints a FILE argument's path, measured from the pinned binary.</summary>
/// <remarks>
/// A file argument is printed as its parent and its file name joined with the platform's separator, trailing separators
/// and a trailing <c>.</c> dropped: <c>src/main.rs</c> is <c>src\main.rs</c> on Windows, <c>./src/.</c> is <c>.\src</c>,
/// <c>src/../a.txt</c> is <c>src/..\a.txt</c>, <c>src/</c> is <c>src</c>. A path with no parent is printed as it is.
/// </remarks>
internal static class EzaPathText
{
    /// <summary>Splits an argument into the parent eza prints before its file name, and the file name.</summary>
    /// <param name="path">The argument as given.</param>
    /// <param name="windows">Whether <c>\</c> also separates and joins with <c>\</c>.</param>
    /// <returns>The parent with its separator (empty when there is none) and the file name.</returns>
    public static (string Parent, string FileName) Split(string path, bool windows)
    {
        char[] separators = windows ? ['/', '\\'] : ['/'];
        char joiner = windows ? '\\' : '/';
        string trimmed = TrimEnd(path, separators);
        int last = trimmed.LastIndexOfAny(separators);
        if (last < 0 || last == trimmed.Length - 1)
        {
            return (string.Empty, trimmed);
        }

        string parent = trimmed[..last].TrimEnd(separators);
        string separator = parent.Length == 0 ? trimmed[..(last + 1)] : joiner.ToString();
        return (parent + separator, trimmed[(last + 1)..]);
    }

    /// <summary>Quotes a path as Rust's <c>Debug</c> does in eza's error messages: <c>"nosuch"</c>, <c>"a.txt\r"</c>.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The quoted path.</returns>
    public static string Quote(string path)
    {
        StringBuilder text = new("\"");
        foreach (char character in path)
        {
            text.Append(Escape(character));
        }

        return text.Append('"').ToString();
    }

    private static string TrimEnd(string path, char[] separators)
    {
        string trimmed = path;
        while (trimmed.Length > 1 && (separators.Contains(trimmed[^1]) || EndsWithCurrentDirectory(trimmed, separators)))
        {
            trimmed = trimmed[..^1];
        }

        return trimmed;
    }

    private static bool EndsWithCurrentDirectory(string path, char[] separators) =>
        path[^1] == '.' && separators.Contains(path[^2]);

    private static readonly Dictionary<char, string> Escapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\0'] = "\\0",
    };

    private static string Escape(char character)
    {
        if (Escapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return char.IsControl(character) ? "\\u{" + ((int)character).ToString("x", CultureInfo.InvariantCulture) + "}" : character.ToString();
    }
}
