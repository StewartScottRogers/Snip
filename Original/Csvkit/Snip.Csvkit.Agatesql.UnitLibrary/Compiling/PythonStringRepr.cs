using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>
/// CPython 3.14's <c>repr()</c> of a <c>str</c> (<c>unicode_repr</c>), for the names and values SQLAlchemy's messages show with
/// <c>!r</c>: single quotes unless the text holds a single quote and no double quote; backslash, the chosen quote,
/// tab, newline and carriage return escaped; every other character <c>str.isprintable</c> refuses as <c>\xNN</c>,
/// <c>\uNNNN</c> or <c>\UNNNNNNNN</c>.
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
        for (int index = 0; index < text.Length; index++)
        {
            if (char.IsSurrogatePair(text, index))
            {
                int codePoint = char.ConvertToUtf32(text, index++);
                builder.Append(IsPrintable(codePoint) ? char.ConvertFromUtf32(codePoint) : $"\\U{codePoint:x8}");
            }
            else
            {
                builder.Append(Escape(text[index], quote));
            }
        }

        return builder.Append(quote).ToString();
    }

    /// <summary>The characters CPython writes as a backslash and a letter.</summary>
    private static readonly Dictionary<char, string> NamedEscapes = new() { ['\\'] = "\\\\", ['\t'] = "\\t", ['\n'] = "\\n", ['\r'] = "\\r" };

    private static readonly HashSet<UnicodeCategory> UnprintableCategories =
    [
        UnicodeCategory.Control, UnicodeCategory.Format, UnicodeCategory.Surrogate, UnicodeCategory.PrivateUse, UnicodeCategory.OtherNotAssigned,
        UnicodeCategory.LineSeparator, UnicodeCategory.ParagraphSeparator, UnicodeCategory.SpaceSeparator,
    ];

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

        if (IsPrintable(character))
        {
            return character.ToString();
        }

        return character <= '\xff' ? $"\\x{(int)character:x2}" : $"\\u{(int)character:x4}";
    }

    /// <summary>
    /// <c>Py_UNICODE_ISPRINTABLE</c> (CPython 3.14 <c>Tools/unicode/makeunicodedata.py</c>): a space, and every character
    /// outside the categories Other (<c>C*</c>) and Separator (<c>Z*</c>).
    /// </summary>
    private static bool IsPrintable(int codePoint) =>
        codePoint == ' ' || !UnprintableCategories.Contains(CharUnicodeInfo.GetUnicodeCategory(codePoint));
}
