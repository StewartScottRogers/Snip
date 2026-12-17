using System.Text;

namespace Snip.Eza.Render.Grid;

/// <summary>
/// eza 0.23.5's grid layout (<c>-G</c> down, <c>-x</c> across) for a known width, as measured
/// from the pinned binary: columns are two spaces apart, each as wide as its widest cell, and
/// the last cell of a line is not padded. One line is used only when every cell, padded to the
/// widest cell's width, fits; otherwise the most columns from <c>n - 1</c> down to two whose
/// grid fits are used, and one column when none does.
/// </summary>
public static class GridLayout
{
    /// <summary>The spaces between two columns.</summary>
    public const int ColumnSeparatorWidth = 2;

    /// <summary>Lays the cells out in a grid that fits <paramref name="width"/> columns.</summary>
    /// <param name="cells">The cells in the order they are listed.</param>
    /// <param name="direction">Whether the grid fills down each column or across each row.</param>
    /// <param name="width">The terminal width the grid must fit.</param>
    /// <returns>The grid's text, each line ended by a line feed; empty when there are no cells.</returns>
    public static string Render(IReadOnlyList<GridCell> cells, GridDirection direction, ulong width)
    {
        int columnCount = ChooseColumnCount(cells, direction, width);
        int lineCount = DivideRoundingUp(cells.Count, columnCount);
        int[] columnWidths = MeasureColumnWidths(cells, direction, columnCount);
        StringBuilder text = new();
        for (int line = 0; line < lineCount; line++)
        {
            AppendLine(text, cells, direction, columnCount, columnWidths, line);
        }

        return text.ToString();
    }

    /// <summary>Chooses how many columns the grid has.</summary>
    /// <param name="cells">The cells in the order they are listed.</param>
    /// <param name="direction">Whether the grid fills down each column or across each row.</param>
    /// <param name="width">The terminal width the grid must fit.</param>
    /// <returns>The number of columns: the cell count for one line, at least one.</returns>
    internal static int ChooseColumnCount(IReadOnlyList<GridCell> cells, GridDirection direction, ulong width)
    {
        int count = cells.Count;
        if (count <= 1 || FitsOnOneLine(cells, width))
        {
            return Math.Max(count, 1);
        }

        for (int columnCount = count - 1; columnCount >= 2; columnCount--)
        {
            int usedColumnCount = UsedColumnCount(count, direction, columnCount);
            if (TotalWidth(MeasureColumnWidths(cells, direction, usedColumnCount)) <= width)
            {
                return usedColumnCount;
            }
        }

        return 1;
    }

    private static bool FitsOnOneLine(IReadOnlyList<GridCell> cells, ulong width)
    {
        ulong widest = (ulong)cells.Max(cell => cell.DisplayWidth);
        ulong count = (ulong)cells.Count;
        return (widest * count) + (ColumnSeparatorWidth * (count - 1)) <= width;
    }

    private static int[] MeasureColumnWidths(IReadOnlyList<GridCell> cells, GridDirection direction, int columnCount)
    {
        int lineCount = DivideRoundingUp(cells.Count, columnCount);
        int[] widths = new int[columnCount];
        for (int index = 0; index < cells.Count; index++)
        {
            int column = ColumnOf(index, direction, columnCount, lineCount);
            widths[column] = Math.Max(widths[column], cells[index].DisplayWidth);
        }

        return widths;
    }

    private static ulong TotalWidth(int[] columnWidths)
    {
        ulong total = (ulong)(ColumnSeparatorWidth * (columnWidths.Length - 1));
        foreach (int columnWidth in columnWidths)
        {
            total += (ulong)columnWidth;
        }

        return total;
    }

    private static void AppendLine(StringBuilder text, IReadOnlyList<GridCell> cells, GridDirection direction, int columnCount, int[] columnWidths, int line)
    {
        int lineCount = DivideRoundingUp(cells.Count, columnCount);
        List<int> lineCells = [];
        for (int column = 0; column < columnCount; column++)
        {
            int index = direction == GridDirection.Down ? (column * lineCount) + line : (line * columnCount) + column;
            if (index < cells.Count)
            {
                lineCells.Add(index);
            }
        }

        for (int position = 0; position < lineCells.Count; position++)
        {
            GridCell cell = cells[lineCells[position]];
            text.Append(cell.Text);
            if (position < lineCells.Count - 1)
            {
                int column = ColumnOf(lineCells[position], direction, columnCount, lineCount);
                text.Append(' ', columnWidths[column] - cell.DisplayWidth + ColumnSeparatorWidth);
            }
        }

        text.Append('\n');
    }

    // Down, a grid of n cells in c columns has ceil(n / c) lines, which may fill fewer than c columns.
    private static int UsedColumnCount(int count, GridDirection direction, int columnCount) =>
        direction == GridDirection.Down ? DivideRoundingUp(count, DivideRoundingUp(count, columnCount)) : columnCount;

    private static int ColumnOf(int index, GridDirection direction, int columnCount, int lineCount) =>
        direction == GridDirection.Down ? index / lineCount : index % columnCount;

    private static int DivideRoundingUp(int dividend, int divisor) => (dividend + divisor - 1) / divisor;
}
