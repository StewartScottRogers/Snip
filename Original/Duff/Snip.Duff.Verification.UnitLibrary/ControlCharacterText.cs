using System.Globalization;
using System.Text;

namespace Snip.Duff.Verification;

/// <summary>
/// Writes the control characters of a name or a message as text, for a terminal, which would obey them (ADR-0415): C0 controls but a tab, DEL
/// and C1 controls as <c>snip find</c> writes them, such as <c>\x1B</c>, <c>\x0A</c> and <c>\x9B</c>. duff writes them as they are.
/// </summary>
/// <remarks>
/// A byte 80 to 9F that is not UTF-8, held as U+DC80 to U+DC9F (ADR-0467), is written the same way: a terminal can take it for a C1 control.
/// Everything else stays, also a backslash, bidirectional characters and any other half of a surrogate pair, so the text cannot always be
/// turned back into the name.
/// </remarks>
public static class ControlCharacterText
{
    // Snip.UnixPaths holds a byte that is not UTF-8 as this plus the byte.
    private const int ByteOutsideUtf8 = 0xDC00;

    /// <summary>Gives <paramref name="text"/> with its control characters written as text.</summary>
    /// <param name="text">A name, or a message that quotes one.</param>
    /// <param name="holdsBytes">Whether a lone U+DC80 to U+DCFF stands for a byte, as off Windows, rather than for itself.</param>
    /// <returns>The text, which a terminal shows on one line and does not obey.</returns>
    public static string Format(string text, bool holdsBytes)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder shown = new(text.Length);
        for (int index = 0; index < text.Length; index++)
        {
            if (char.IsSurrogatePair(text, index))
            {
                shown.Append(text, index++, 2);
            }
            else
            {
                AppendShown(shown, text[index], holdsBytes);
            }
        }

        return shown.ToString();
    }

    private static void AppendShown(StringBuilder shown, char character, bool holdsBytes)
    {
        bool isByte = holdsBytes && character - ByteOutsideUtf8 is >= 0x80 and <= 0x9F;
        int value = isByte ? character - ByteOutsideUtf8 : character;
        if (value != '\t' && char.IsControl((char)value))
        {
            shown.Append(CultureInfo.InvariantCulture, $"\\x{value:X2}");
        }
        else
        {
            shown.Append(character);
        }
    }
}
