using System.Text;
using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.Long;

/// <summary>
/// eza 0.23.5's grid-details view (<c>-l -G</c> with a known width), as measured (ADR-0076). Each
/// entry becomes one grid cell: its long-view cells (padded across the whole listing), a space,
/// another space, and its name, padded to the width of <c>Name</c> under <c>-h</c>. The cells
/// fill down each column; columns are four spaces apart and the last cell of a line is not
/// padded. The column count is the most, from <c>n - 1</c> down to two, whose widths plus four
/// spaces between every pair of them (an empty column counts as zero wide) fit, after one line
/// when <c>n</c> widest cells fit, and one column when none does. Under <c>-h</c> the header line
/// holds one header per column counted, empty ones included: each header over a filled column is
/// padded to it and followed by four spaces; one over an empty column is printed bare.
/// </summary>
public static class GridDetailsLayout
{
    /// <summary>The spaces between two grid columns.</summary>
    public const int ColumnSeparatorWidth = 4;

    /// <summary>Renders the listing as a grid of long-view entries that fits the width.</summary>
    /// <param name="listing">The columns, entries and header settings.</param>
    /// <param name="width">The terminal width the grid must fit.</param>
    /// <param name="minimumRows">The fewest lines of entries, the header apart, the grid is used for (<c>EZA_GRID_ROWS</c>).</param>
    /// <returns>
    /// The grid's text, each line ended by a line feed; empty when there are no entries, and <see langword="null"/> when it
    /// would have fewer lines than <paramref name="minimumRows"/>.
    /// </returns>
    public static string? Render(LongListing listing, ulong width, ulong minimumRows = 0)
    {
        ArgumentNullException.ThrowIfNull(listing);
        if (listing.Rows.Count == 0)
        {
            return string.Empty;
        }

        LongTable table = new(listing);
        int namePadding = listing.Header ? LongColumnHeaders.NameHeader.Length : 0;
        GridCell[] cells = [.. listing.Rows.Select(row => EntryCell(table, row, namePadding))];
        int columnCount = ChooseColumnCount(cells, width);
        int lineCount = DivideRoundingUp(cells.Length, columnCount);
        if ((ulong)lineCount < minimumRows)
        {
            return null;
        }

        int[] columnWidths = MeasureColumnWidths(cells, columnCount, lineCount);
        StringBuilder text = new();
        if (table.HeaderRow is LongRow header)
        {
            AppendHeaderLine(text, EntryCell(table, header, namePadding), columnWidths, lineCount, cells.Length);
        }

        for (int line = 0; line < lineCount; line++)
        {
            AppendLine(text, cells, columnWidths, lineCount, line);
        }

        return text.ToString();
    }

    /// <summary>Chooses how many columns the grid counts, empty trailing ones included.</summary>
    /// <param name="cells">The entry cells, in listing order.</param>
    /// <param name="width">The terminal width the grid must fit.</param>
    /// <returns>The column count, at least one.</returns>
    internal static int ChooseColumnCount(IReadOnlyList<GridCell> cells, ulong width)
    {
        int count = cells.Count;
        ulong widest = (ulong)cells.Max(cell => cell.DisplayWidth);
        if ((widest * (ulong)count) + (ulong)(ColumnSeparatorWidth * (count - 1)) <= width)
        {
            return count;
        }

        for (int columnCount = count - 1; columnCount >= 2; columnCount--)
        {
            int[] columnWidths = MeasureColumnWidths(cells, columnCount, DivideRoundingUp(count, columnCount));
            if ((ulong)(columnWidths.Sum() + (ColumnSeparatorWidth * (columnCount - 1))) <= width)
            {
                return columnCount;
            }
        }

        return 1;
    }

    private static GridCell EntryCell(LongTable table, LongRow row, int namePadding)
    {
        GridCell cells = table.PaddedCells(row);
        int padding = Math.Max(namePadding - row.Name.DisplayWidth, 0);
        return new GridCell(
            cells.Text + " " + row.Name.Text + new string(' ', padding),
            cells.DisplayWidth + 1 + row.Name.DisplayWidth + padding);
    }

    private static int[] MeasureColumnWidths(IReadOnlyList<GridCell> cells, int columnCount, int lineCount)
    {
        int[] widths = new int[columnCount];
        for (int index = 0; index < cells.Count; index++)
        {
            int column = index / lineCount;
            widths[column] = Math.Max(widths[column], cells[index].DisplayWidth);
        }

        return widths;
    }

    private static void AppendHeaderLine(StringBuilder text, GridCell header, int[] columnWidths, int lineCount, int count)
    {
        for (int column = 0; column < columnWidths.Length; column++)
        {
            text.Append(header.Text);
            if (column * lineCount < count)
            {
                text.Append(' ', columnWidths[column] - header.DisplayWidth + ColumnSeparatorWidth);
            }
        }

        text.Append('\n');
    }

    private static void AppendLine(StringBuilder text, GridCell[] cells, int[] columnWidths, int lineCount, int line)
    {
        int[] indexes = [.. Enumerable.Range(0, columnWidths.Length).Select(column => (column * lineCount) + line).Where(index => index < cells.Length)];
        for (int position = 0; position < indexes.Length; position++)
        {
            GridCell cell = cells[indexes[position]];
            text.Append(cell.Text);
            if (position < indexes.Length - 1)
            {
                text.Append(' ', columnWidths[indexes[position] / lineCount] - cell.DisplayWidth + ColumnSeparatorWidth);
            }
        }

        text.Append('\n');
    }

    private static int DivideRoundingUp(int dividend, int divisor) => (dividend + divisor - 1) / divisor;
}
