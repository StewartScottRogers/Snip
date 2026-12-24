using System.Globalization;
using System.Text;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Names;

/// <summary>Writes the control characters of a name as visible escapes, as eza does, so that a name cannot send the terminal an escape sequence.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Linux x86_64): U+0001 to U+001F and U+007F are escaped, with quoting on or off: a tab is <c>\t</c>, a
/// line feed <c>\n</c>, a carriage return <c>\r</c>, any other <c>\u{1b}</c> in lower-case hexadecimal. Nothing else is: a
/// backslash stays single, and the C1 controls (U+0080 to U+009F), format and bidirectional characters are written as they are.
/// </remarks>
internal static class ControlCharacters
{
    /// <summary>Writes a text's control characters as escapes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with every escape in place.</returns>
    internal static string Escape(string text) => string.Concat(Spans(text, AnsiStyle.Plain, AnsiStyle.Plain).Select(span => span.Text));

    /// <summary>Splits a text into its runs of ordinary characters and its runs of control characters, the latter escaped.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style of the ordinary characters.</param>
    /// <param name="escapeStyle">The style of the escapes (<c>cc</c>).</param>
    /// <returns>Each run's text and style, in order; none for an empty text.</returns>
    internal static IEnumerable<(string Text, AnsiStyle Style)> Spans(string text, AnsiStyle style, AnsiStyle escapeStyle)
    {
        int start = 0;
        while (start < text.Length)
        {
            bool isControl = IsEscaped(text[start]);
            int end = start + 1;
            while (end < text.Length && IsEscaped(text[end]) == isControl)
            {
                end++;
            }

            yield return isControl ? (EscapeAll(text[start..end]), escapeStyle) : (text[start..end], style);
            start = end;
        }
    }

    private static bool IsEscaped(char character) => character is < ' ' or '\u007f';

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
