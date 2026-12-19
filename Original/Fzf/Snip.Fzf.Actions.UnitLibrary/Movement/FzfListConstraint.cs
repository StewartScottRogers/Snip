using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// Keeps the cursor on the list and the scroll offset showing it, with <c>--scroll-off</c> lines around it where the
/// list allows, translated from fzf 0.76.0's <c>constrain</c> (<c>src/terminal.go</c>). fzf runs it before drawing the
/// list and inside <c>first</c>, <c>last</c>, <c>pos</c>, the page moves and the offset moves; the renderer calls it the same way.
/// </summary>
public static class FzfListConstraint
{
    /// <summary>Constrains the cursor and the scroll offset.</summary>
    /// <param name="selection">The cursor and the results.</param>
    /// <param name="viewport">The scroll offset and page size.</param>
    /// <param name="scrollOff">The lines to keep around the cursor (<c>--scroll-off</c>); at most half the page is kept.</param>
    public static void Apply(FzfSelection selection, IFzfListViewport viewport, int scrollOff)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(viewport);
        int count = selection.Results.Count;
        int maxLines = viewport.MaxItems;
        viewport.Offset = Constrain(viewport.Offset, 0, count);
        for (int attempt = 0; attempt < maxLines; attempt++)
        {
            int numItems = viewport.CanSpanMultiLines && count > 0 ? ItemsOnScreen(selection, viewport, maxLines) : maxLines;
            selection.SetCursor(selection.Cursor);
            int cursor = selection.Cursor;
            OffsetRange range = new(Math.Max(cursor - numItems + 1, 0), Math.Max(Math.Min(count - numItems, cursor), 0));
            int previousOffset = viewport.Offset;
            viewport.Offset = Constrain(viewport.Offset, range.Minimum, range.Maximum);
            if (scrollOff > 0)
            {
                KeepScrollOff(selection, viewport, range, Math.Min(maxLines / 2, scrollOff));
            }

            if (viewport.Offset == previousOffset)
            {
                break;
            }
        }
    }

    // fzf's util.Constrain: the lower bound wins over the upper.
    internal static int Constrain(int value, int minimum, int maximum) => Math.Max(Math.Min(value, maximum), minimum);

    // How many entries fit on the screen with the cursor's, from the offset down and then before it (multi-line mode).
    private static int ItemsOnScreen(FzfSelection selection, IFzfListViewport viewport, int maxLines)
    {
        ScreenFill fill = new(viewport, maxLines);
        for (int position = viewport.Offset; position < selection.Results.Count && fill.Add(position); position++)
        {
        }

        for (int position = viewport.Offset - 1; fill.LinesSum < maxLines && position >= 0 && fill.Add(position); position--)
        {
        }

        return fill.ItemsFound;
    }

    // Two phases, first moving the offset back for the lines before the cursor, then forward for the lines after it,
    // so the offset never alternates between the two.
    private static void KeepScrollOff(FzfSelection selection, IFzfListViewport viewport, OffsetRange range, int scrollOff)
    {
        int offset = viewport.Offset;
        for (int phase = 0; phase < 2; phase++)
        {
            offset = ScrollOffPhase(selection, viewport, range, scrollOff, phase, offset);
            viewport.Offset = offset;
        }
    }

    private static int ScrollOffPhase(FzfSelection selection, IFzfListViewport viewport, OffsetRange range, int scrollOff, int phase, int offset)
    {
        while (true)
        {
            int next = NextScrollOffOffset(selection, viewport, range, scrollOff, phase, offset);
            if (next == offset)
            {
                return offset;
            }

            offset = next;
        }
    }

    // One step of a phase: back a line while too few lines are before the cursor, or forward while too few are after
    // it; nowhere when both are too few (stuck in the middle of a short window).
    private static int NextScrollOffOffset(FzfSelection selection, IFzfListViewport viewport, OffsetRange range, int scrollOff, int phase, int offset)
    {
        (int linesBefore, int linesAfter) = LinesAround(selection, viewport, offset);
        if (linesBefore < scrollOff && linesAfter < scrollOff)
        {
            return offset;
        }

        if (phase == 0)
        {
            return linesBefore < scrollOff ? Math.Max(range.Minimum, offset - 1) : offset;
        }

        return linesAfter < scrollOff ? Math.Min(range.Maximum, offset + 1) : offset;
    }

    // The lines shown before the cursor's entry and after it when the list starts at offset.
    private static (int Before, int After) LinesAround(FzfSelection selection, IFzfListViewport viewport, int offset)
    {
        int maxLines = viewport.MaxItems;
        int count = selection.Results.Count;
        int cursor = selection.Cursor;
        if (!viewport.CanSpanMultiLines)
        {
            int before = cursor - offset;
            return (before, maxLines - (before + 1 + viewport.Gap));
        }

        int cursorLines = cursor < count ? viewport.MeasureItem(cursor, maxLines).Lines : 1 + viewport.Gap;
        int linesBefore = 0;
        for (int position = offset; position < cursor && position < count; position++)
        {
            linesBefore += viewport.MeasureItem(position, maxLines - linesBefore - cursorLines).Lines;
        }

        return (linesBefore, maxLines - (linesBefore + cursorLines));
    }

    private readonly record struct OffsetRange(int Minimum, int Maximum);

    // fzf's add closure in constrain: counts the entries that fit, an overflowing last one only when it is the first.
    private sealed class ScreenFill(IFzfListViewport viewport, int maxLines)
    {
        public int ItemsFound { get; private set; }

        public int LinesSum { get; private set; }

        public bool Add(int position)
        {
            FzfItemLines measured = viewport.MeasureItem(position, maxLines - LinesSum);
            LinesSum += measured.Lines;
            if (LinesSum >= maxLines)
            {
                ItemsFound += ItemsFound == 0 || !measured.Overflow ? 1 : 0;
                return false;
            }

            ItemsFound++;
            return true;
        }
    }
}
