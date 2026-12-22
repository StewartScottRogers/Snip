using System.Globalization;
using System.Text;

namespace Snip.Miller.Formats.FixedWidth;

/// <summary>Quotes text as Go's <c>strconv.Quote</c> does, for the number errors Miller passes on.</summary>
internal static class GoQuotedText
{
    private const string EscapedCharacters = "\"\\\a\b\f\n\r\t\v";
    private const string EscapeLetters = "\"\\abfnrtv";

    /// <summary>Quotes the text: double quotes around it, <c>"</c> and <c>\</c> escaped, control characters as <c>\t</c>, <c>\x01</c> or <c>\u0085</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            quoted.Append(Escape(character));
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(char character)
    {
        int named = EscapedCharacters.IndexOf(character, StringComparison.Ordinal);
        if (named >= 0)
        {
            return "\\" + EscapeLetters[named];
        }

        return char.IsControl(character) ? EscapeControl(character) : character.ToString();
    }

    private static string EscapeControl(int code) =>
        code < 0x80 ? string.Create(CultureInfo.InvariantCulture, $"\\x{code:x2}") : string.Create(CultureInfo.InvariantCulture, $"\\u{code:x4}");
}
