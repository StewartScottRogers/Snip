using System.Text;

namespace Snip.Miller.Formats.Tsv;

/// <summary>Turns TSV's backslash escapes into the characters they stand for, and back.</summary>
internal static class TsvFieldCodec
{
    /// <summary>Decodes a data field left to right: <c>\t</c>, <c>\n</c>, <c>\r</c> and <c>\\</c> become a tab, a line feed, a carriage return and a backslash; any other backslash stays as it is.</summary>
    /// <param name="text">The field as it appears in the input.</param>
    /// <returns>The field's value.</returns>
    public static string Decode(string text)
    {
        if (!text.Contains('\\', StringComparison.Ordinal))
        {
            return text;
        }

        StringBuilder decoded = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            char escaped = index + 1 < text.Length ? Unescape(text[index], text[index + 1]) : '\0';
            if (escaped == '\0')
            {
                decoded.Append(text[index]);
                continue;
            }

            decoded.Append(escaped);
            index++;
        }

        return decoded.ToString();
    }

    /// <summary>Encodes a name or value for output: a backslash, tab, line feed and carriage return become <c>\\</c>, <c>\t</c>, <c>\n</c> and <c>\r</c>.</summary>
    /// <param name="text">The name or value.</param>
    /// <returns>The text as TSV writes it.</returns>
    public static string Encode(string text) =>
        text.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal);

    /// <summary>Gives the character a backslash and the character after it stand for, or <c>\0</c> when they are not an escape.</summary>
    private static char Unescape(char first, char second) => first != '\\' ? '\0' : second switch
    {
        't' => '\t',
        'n' => '\n',
        'r' => '\r',
        '\\' => '\\',
        _ => '\0',
    };
}
