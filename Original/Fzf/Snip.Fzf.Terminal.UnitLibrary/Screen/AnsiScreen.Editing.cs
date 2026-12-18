using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Screen;

/// <content>Erasing, inserting and deleting lines, and scrolling within the scroll region.</content>
public sealed partial class AnsiScreen
{
    private int scrollTop;
    private int scrollBottom;

    /// <summary>The scroll region's top row, from zero; the whole screen unless <c>ESC[t;br</c> set one.</summary>
    public int ScrollRegionTop => scrollTop;

    /// <summary>The scroll region's bottom row, from zero.</summary>
    public int ScrollRegionBottom => scrollBottom;

    private ScreenCell ErasedCell => new(" ", 1, new CellStyle(TerminalColour.Default, style.Background, CellAttributes.None));

    private void Index()
    {
        if (row == scrollBottom)
        {
            ScrollUp(scrollTop, scrollBottom, 1);
        }
        else
        {
            row = Math.Min(row + 1, Size.Rows - 1);
        }

        wrapPending = false;
    }

    private void ReverseIndex()
    {
        if (row == scrollTop)
        {
            ScrollDown(scrollTop, scrollBottom, 1);
        }
        else
        {
            MoveCursorTo(row - 1, column);
        }
    }

    private void SetScrollRegion(ControlSequence sequence)
    {
        int top = sequence.ParameterOr(0, 1) - 1;
        int bottom = Math.Min(sequence.ParameterOr(1, Size.Rows), Size.Rows) - 1;
        if (top < bottom)
        {
            scrollTop = top;
            scrollBottom = bottom;
            MoveCursorTo(0, 0);
        }
    }

    private void EraseInDisplay(int mode)
    {
        switch (mode)
        {
            case 0:
                EraseInLine(0);
                EraseRows(row + 1, Size.Rows - 1);
                break;
            case 1:
                EraseRows(0, row - 1);
                EraseInLine(1);
                break;
            case 2 or 3:
                EraseRows(0, Size.Rows - 1);
                break;
        }
    }

    private void EraseInLine(int mode)
    {
        switch (mode)
        {
            case 0:
                EraseCells(row, column, Size.Columns);
                break;
            case 1:
                EraseCells(row, 0, column + 1);
                break;
            case 2:
                EraseCells(row, 0, Size.Columns);
                break;
        }
    }

    private void InsertLines(int count)
    {
        if (row >= scrollTop && row <= scrollBottom)
        {
            ScrollDown(row, scrollBottom, count);
            MoveCursorTo(row, 0);
        }
    }

    private void DeleteLines(int count)
    {
        if (row >= scrollTop && row <= scrollBottom)
        {
            ScrollUp(row, scrollBottom, count);
            MoveCursorTo(row, 0);
        }
    }

    private void ScrollUp(int top, int bottom, int count)
    {
        int lines = Math.Min(count, bottom - top + 1);
        for (int target = top; target <= bottom - lines; target++)
        {
            CopyRow(target + lines, target);
        }

        EraseRows(bottom - lines + 1, bottom);
    }

    private void ScrollDown(int top, int bottom, int count)
    {
        int lines = Math.Min(count, bottom - top + 1);
        for (int target = bottom; target >= top + lines; target--)
        {
            CopyRow(target - lines, target);
        }

        EraseRows(top, top + lines - 1);
    }

    private void CopyRow(int source, int target)
    {
        for (int cellColumn = 0; cellColumn < Size.Columns; cellColumn++)
        {
            Frame.Put(target, cellColumn, Frame[source, cellColumn]);
        }
    }

    private void EraseRows(int first, int last)
    {
        for (int eraseRow = first; eraseRow <= last; eraseRow++)
        {
            EraseCells(eraseRow, 0, Size.Columns);
        }
    }

    private void EraseCells(int eraseRow, int firstColumn, int endColumn)
    {
        int from = firstColumn > 0 && Frame[eraseRow, firstColumn].Width == 0 ? firstColumn - 1 : firstColumn;
        int to = endColumn < Size.Columns && Frame[eraseRow, endColumn].Width == 0 ? endColumn + 1 : endColumn;
        ScreenCell erased = ErasedCell;
        for (int eraseColumn = from; eraseColumn < to; eraseColumn++)
        {
            Frame.Put(eraseRow, eraseColumn, erased);
        }
    }
}
