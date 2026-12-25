using System.Globalization;
using System.Text;

namespace Snip.Duff.Verification;

/// <summary>
/// Writes the control characters of a name or a message as text, for a terminal, which would obey them (ADR-0415): C0 controls but a tab, DEL
/// and C1 controls as <c>snip find</c> writes them, such as <c>\x1B</c>, <c>\x0A</c> and <c>\x9B</c>. duff writes them as they are.
/// </summary>
/// <remarks>
/// Everything else stays, also a backslash, bidirectional characters and half a surrogate pair, so the text cannot always be turned back into
/// the name.
/// </remarks>
public static class ControlCharacterText
{
    /// <summary>Gives <paramref name="text"/> with its control characters written as text.</summary>
    /// <param name="text">A name, or a message that quotes one.</param>
    /// <returns>The text, which a terminal shows on one line and does not obey.</returns>
    public static string Format(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder shown = new(text.Length);
        foreach (char character in text)
        {
            if (character == '\t' || !char.IsControl(character))
            {
                shown.Append(character);
            }
            else
            {
                shown.Append(CultureInfo.InvariantCulture, $"\\x{(int)character:X2}");
            }
        }

        return shown.ToString();
    }
}
