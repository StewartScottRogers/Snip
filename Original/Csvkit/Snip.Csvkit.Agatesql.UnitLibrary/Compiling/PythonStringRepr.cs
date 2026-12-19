using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>
/// CPython 3.14's <c>repr()</c> of a <c>str</c> (<c>unicode_repr</c>), for the names SQLAlchemy's messages quote with
/// <c>!r</c>: single quotes unless the text holds a single quote and no double quote; backslash, the chosen quote,
/// tab, newline and carriage return escaped; other ASCII control characters and DEL as <c>\xNN</c>.
/// </summary>
internal static class PythonStringRepr
{
    /// <summary>Writes Python's <c>repr()</c> of <paramref name="text"/>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The quoted, escaped text.</returns>
    public static string Repr(string text)
    {
        char quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
        StringBuilder builder = new();
        builder.Append(quote);
        foreach (char character in text)
        {
            builder.Append(Escape(character, quote));
        }

        return builder.Append(quote).ToString();
    }

    /// <summary>The characters CPython writes as a backslash and a letter.</summary>
    private static readonly Dictionary<char, string> NamedEscapes = new() { ['\\'] = "\\\\", ['\t'] = "\\t", ['\n'] = "\\n", ['\r'] = "\\r" };

    private static string Escape(char character, char quote)
    {
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        if (character == quote)
        {
            return "\\" + quote;
        }

        return character is < ' ' or '\x7f' ? string.Create(CultureInfo.InvariantCulture, $"\\x{(int)character:x2}") : character.ToString();
    }
}
