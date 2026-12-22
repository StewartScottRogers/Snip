using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>The list's scroll bar, as fzf 0.76.0's <c>getScrollbar</c> sizes it and <c>printBar</c> draws it (<c>src/terminal.go</c>, MIT).</summary>
internal static class FzfListScrollbar
{
    /// <summary>The list lines the bar covers, from the list's start; none when every result fits.</summary>
    /// <param name="averageLines">The lines a result takes on average.</param>
    /// <param name="total">How many results there are.</param>
    /// <param name="rows">The list's rows.</param>
    /// <param name="scrollOffset">The scroll offset.</param>
    /// <returns>The first line and the lines covered.</returns>
    public static (int Start, int Length) SpanOf(int averageLines, int total, int rows, int scrollOffset)
    {
        int lines = total * averageLines;
        if (lines <= rows)
        {
            return (0, 0);
        }

        int length = Math.Max(1, rows * rows / lines);
        int start = total == rows ? 0 : Math.Min(rows - length, ((rows * averageLines) - length) * scrollOffset / (lines - rows));
        return (start, length);
    }

    /// <summary>Draws the bar in the area's last column, blank where the bar is not.</summary>
    public static void Paint(ScreenFrame frame, FzfListArea area, FzfAdvancedListView view, FzfAdvancedListSettings settings, FzfStyles styles)
    {
        (int start, int length) = SpanOf(view.AverageLines, view.TotalResults, area.Rows, view.ScrollOffset);
        FzfLayout layout = settings.List.Layout;
        for (int line = 0; line < area.Rows; line++)
        {
            bool isBar = line >= start && line < start + length;
            FzfRowWriter writer = new(frame, FzfListPainter.FrameRow(area, layout, line), area.Left + area.Columns - 1, 1);
            writer.Write(isBar ? settings.Scrollbar : " ", isBar ? styles.Scrollbar : FzfRowStyles.Plain(styles));
        }
    }
}
