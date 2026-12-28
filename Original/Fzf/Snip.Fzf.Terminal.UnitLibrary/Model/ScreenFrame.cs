using System.Text;

namespace Snip.Fzf.Terminal.Model;

/// <summary>
/// What a screen shows: a grid of <see cref="ScreenCell"/>s, rows by columns, filled with
/// <see cref="ScreenCell.Blank"/> to start. Render writes frames, the frame writer turns the
/// difference between two into bytes, and <c>AnsiScreen</c> replays bytes into one. Besides its cells a frame holds
/// the sequences to send the terminal untouched (<see cref="PassThroughs"/>). Two frames are equal when they are the same
/// size and every cell and pass-through is equal, so tests compare whole screens.
/// </summary>
public sealed class ScreenFrame : IEquatable<ScreenFrame>
{
    private readonly ScreenCell[] cells;
    private readonly List<ScreenPassThrough> passThroughs = [];

    /// <summary>A blank frame of the given size.</summary>
    /// <param name="size">The columns and rows, neither negative.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative.</exception>
    public ScreenFrame(TerminalSize size)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(size.Columns);
        ArgumentOutOfRangeException.ThrowIfNegative(size.Rows);
        Size = size;
        cells = new ScreenCell[size.Columns * size.Rows];
        Array.Fill(cells, ScreenCell.Blank);
    }

    /// <summary>The frame's columns and rows.</summary>
    public TerminalSize Size { get; }

    /// <summary>The sequences sent to the terminal after the cells are drawn, in the order they were added.</summary>
    public IReadOnlyList<ScreenPassThrough> PassThroughs => passThroughs;

    /// <summary>The cell at a row and column, both from zero.</summary>
    /// <param name="row">The row, from zero.</param>
    /// <param name="column">The column, from zero.</param>
    /// <exception cref="ArgumentOutOfRangeException">The row or column is outside the frame.</exception>
    public ScreenCell this[int row, int column] => cells[IndexOf(row, column)];

    /// <summary>
    /// Puts a cell at a row and column; a wide cell (width 2) also puts <see cref="ScreenCell.Continuation"/>
    /// in the column to its right.
    /// </summary>
    /// <param name="row">The row, from zero.</param>
    /// <param name="column">The column, from zero.</param>
    /// <param name="cell">The cell.</param>
    /// <exception cref="ArgumentOutOfRangeException">The cell, or the right half of a wide cell, falls outside the frame.</exception>
    public void Put(int row, int column, ScreenCell cell)
    {
        int index = IndexOf(row, column);
        if (cell.Width == 2)
        {
            cells[IndexOf(row, column + 1)] = ScreenCell.Continuation;
        }

        cells[index] = cell;
    }

    /// <summary>Adds a sequence for the terminal itself.</summary>
    /// <param name="passThrough">The sequence, its cell and the cells it may draw over, all inside the frame.</param>
    /// <exception cref="ArgumentNullException"><paramref name="passThrough"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The cell or a corner of the area is outside the frame.</exception>
    public void AddPassThrough(ScreenPassThrough passThrough)
    {
        ArgumentNullException.ThrowIfNull(passThrough);
        ScreenArea area = passThrough.Area;
        _ = IndexOf(passThrough.Row, passThrough.Column);
        _ = IndexOf(area.Top, area.Left);
        _ = IndexOf(area.Top + area.Height - 1, area.Left + area.Width - 1);
        passThroughs.Add(passThrough);
    }

    /// <summary>The graphemes of one row run together, the text the row shows.</summary>
    /// <param name="row">The row, from zero.</param>
    /// <returns>The row's text.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The row is outside the frame.</exception>
    public string RowText(int row)
    {
        int start = IndexOf(row, 0);
        StringBuilder text = new();
        foreach (ScreenCell cell in cells.AsSpan(start, Size.Columns))
        {
            text.Append(cell.Grapheme);
        }

        return text.ToString();
    }

    /// <summary>Whether <paramref name="other"/> is the same size with equal cells everywhere and equal pass-throughs.</summary>
    /// <param name="other">The frame to compare with.</param>
    /// <returns>True when the frames show the same thing.</returns>
    public bool Equals(ScreenFrame? other) => other is not null && Size == other.Size && cells.AsSpan().SequenceEqual(other.cells) && passThroughs.SequenceEqual(other.passThroughs);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as ScreenFrame);

    /// <summary>A hash of the frame's size; equal frames give equal hashes.</summary>
    /// <returns>The hash.</returns>
    public override int GetHashCode() => Size.GetHashCode();

    /// <summary>The frame's rows as text, one line each, for test failure messages.</summary>
    /// <returns>The rows joined by line feeds.</returns>
    public override string ToString() => string.Join('\n', Enumerable.Range(0, Size.Rows).Select(RowText));

    private int IndexOf(int row, int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Size.Rows);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, Size.Columns);
        return (row * Size.Columns) + column;
    }
}
