using System.Text;

namespace Snip.Gdu.Options;

/// <summary>A single- or double-quoted YAML scalar on one line: where it closes, and its text.</summary>
internal static class GduYamlQuoted
{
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
        for (int index = 0; index < body.Length; index++)
        {
            char character = body[index];
            text.Append(character == '\\' && index + 1 < body.Length ? Escaped(body[++index]) : character);
        }

        return text.ToString();
    }

    private static char Escaped(char character) => character switch
    {
        'n' => '\n',
        't' => '\t',
        _ => character,
    };
}
