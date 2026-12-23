using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>A single- or double-quoted YAML scalar on one line: where it closes, and its text.</summary>
internal static class GduYamlQuoted
{
    private static readonly Dictionary<char, int> HexDigits = new() { ['x'] = 2, ['u'] = 4, ['U'] = 8 };

    private static readonly Dictionary<char, char> NamedEscapes = new()
    {
        ['0'] = '\0',
        ['a'] = '\a',
        ['b'] = '\b',
        ['t'] = '\t',
        ['n'] = '\n',
        ['v'] = '\v',
        ['f'] = '\f',
        ['r'] = '\r',
        ['e'] = '\e',
        ['N'] = '\u0085',
        ['_'] = '\u00a0',
        ['L'] = '\u2028',
        ['P'] = '\u2029',
    };

    /// <summary>Whether <paramref name="character"/> opens a quoted scalar.</summary>
    public static bool IsQuote(char character) => character is '"' or '\'';

    /// <summary>
    /// The index of the quote closing the one at <paramref name="open"/>, or -1 when the line ends
    /// first. A double-quoted scalar escapes with <c>\</c>; a single-quoted one doubles its quote.
    /// </summary>
    public static int ClosingQuote(string text, int open)
    {
        char quote = text[open];
        for (int index = open + 1; index < text.Length; index++)
        {
            if (text[index] == '\\' && quote == '"')
            {
                index++;
                continue;
            }

            if (text[index] != quote)
            {
                continue;
            }

            if (!IsDoubledSingleQuote(text, index))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <summary>The text of the scalar quoted from <paramref name="open"/> to <paramref name="close"/>, unescaped.</summary>
    public static string Unquote(string text, int open, int close)
    {
        string body = text[(open + 1)..close];
        return text[open] == '\'' ? body.Replace("''", "'", StringComparison.Ordinal) : Unescape(body);
    }

    private static bool IsDoubledSingleQuote(string text, int index) =>
        text[index] == '\'' && index + 1 < text.Length && text[index + 1] == '\'';

    private static string Unescape(string body)
    {
        StringBuilder text = new();
        int index = 0;
        while (index < body.Length)
        {
            if (body[index] == '\\' && index + 1 < body.Length)
            {
                index += 1 + AppendEscaped(text, body.AsSpan(index + 1));
            }
            else
            {
                text.Append(body[index++]);
            }
        }

        return text.ToString();
    }

    // Appends what the escape after a backslash stands for, and gives how many characters it takes. One that yaml.v3 does not know is its own character.
    private static int AppendEscaped(StringBuilder text, ReadOnlySpan<char> escape)
    {
        if (HexDigits.TryGetValue(escape[0], out int digits) && escape.Length > digits && TryReadRune(escape.Slice(1, digits), out Rune rune))
        {
            text.Append(rune.ToString());
            return digits + 1;
        }

        text.Append(NamedEscapes.TryGetValue(escape[0], out char named) ? named : escape[0]);
        return 1;
    }

    private static bool TryReadRune(ReadOnlySpan<char> digits, out Rune rune)
    {
        rune = default;
        return int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value) && Rune.TryCreate(value, out rune);
    }
}
