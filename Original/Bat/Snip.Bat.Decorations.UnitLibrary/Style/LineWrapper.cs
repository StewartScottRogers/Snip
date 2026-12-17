using System.Text;

namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Writes one line's text broken to a width the way bat 0.27.0 wraps: each break writes a line feed and
/// the continuation panel, and the next piece gets the whole width.
/// </summary>
/// <param name="output">Where the text goes.</param>
/// <param name="width">The columns left for text after the line's own panel.</param>
/// <param name="continuationPanel">What starts each continuation line (blank number column and border).</param>
internal sealed class LineWrapper(TextWriter output, int width, string continuationPanel)
{
    private readonly StringBuilder pending = new();
    private int pendingWidth;

    /// <summary>
    /// Writes <paramref name="text"/> breaking at the last character that fits.
    /// </summary>
    /// <param name="text">The line without its terminator.</param>
    public void WriteByCharacter(string text)
    {
        foreach (Rune rune in text.EnumerateRunes())
        {
            int runeWidth = DisplayWidth.Of(rune);
            if (pendingWidth + runeWidth > width)
            {
                BreakAfter(pending.ToString());
                Restart(string.Empty);
            }

            Append(rune, runeWidth);
        }

        output.Write(pending.ToString());
    }

    /// <summary>
    /// Writes <paramref name="text"/> breaking at the last whitespace that fits: whitespace that overflows
    /// ends the line and the whitespace after it is dropped; a word that overflows moves to the next line
    /// whole, and a word longer than a line breaks by character.
    /// </summary>
    /// <param name="text">The line without its terminator.</param>
    public void WriteByWord(string text)
    {
        bool droppingWhitespace = false;
        foreach (Rune rune in text.EnumerateRunes())
        {
            bool whitespace = Rune.IsWhiteSpace(rune);
            if (droppingWhitespace && whitespace)
            {
                continue;
            }

            droppingWhitespace = false;
            int runeWidth = DisplayWidth.Of(rune);
            if (pendingWidth + runeWidth <= width)
            {
                Append(rune, runeWidth);
            }
            else if (whitespace)
            {
                BreakAfter(pending.ToString());
                Restart(string.Empty);
                droppingWhitespace = true;
            }
            else
            {
                BreakBeforeLastWord();
                Append(rune, runeWidth);
            }
        }

        output.Write(pending.ToString());
    }

    private void BreakBeforeLastWord()
    {
        string text = pending.ToString();
        int lastWhitespace = LastWhitespaceIndex(text);
        if (lastWhitespace < 0)
        {
            BreakAfter(text);
            Restart(string.Empty);
            return;
        }

        BreakAfter(text[..lastWhitespace]);
        Restart(text[(lastWhitespace + 1)..]);
    }

    private static int LastWhitespaceIndex(string text)
    {
        for (int index = text.Length - 1; index >= 0; index--)
        {
            if (char.IsWhiteSpace(text[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private void BreakAfter(string text)
    {
        output.Write(text);
        output.Write('\n');
        output.Write(continuationPanel);
    }

    private void Restart(string carried)
    {
        pending.Clear().Append(carried);
        pendingWidth = DisplayWidth.Of(carried);
    }

    private void Append(Rune rune, int runeWidth)
    {
        pending.Append(rune.ToString());
        pendingWidth += runeWidth;
    }
}
