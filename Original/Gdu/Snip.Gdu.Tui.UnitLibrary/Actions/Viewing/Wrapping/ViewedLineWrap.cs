using System.Globalization;
using System.Text;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>
/// Splits one line of a file into rows as tview's <c>TextView</c> does: after the last break that fits, or in the middle of a
/// word too long for a row. A carriage return and the other characters Unicode ends a line after end a row too.
/// </summary>
internal static class ViewedLineWrap
{
    /// <summary>The columns between tab stops.</summary>
    public const int TabSize = 4;

    /// <summary>The rows of a line, at least one.</summary>
    /// <param name="line">The line.</param>
    /// <param name="width">The columns of a row, at least one.</param>
    /// <returns>Where each row starts, and its length.</returns>
    public static IEnumerable<(int Start, int Length)> Rows(string line, int width)
    {
        LineBreakFinder breaks = new();
        int start = 0;
        int rowWidth = 0;
        int breakAt = 0;
        int widthAtBreak = 0;

        // As tview counts tab stops: from where the text began, not from where a row broken at a space begins.
        int column = 0;
        int length;
        for (int index = 0; index < line.Length; index += length)
        {
            length = GraphemeLength(line, index);
            LineBreak found = ReadBreak(breaks, line, index, length);
            if (found == LineBreak.Mandatory)
            {
                yield return (start, index - start);
                (start, rowWidth, widthAtBreak, column) = (index, 0, 0, 0);
            }
            else if (found == LineBreak.Allowed)
            {
                (breakAt, widthAtBreak) = (index, rowWidth);
            }

            int cellWidth = WidthOf(line, index, column);
            if (rowWidth + cellWidth > width)
            {
                if (widthAtBreak == 0)
                {
                    (breakAt, widthAtBreak, column) = (index, rowWidth, 0);
                }

                yield return (start, breakAt - start);
                (start, rowWidth, widthAtBreak) = (breakAt, rowWidth - widthAtBreak, 0);
            }

            rowWidth += cellWidth;
            column += cellWidth;
        }

        yield return (start, line.Length - start);
    }

    /// <summary>Gives a row as cells, its tabs as spaces. Characters that take no columns, escapes among them, are left out.</summary>
    /// <param name="text">The row's text.</param>
    /// <param name="style">How it is drawn.</param>
    public static StyledText Draw(string text, CellStyle style)
    {
        StyledText row = new();
        string[] parts = text.Split('\t');
        row.Append(parts[0], style);
        foreach (string part in parts.Skip(1))
        {
            row.Append(new string(' ', TabSize - (row.Width % TabSize)), style).Append(part, style);
        }

        return row;
    }

    // The break before a grapheme. The rest of it is read too, though no line ends inside one.
    private static LineBreak ReadBreak(LineBreakFinder breaks, string line, int index, int length)
    {
        LineBreak first = LineBreak.None;
        for (int position = index; position < index + length;)
        {
            Rune rune = Rune.GetRuneAt(line, position);
            int next = position + rune.Utf16SequenceLength;
            LineBreak found = breaks.Next(rune, next < line.Length ? Rune.GetRuneAt(line, next) : null);
            first = position == index ? found : first;
            position = next;
        }

        return first;
    }

    private static int GraphemeLength(string line, int index)
    {
        // Two ASCII characters are never one grapheme: a line holds no line feed.
        bool isAlone = char.IsAscii(line[index]) && (index + 1 == line.Length || char.IsAscii(line[index + 1]));
        return isAlone ? 1 : StringInfo.GetNextTextElementLength(line, index);
    }

    private static int WidthOf(string line, int index, int column) =>
        line[index] == '\t' ? TabSize - (column % TabSize) : StyledText.ColumnsOf(Rune.GetRuneAt(line, index));
}
