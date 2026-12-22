using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Draws fzf 0.76.0's result list with every list option: wrapped and multi-line results, gaps, frozen fields, the scroll
/// bar, jump labels and raw mode. The rows are drawn through <see cref="FzfListPainter"/>'s <see cref="IFzfListRowPainter"/>.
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
        new FzfListPainter(settings.List, styles, [new FzfItemRowPainter(settings, view)]).Paint(frame, area, rows);
        if (hasScrollbar && area.Columns > 0)
        {
            FzfListScrollbar.Paint(frame, area, view, settings, styles);
        }
    }
}
