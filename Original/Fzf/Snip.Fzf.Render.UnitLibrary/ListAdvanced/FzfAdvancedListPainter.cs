using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Draws fzf 0.76.0's result list (<c>printList</c> in <c>src/terminal.go</c>, MIT) with every list option: wrapped and
/// multi-line results, gaps, frozen fields, the scroll bar, jump labels and raw mode. Each visible result is drawn from the
/// list's start by <see cref="FzfItemRowPainter"/>, then blank lines to the list's end, then the scroll bar.
/// </summary>
/// <param name="settings">The list options.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfAdvancedListPainter(FzfAdvancedListSettings settings, FzfStyles styles)
{
    /// <summary>Draws <paramref name="view"/> into <paramref name="area"/> of <paramref name="frame"/>.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="area">The list's rectangle, inside the frame, the scroll bar's column included.</param>
    /// <param name="view">What the list shows.</param>
    public void Paint(ScreenFrame frame, FzfListArea area, FzfAdvancedListView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(view);
        bool hasScrollbar = settings.Scrollbar.Length > 0;
        FzfListView rows = new([.. view.Items.Select(item => item.Item)], view.CurrentIndex)
        {
            NthCoversWholeLine = view.NthCoversWholeLine,
            ScrollbarColumns = hasScrollbar || view.HasRightNeighbour ? 1 : 0,
        };
        PaintBlankLines(frame, area, PaintResults(frame, area, rows, new FzfItemRowPainter(settings, view)), area.Columns - rows.ScrollbarColumns);
        if (hasScrollbar && area.Columns > 0)
        {
            FzfListScrollbar.Paint(frame, area, view, settings, styles);
        }
    }

    /// <summary>Draws the results there are rows for and gives the list lines they took.</summary>
    private int PaintResults(ScreenFrame frame, FzfListArea area, FzfListView view, FzfItemRowPainter painter)
    {
        int line = 0;
        for (int index = 0; index < view.Items.Count && line < area.Rows; index++)
        {
            line += painter.Paint(frame, new FzfListRow(view.Items[index], index, line, area, view, settings.List, styles));
        }

        return line;
    }

    private void PaintBlankLines(ScreenFrame frame, FzfListArea area, int firstLine, int columns)
    {
        CellStyle blank = FzfRowStyles.Plain(styles);
        for (int line = firstLine; line < area.Rows; line++)
        {
            new FzfRowWriter(frame, area.FrameRowOf(line, settings.List.Layout), area.Left, columns).Fill(columns, blank);
        }
    }
}
