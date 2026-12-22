using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Draws fzf 0.76.0's footer (<c>printFooter</c> in <c>src/terminal.go</c>, MIT): the first <c>--footer</c> lines its
/// section has room for, reading downwards, from the column the list's text starts in.
/// </summary>
/// <param name="listSettings">The list options, whose layout, signs, tab stop, ellipsis and scrolling the footer shares.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfFooterPainter(FzfListSettings listSettings, FzfStyles styles)
{
    /// <summary>Draws <paramref name="lines"/>; nothing when the layout has no footer.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    /// <param name="lines">The lines of the <c>--footer</c> text (<see cref="FzfSectionLines.Of"/>), colour codes included; fzf shows their colours without <c>--ansi</c> too.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout, IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(lines);
        if (layout.Footer is null)
        {
            return;
        }

        FzfSectionWindow window = FzfSectionWindow.Of(frame, layout, layout.Footer, styles.Footer, listSettings.Layout, styles);
        int indent = FzfSectionIndent.Of(layout, layout.Footer, listSettings);
        int maxWidth = window.Area.Width - indent - layout.ScrollbarColumns;
        IReadOnlyList<FzfListItem> items = FzfAnsiLines.Of(lines.Take(window.Area.Height));
        for (int index = 0; index < items.Count; index++)
        {
            int line = window.CountsFromTop ? index : items.Count - index - 1;
            FzfSectionText.WriteLine(window.Clear(line), items[index], indent, maxWidth, styles.Footer, window.Plain, listSettings);
        }
    }
}
