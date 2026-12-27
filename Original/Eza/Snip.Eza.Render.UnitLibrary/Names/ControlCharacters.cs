using System.Globalization;
using System.Text;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Names;

/// <summary>Writes control characters as visible escapes, so that a file's name cannot send the terminal a command.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Linux x86_64): in a name, U+0001 to U+001F and U+007F are escaped, with quoting on or off: a tab is
/// <c>\t</c>, a line feed <c>\n</c>, a carriage return <c>\r</c>, any other <c>\u{1b}</c> in lower-case hexadecimal. Nothing else
/// is: a backslash stays single, and the C1 controls (U+0080 to U+009F), format and bidirectional characters are written as they
/// are. At a terminal Snip escapes the C1 controls too, in the same form (<c>\u{9b}</c>), where eza does not (ADR-0415).
/// </remarks>
public static class ControlCharacters
{
    /// <summary>Writes a text's control characters as escapes.</summary>
    /// <param name="text">The text.</param>
    /// <param name="escapesC1">Whether the C1 controls are escaped too, as they are for a terminal; C0 controls and DEL always are.</param>
    /// <returns>The text with every escape in place.</returns>
    public static string Escape(string text, bool escapesC1 = false) =>
        string.Concat(Spans(text, AnsiStyle.Plain, AnsiStyle.Plain, escapesC1).Select(span => span.Text));

    /// <summary>Splits a text into its runs of ordinary characters and its runs of control characters, the latter escaped.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style of the ordinary characters.</param>
    /// <param name="escapeStyle">The style of the escapes (<c>cc</c>).</param>
    /// <param name="escapesC1">Whether the C1 controls are escaped too.</param>
    /// <returns>Each run's text and style, in order; none for an empty text.</returns>
    internal static IEnumerable<(string Text, AnsiStyle Style)> Spans(string text, AnsiStyle style, AnsiStyle escapeStyle, bool escapesC1 = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        int start = 0;
        while (start < text.Length)
        {
            bool isControl = IsEscaped(text[start], escapesC1);
            int end = start + 1;
            while (end < text.Length && IsEscaped(text[end], escapesC1) == isControl)
            {
                end++;
            }

            yield return isControl ? (EscapeAll(text[start..end]), escapeStyle) : (text[start..end], style);
            start = end;
        }
    }

    private static bool IsEscaped(char character, bool escapesC1) =>
        character < ' ' || character == '\u007f' || (escapesC1 && character is >= '\u0080' and <= '\u009f');

    private static string EscapeAll(string controls)
    {
        StringBuilder escaped = new();
        foreach (char control in controls)
        {
            escaped.Append(control switch
            {
                '\t' => "\\t",
                '\n' => "\\n",
                '\r' => "\\r",
                _ => "\\u{" + ((int)control).ToString("x", CultureInfo.InvariantCulture) + "}",
            });
        }

        return escaped.ToString();
    }
}
