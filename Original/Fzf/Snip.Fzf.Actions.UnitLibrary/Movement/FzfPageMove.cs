using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// <c>page-up</c>, <c>page-down</c>, <c>half-page-up</c> and <c>half-page-down</c>, translated from their branch of fzf
/// 0.76.0's <c>doAction</c>: a page is the list lines less one, half a page half of them, at least one line.
/// </summary>
internal static class FzfPageMove
{
    /// <summary>Moves the cursor a page or half a page.</summary>
    /// <param name="movement">The cursor, settings and viewport.</param>
    /// <param name="direction">+1 for up, -1 for down, in the default layout.</param>
    /// <param name="halfPage">Whether to move half a page.</param>
    public static void Move(FzfListMovement movement, int direction, bool halfPage)
    {
        IFzfListViewport viewport = movement.Viewport;
        int maxItems = viewport.MaxItems;
        int linesToMove = Math.Max(1, halfPage ? maxItems / 2 : maxItems - 1);
        int towards = movement.Settings.ListsTopDown ? -direction : direction;
        FzfSelection selection = movement.Selection;
        if (!viewport.CanSpanMultiLines)
        {
            selection.SetCursor(selection.Cursor + (towards * linesToMove));
            return;
        }

        int offsetLimit = towards > 0 ? MaximumOffset(selection, viewport) : MinimumOffset(selection, viewport);
        StepLines(movement, towards, linesToMove, offsetLimit);
    }

    // In multi-line mode the cursor moves a line at a time and stops before the offset would pass a page, so no entry is skipped.
    private static void StepLines(FzfListMovement movement, int towards, int linesToMove, int offsetLimit)
    {
        FzfSelection selection = movement.Selection;
        IFzfListViewport viewport = movement.Viewport;
        for (int line = 0; line < linesToMove; line++)
        {
            int cursor = selection.Cursor;
            int offset = viewport.Offset;
            selection.SetCursor(cursor + towards);
            movement.Constrain();
            if (cursor == selection.Cursor)
            {
                return;
            }

            if (line > 0 && (towards > 0 ? viewport.Offset > offsetLimit : viewport.Offset < offsetLimit))
            {
                selection.SetCursor(cursor);
                viewport.Offset = offset;
                return;
            }
        }
    }

    // The last offset still showing part of the current page, moving towards the end of the list.
    private static int MaximumOffset(FzfSelection selection, IFzfListViewport viewport)
    {
        int maxItems = viewport.MaxItems;
        int lineSum = 0;
        int offset = viewport.Offset;
        for (; offset < selection.Results.Count; offset++)
        {
            lineSum += viewport.MeasureItem(offset, maxItems).Lines;
            if (lineSum >= maxItems)
            {
                break;
            }
        }

        return offset;
    }

    // The first offset still showing part of the current page, moving towards the start of the list.
    private static int MinimumOffset(FzfSelection selection, IFzfListViewport viewport)
    {
        int maxItems = viewport.MaxItems;
        int lineSum = 0;
        int offset = viewport.Offset;
        for (; offset >= 0 && offset < selection.Results.Count; offset--)
        {
            lineSum += viewport.MeasureItem(offset, maxItems).Lines;
            if (lineSum >= maxItems)
            {
                return lineSum > maxItems ? offset + 1 : offset;
            }
        }

        return offset;
    }
}
