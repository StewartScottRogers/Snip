using System.Globalization;
using System.Text;

namespace Snip.Jq.Json.Writing;

/// <summary>
/// Writes a string as a quoted JSON string as jq-1.8.2 does (<c>jvp_dump_string</c> in
/// <c>src/jv_print.c</c>): <c>"</c> and <c>\</c> escaped, <c>\b \f \n \r \t</c> by name, every other
/// control character and DEL as <c>\u00XX</c> in lower-case hex, <c>/</c> as it is; with <c>-a</c>
/// every character past ASCII as <c>\uXXXX</c>, a surrogate pair for one past the BMP.
/// </summary>
public static class JqStringText
{
    /// <summary>Appends <paramref name="text"/>, quoted and escaped, to <paramref name="output"/>.</summary>
    /// <param name="text">The string.</param>
    /// <param name="ascii">Whether to escape every character past ASCII (<c>-a</c>).</param>
    /// <param name="output">Where to append it.</param>
    public static void AppendQuoted(string text, bool ascii, StringBuilder output)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(output);
        output.Append('"');
        foreach (Rune rune in text.EnumerateRunes())
        {
            AppendRune(rune, ascii, output);
        }

        output.Append('"');
    }

    private static readonly Dictionary<int, string> NamedEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
    };

    private static void AppendRune(Rune rune, bool ascii, StringBuilder output)
    {
        if (NamedEscapes.TryGetValue(rune.Value, out string? named))
        {
            output.Append(named);
        }
        else if (NeedsUnicodeEscape(rune.Value, ascii))
        {
            AppendEscaped(rune, output);
        }
        else
        {
            output.Append(rune.ToString());
        }
    }

    private static bool NeedsUnicodeEscape(int codePoint, bool ascii)
    {
        return codePoint < 0x20 || codePoint == 0x7F || (ascii && codePoint > 0x7F);
    }

    private static void AppendEscaped(Rune rune, StringBuilder output)
    {
        Span<char> units = stackalloc char[2];
        int count = rune.EncodeToUtf16(units);
        for (int index = 0; index < count; index++)
        {
            output.Append("\\u").Append(((int)units[index]).ToString("x4", CultureInfo.InvariantCulture));
        }
    }
}
