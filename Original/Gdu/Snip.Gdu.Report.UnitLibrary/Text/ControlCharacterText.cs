using System.Globalization;
using System.Text;

namespace Snip.Gdu.Report.Text;

/// <summary>
/// Writes the control characters of a name or a message as text, for a terminal, which would obey them (ADR-0415): a C0 control but a tab,
/// DEL and a C1 control as Go quotes them (<c>\x1b</c>, <c>\n</c>, <c>\u009b</c>), and a byte 80 to 9F that is not UTF-8 as <c>\x9b</c>.
/// </summary>
/// <remarks>Everything else stays, also a backslash and bidirectional characters, so the text cannot always be turned back into the name.</remarks>
public static class ControlCharacterText
{
    private const string ShortEscapeCharacters = "\a\b\f\n\r\v";

    private const string ShortEscapeLetters = "abfnrv";

    // Snip.UnixPaths holds a byte that is not UTF-8 as this plus the byte, a low surrogate without a high one.
    private const int ByteOutsideUtf8 = 0xDC00;

    /// <summary>Gives <paramref name="text"/> with its control characters written as text.</summary>
    /// <param name="text">A name, or a message that quotes one.</param>
    /// <returns>The text, which a terminal shows on one line and does not obey.</returns>
    public static string Format(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder shown = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            char character = text[index];
            bool isInPair = index > 0 && char.IsSurrogatePair(text[index - 1], character);
            shown.Append(isInPair ? character.ToString() : Shown(character));
        }

        return shown.ToString();
    }

    private static string Shown(char character)
    {
        if (character - ByteOutsideUtf8 is >= 0x80 and <= 0x9F)
        {
            return "\\x" + Hexadecimal(character - ByteOutsideUtf8, "x2");
        }

        if (character == '\t' || !char.IsControl(character))
        {
            return character.ToString();
        }

        return char.IsAscii(character) ? ShownAscii(character) : "\\u" + Hexadecimal(character, "x4");
    }

    private static string ShownAscii(char character)
    {
        int shortEscape = ShortEscapeCharacters.IndexOf(character, StringComparison.Ordinal);
        return shortEscape >= 0 ? "\\" + ShortEscapeLetters[shortEscape] : "\\x" + Hexadecimal(character, "x2");
    }

    private static string Hexadecimal(int value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
}
