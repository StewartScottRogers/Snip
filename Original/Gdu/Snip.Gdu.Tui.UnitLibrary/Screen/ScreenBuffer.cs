namespace Snip.Gdu.Tui.Screen;

/// <summary>What one frame shows: a grid of cells, blank to start. Whatever is drawn outside it is cut off.</summary>
internal sealed class ScreenBuffer
{
    private readonly ScreenCell[] cells;

    /// <summary>Initializes a new instance of the <see cref="ScreenBuffer"/> class.</summary>
    /// <param name="columns">Its width.</param>
    /// <param name="rows">Its height.</param>
    public ScreenBuffer(int columns, int rows)
    {
        Columns = columns;
        Rows = rows;
        cells = new ScreenCell[columns * rows];
        Array.Fill(cells, ScreenCell.Space(default));
    }

    /// <summary>Gets the width in columns.</summary>
    public int Columns { get; }

    /// <summary>Gets the height in rows.</summary>
    public int Rows { get; }

    /// <summary>Gets or sets where the terminal's cursor is shown, or <see langword="null"/> to hide it.</summary>
    public (int Row, int Column)? Cursor { get; set; }

    /// <summary>Gets a cell of the grid.</summary>
    /// <param name="row">Its row, from 0.</param>
    /// <param name="column">Its column, from 0.</param>
    public ScreenCell this[int row, int column] => cells[(row * Columns) + column];

    /// <summary>Draws text from a cell on, cut off after <paramref name="width"/> columns.</summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The first column.</param>
    /// <param name="text">The text.</param>
    /// <param name="width">The most columns it may take.</param>
    public void Put(int row, int column, StyledText text, int width)
    {
        int end = column + width;
        foreach (ScreenCell cell in text.Cells)
        {
            if (column + cell.Width > end)
            {
                return;
            }

            Set(row, column, cell);
            if (cell.Width == 2)
            {
                Set(row, column + 1, new ScreenCell(string.Empty, 0, cell.Style));
            }

            column += cell.Width;
        }
    }

    /// <summary>Fills a rectangle with one cell.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="cell">The cell.</param>
    public void Fill(ScreenArea area, ScreenCell cell) => ForEach(area, (row, column) => Set(row, column, cell));

    /// <summary>Changes the style of every cell in a rectangle, keeping its text.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="style">The style.</param>
    public void Restyle(ScreenArea area, CellStyle style) => Restyle(area, _ => style);

    /// <summary>Changes the background of every cell in a rectangle, keeping its text and the rest of its style.</summary>
    /// <param name="area">The rectangle.</param>
    /// <param name="background">The background.</param>
    public void ChangeBackground(ScreenArea area, TerminalColour background) => Restyle(area, style => style with { Background = background });

    private void Restyle(ScreenArea area, Func<CellStyle, CellStyle> change) => ForEach(area, (row, column) =>
    {
        if (Contains(row, column))
        {
            Set(row, column, this[row, column] with { Style = change(this[row, column].Style) });
        }
    });

    private static void ForEach(ScreenArea area, Action<int, int> visit)
    {
        for (int row = area.Row; row < area.Row + area.Rows; row++)
        {
            for (int column = area.Column; column < area.Column + area.Columns; column++)
            {
                visit(row, column);
            }
        }
    }

    private bool Contains(int row, int column) => row >= 0 && row < Rows && column >= 0 && column < Columns;

    private void Set(int row, int column, ScreenCell cell)
    {
        if (Contains(row, column))
        {
            cells[(row * Columns) + column] = cell;
        }
    }
}
