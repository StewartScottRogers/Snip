using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Output;

/// <content>
/// Drawing one row's changes: the span from its first to its last changed cell, widened to the areas drawn again, then
/// <c>ESC[K</c> for a row that now ends sooner.
/// </content>
public sealed partial class FzfFrameWriter
{
    private void DrawRowChanges(ScreenFrame before, ScreenFrame after, int row, IReadOnlyList<ScreenArea> redrawn)
    {
        (int first, int lastChange) = SpanToDraw(before, after, row, redrawn);
        if (first < 0)
        {
            return;
        }

        int contentEnd = ContentEnd(after, row);
        if (lastChange < contentEnd)
        {
            DrawCells(after, row, first, lastChange + 1);
            return;
        }

        DrawCells(after, row, first, contentEnd);
        MoveCursor(new FrameCursor(row, Math.Max(first, contentEnd)));
        SetStyle(CellStyle.Default);
        output.Append(EraseToEndOfLine);
    }

    /// <summary>The first and last column of the row to draw; (-1, -1) for none.</summary>
    private static (int First, int Last) SpanToDraw(ScreenFrame before, ScreenFrame after, int row, IReadOnlyList<ScreenArea> redrawn)
    {
        int first = FirstChange(before, after, row);
        int last = first < 0 ? -1 : LastChange(before, after, row);
        foreach (ScreenArea area in redrawn.Where(area => row >= area.Top && row < area.Top + area.Height))
        {
            first = first < 0 ? area.Left : Math.Min(first, area.Left);
            last = Math.Max(last, area.Left + area.Width - 1);
        }

        return (first, last);
    }

    private static int FirstChange(ScreenFrame before, ScreenFrame after, int row)
    {
        for (int column = 0; column < after.Size.Columns; column++)
        {
            if (before[row, column] != after[row, column])
            {
                return column;
            }
        }

        return -1;
    }

    private static int LastChange(ScreenFrame before, ScreenFrame after, int row)
    {
        int column = after.Size.Columns - 1;
        while (before[row, column] == after[row, column])
        {
            column--;
        }

        return column;
    }

    private static int ContentEnd(ScreenFrame frame, int row)
    {
        int end = frame.Size.Columns;
        while (end > 0 && frame[row, end - 1] == ScreenCell.Blank)
        {
            end--;
        }

        return end;
    }

    private void DrawCells(ScreenFrame frame, int row, int from, int to)
    {
        if (from >= to)
        {
            return;
        }

        MoveCursor(new FrameCursor(row, from));
        for (int column = from; column < to; column++)
        {
            ScreenCell cell = frame[row, column];
            if (cell.Width > 0)
            {
                SetStyle(cell.Style);
                output.Append(cell.Grapheme);
                cursor = new FrameCursor(row, Math.Min(column + cell.Width, frame.Size.Columns - 1));
            }
        }
    }
}
