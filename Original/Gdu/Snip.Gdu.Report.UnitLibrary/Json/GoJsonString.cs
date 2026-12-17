using System.Globalization;
using System.Text;

namespace Snip.Gdu.Report.Json;

/// <summary>Writes a string as Go's json.Marshal does: quoted, with <c>&lt;</c>, <c>&gt;</c>, <c>&amp;</c>, U+2028 and U+2029 escaped for HTML, and a lone surrogate as U+FFFD.</summary>
public static class GoJsonString
{
    private static readonly Dictionary<int, string> Escapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['<'] = "\\u003c",
        ['>'] = "\\u003e",
        ['&'] = "\\u0026",
        [0x2028] = "\\u2028",
        [0x2029] = "\\u2029",
    };

    /// <summary>Appends a string as a JSON string literal.</summary>
    /// <param name="output">Where to append.</param>
    /// <param name="value">The string.</param>
    public static void Append(StringBuilder output, string value)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(value);
        output.Append('"');
        foreach (Rune rune in value.EnumerateRunes())
        {
            output.Append(Escape(rune.Value));
        }

        output.Append('"');
    }

    private static string Escape(int value)
    {
        if (Escapes.TryGetValue(value, out string? escape))
        {
            return escape;
        }

        return value < 0x20 ? "\\u" + value.ToString("x4", CultureInfo.InvariantCulture) : char.ConvertFromUtf32(value);
    }
}
