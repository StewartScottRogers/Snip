using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Csvstat.Formatting;

/// <summary>
/// CPython 3.14's <c>repr(str)</c> (<c>unicode_repr</c> in <c>Objects/unicodeobject.c</c>): single quotes unless the
/// text holds a single quote and no double quote; the chosen quote and backslash escaped; tab, newline and carriage
/// return by name; other characters <c>str.isprintable</c> refuses as <c>\x</c>, <c>\u</c> or <c>\U</c>.
/// </summary>
internal static class PythonStringRepr
{
    /// <summary>The characters <c>repr</c> escapes by name.</summary>
    private static readonly Dictionary<int, string> NamedEscapes = new()
    {
        ['\\'] = @"\\",
        ['\t'] = @"\t",
        ['\n'] = @"\n",
        ['\r'] = @"\r",
    };

    /// <summary>Quotes <paramref name="text"/> as <c>repr</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Python's representation of it.</returns>
    public static string Repr(string text)
    {
        char quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
        StringBuilder output = new();
        output.Append(quote);
        foreach (Rune rune in text.EnumerateRunes())
        {
            output.Append(Escape(rune, quote));
        }

        return output.Append(quote).ToString();
    }

    private static string Escape(Rune rune, char quote)
    {
        if (NamedEscapes.TryGetValue(rune.Value, out string? named))
        {
            return named;
        }

        if (rune.Value == quote)
        {
            return "\\" + quote;
        }

        return IsPrintable(rune) ? rune.ToString() : HexEscape(rune);
    }

    /// <summary><c>\xhh</c>, <c>\uhhhh</c> or <c>\Uhhhhhhhh</c>, the shortest that holds the code point.</summary>
    private static string HexEscape(Rune rune) => rune.Value switch
    {
        < 0x100 => string.Create(CultureInfo.InvariantCulture, $"\\x{rune.Value:x2}"),
        < 0x10000 => string.Create(CultureInfo.InvariantCulture, $"\\u{rune.Value:x4}"),
        _ => string.Create(CultureInfo.InvariantCulture, $"\\U{rune.Value:x8}"),
    };

    /// <summary><c>Py_UNICODE_ISPRINTABLE</c>: a space, or any character outside the categories Cc, Cf, Cs, Co, Cn, Zl, Zp and Zs.</summary>
    private static bool IsPrintable(Rune rune) => rune.Value == ' ' || Rune.GetUnicodeCategory(rune) is not (
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse
        or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.SpaceSeparator);
}
