using System.Text;

namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Writes one line's text the way bat 0.27.0 lays it out: each stretch painted on its own, broken to a width by
/// character or by word with the continuation panel after each break, or left unbroken, and a highlighted line
/// padded to the width.
/// </summary>
/// <param name="output">Where the text goes.</param>
/// <param name="width">The columns left for text after the line's own panel.</param>
/// <param name="continuationPanel">What starts each continuation line (blank number column and border).</param>
internal sealed class LineWrapper(TextWriter output, int width, string continuationPanel)
{
    private int column;
    private int graphemeIndex;
    private bool skippingWhitespace;
    private IReadOnlySet<int>? wordBreaks;

    /// <summary>
    /// Writes a line unbroken, terminator included. The padding is measured in UTF-8 bytes of text, as bat measures it.
    /// </summary>
    /// <param name="line">The line.</param>
    public void WriteUnbroken(StyledLine line)
    {
        int byteCount = 0;
        foreach (LineSegment segment in line.Segments)
        {
            if (segment.Paint is null)
            {
                output.Write(segment.Text);
                continue;
            }

            byteCount += Encoding.UTF8.GetByteCount(segment.Text);
            string text = segment.Text.TrimEnd('\r', '\n');
            output.Write(segment.Paint(text));
            output.Write(segment.HyperlinkEnd);
            if (text.Length != segment.Text.Length)
            {
                output.Write(line.PaintPadding?.Invoke(Math.Max(width - byteCount + 1, 0)));
                output.Write(segment.Text[text.Length..]);
            }
        }
    }

    /// <summary>
    /// Writes a line breaking at the last character that fits, and ends it with a line feed.
    /// </summary>
    /// <param name="line">The line.</param>
    public void WriteByCharacter(StyledLine line)
    {
        foreach (LineSegment segment in line.Segments)
        {
            WriteBroken(segment);
        }

        output.Write(line.PaintPadding?.Invoke(Math.Max(width - column, 0)));
        output.Write('\n');
    }

    /// <summary>
    /// Writes a line breaking at the last whitespace that fits, and ends it with a line feed: the whitespace at a
    /// break is dropped, and a word longer than a line breaks by character.
    /// </summary>
    /// <param name="line">The line.</param>
    public void WriteByWord(StyledLine line)
    {
        wordBreaks = WordWrapBreaks.Find(line.Segments.Where(segment => segment.Paint is not null).Select(TextOf), width);
        WriteByCharacter(line);
    }

    private static string TextOf(LineSegment segment) => segment.Text.TrimEnd('\r', '\n');

    private void WriteBroken(LineSegment segment)
    {
        if (segment.Paint is null)
        {
            output.Write(segment.Text);
            return;
        }

        StringBuilder piece = new();
        foreach (string grapheme in WordWrapBreaks.Graphemes(TextOf(segment)))
        {
            int graphemeWidth = DisplayWidth.OfGrapheme(grapheme);
            if (BreaksBefore(graphemeWidth))
            {
                output.Write(segment.Paint(piece.ToString()));
                output.Write(segment.HyperlinkEnd);
                output.Write('\n');
                output.Write(continuationPanel);
                piece.Clear();
                column = 0;
                skippingWhitespace = wordBreaks is not null;
            }

            graphemeIndex++;
            skippingWhitespace = skippingWhitespace && char.IsWhiteSpace(grapheme[0]);
            if (!skippingWhitespace)
            {
                column += graphemeWidth;
                piece.Append(grapheme);
            }
        }

        output.Write(segment.Paint(piece.ToString()));
    }

    private bool BreaksBefore(int graphemeWidth) =>
        wordBreaks is null ? column + graphemeWidth > width : wordBreaks.Contains(graphemeIndex);
}
