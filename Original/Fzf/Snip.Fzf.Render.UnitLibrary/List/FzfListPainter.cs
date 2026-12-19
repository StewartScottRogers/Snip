using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// Draws fzf 0.76.0's result list (<c>printList</c> in <c>src/terminal.go</c>, MIT): each visible result from the list's
/// start, by the first row painter that takes it or else as fzf's single-line row, then blank lines to the list's end.
/// The scroll bar's columns are left alone.
/// </summary>
/// <param name="settings">The list options.</param>
/// <param name="styles">The theme's styles.</param>
/// <param name="rowPainters">The painters asked first for each result, in order.</param>
public sealed class FzfListPainter(FzfListSettings settings, FzfStyles styles, IReadOnlyList<IFzfListRowPainter> rowPainters)
{
    private static readonly IFzfListRowPainter SingleLine = new FzfSingleLineRowPainter();

    /// <summary>A painter that draws every result as fzf's single-line row.</summary>
    /// <param name="settings">The list options.</param>
    /// <param name="styles">The theme's styles.</param>
    public FzfListPainter(FzfListSettings settings, FzfStyles styles)
        : this(settings, styles, [])
    {
    }

    /// <summary>Draws <paramref name="view"/> into <paramref name="area"/> of <paramref name="frame"/>.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="area">The list's rectangle, inside the frame.</param>
    /// <param name="view">What the list shows.</param>
    public void Paint(ScreenFrame frame, FzfListArea area, FzfListView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(view);
        int line = 0;
        for (int index = 0; index < view.Items.Count && line < area.Rows; index++)
        {
            FzfListRow row = new(view.Items[index], index, line, area, view, settings, styles);
            IFzfListRowPainter painter = rowPainters.FirstOrDefault(candidate => candidate.Paints(row)) ?? SingleLine;
            line += painter.Paint(frame, row);
        }

        CellStyle blank = FzfRowStyles.Plain(styles);
        for (; line < area.Rows; line++)
        {
            int right = area.Columns - view.ScrollbarColumns;
            new FzfRowWriter(frame, FrameRow(area, settings.Layout, line), area.Left, right).Fill(right, blank);
        }
    }

    /// <summary>The frame row of list line <paramref name="line"/>: lines grow upwards from the bottom in the default layout, downwards otherwise.</summary>
    internal static int FrameRow(FzfListArea area, FzfLayout layout, int line) =>
        layout == FzfLayout.Default ? area.Top + area.Rows - 1 - line : area.Top + line;
}
