using System.Globalization;
using System.Text;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui.Screen;

/// <summary>A line of text as cells, each with its own style: what gdu writes as tview colour tags.</summary>
internal sealed class StyledText
{
    private static readonly HashSet<UnicodeCategory> WithoutColumns =
    [
        UnicodeCategory.Control,
        UnicodeCategory.Format,
        UnicodeCategory.NonSpacingMark,
        UnicodeCategory.EnclosingMark,
        UnicodeCategory.LineSeparator,
        UnicodeCategory.ParagraphSeparator,
    ];

    private readonly List<ScreenCell> cells = [];
    private readonly List<(int Position, int Bytes)> tags = [];

    /// <summary>Gets the cells, one per grapheme.</summary>
    public IReadOnlyList<ScreenCell> Cells => cells;

    /// <summary>Gets the columns the text takes.</summary>
    public int Width { get; private set; }

    /// <summary>
    /// Adds text in one style. Control characters and marks with no character before them take no columns and are
    /// left out, as tview does, so a file name cannot send the terminal an escape sequence.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="style">How it is drawn.</param>
    /// <returns>This text, to add more.</returns>
    public StyledText Append(string text, CellStyle style)
    {
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            string grapheme = elements.GetTextElement();
            Rune first = grapheme.EnumerateRunes().First();
            int columns = ColumnsOf(first);
            if (columns > 0)
            {
                Append(new ScreenCell(grapheme, columns, style));
            }
        }

        return this;
    }

    /// <summary>The columns <see cref="Append(string, CellStyle)"/> gives a grapheme: 0 for one it leaves out.</summary>
    /// <param name="first">The grapheme's first character.</param>
    public static int ColumnsOf(Rune first) => WithoutColumns.Contains(Rune.GetUnicodeCategory(first)) ? 0 : TerminalCellWidth.Of(first);

    /// <summary>Adds one cell.</summary>
    /// <param name="cell">The cell.</param>
    public void Append(ScreenCell cell)
    {
        cells.Add(cell);
        Width += cell.Width;
    }

    /// <summary>Notes that gdu writes a tview style tag here (<see cref="PrintedBytes"/>).</summary>
    /// <param name="bytes">The tag's length.</param>
    /// <returns>This text, to add more.</returns>
    public StyledText Tag(int bytes)
    {
        tags.Add((cells.Count, bytes));
        return this;
    }

    /// <summary>What tview's <c>printWithStyle</c> returns: the UTF-8 bytes of the text that fits, its style tags included.</summary>
    /// <param name="columns">The columns it is printed in.</param>
    public int PrintedBytes(int columns)
    {
        int printed = 0;
        int width = 0;
        int bytes = 0;
        while (printed < cells.Count && width < columns)
        {
            width += cells[printed].Width;
            bytes += Encoding.UTF8.GetByteCount(cells[printed].Text);
            printed++;
        }

        return bytes + tags.Where(tag => tag.Position < printed).Sum(tag => tag.Bytes);
    }

    /// <summary>
    /// Splits the text into lines of at most <paramref name="width"/> columns as tview's <c>WordWrap</c> does: after
    /// the last space or other break that fits, which stays on its line, or in the middle of a word too long for one.
    /// </summary>
    /// <param name="width">The columns of a line; none gives no lines.</param>
    /// <returns>The lines; one empty line for an empty text.</returns>
    public IReadOnlyList<StyledText> Wrap(int width)
    {
        if (width <= 0)
        {
            return [];
        }

        List<StyledText> lines = [];
        int start = 0;
        int lineWidth = 0;
        int lastBreak = 0;
        for (int index = 0; index < cells.Count; index++)
        {
            if (lineWidth + cells[index].Width > width)
            {
                int end = lastBreak > start ? lastBreak : index;
                lines.Add(Slice(start, end));
                start = end;
                lineWidth = WidthOf(start, index);
            }

            lineWidth += cells[index].Width;
            if (BreaksAfter(index))
            {
                lastBreak = index + 1;
            }
        }

        lines.Add(Slice(start, cells.Count));
        return lines;
    }


    // The breaks of Unicode's line breaking (UAX #14) that a path or a sentence has.
    private bool BreaksAfter(int index) =>
        index + 1 < cells.Count && cells[index + 1].Text != " " && BreaksBetween(cells[index], cells[index + 1]);

    private static bool BreaksBetween(ScreenCell cell, ScreenCell next) => cell.Text switch
    {
        " " => true,
        "/" or "-" => !char.IsAsciiDigit(next.Text[0]),
        _ => cell.Width == 2 || next.Width == 2,
    };

    private int WidthOf(int start, int end) => cells.Take(start..end).Sum(cell => cell.Width);

    private StyledText Slice(int start, int end)
    {
        StyledText line = new();
        foreach (ScreenCell cell in cells.Take(start..end))
        {
            line.Append(cell);
        }

        return line;
    }
}
