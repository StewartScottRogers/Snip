using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Draws fzf 0.76.0's header (<c>printHeader</c> and <c>printHeaderImpl</c> in <c>src/terminal.go</c>, MIT): the
/// <c>--header</c> text and the <c>--header-lines</c>, in the sections the layout gives them or inside the list beside the
/// input. Lines start in the column the list's text starts in; those with no room are left out.
/// </summary>
/// <param name="listSettings">The list options, whose layout, signs, tab stop, ellipsis and scrolling the header shares.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfHeaderPainter(FzfListSettings listSettings, FzfStyles styles)
{
    /// <summary>Draws the header; nothing when the layout gives it no lines.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    /// <param name="view">What the header shows.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout, FzfHeaderView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(view);
        PaintTextSection(frame, layout, view);
        PaintLinesSection(frame, layout, view);
    }

    /// <summary>The header text, with the header lines past it unless they have a section of their own.</summary>
    private void PaintTextSection(ScreenFrame frame, FzfScreenLayout layout, FzfHeaderView view)
    {
        if (layout.Header is not null || layout.HeaderLinesInList > 0)
        {
            FzfSectionWindow window = FzfSectionWindow.Of(frame, layout, layout.Header, styles.Header, listSettings.Layout, styles);
            int firstLine = layout.Header is null ? layout.InputLinesInList : 0;
            PaintLines(window, layout, layout.Header, firstLine, view with { Lines = layout.HeaderLines is null ? view.Lines : [] });
        }
    }

    private void PaintLinesSection(ScreenFrame frame, FzfScreenLayout layout, FzfHeaderView view)
    {
        if (layout.HeaderLines is not null)
        {
            // Header lines above a reverse list read downwards, as the list does.
            FzfLayout direction = listSettings.Layout == FzfLayout.Default ? FzfLayout.Default : FzfLayout.Reverse;
            FzfSectionWindow window = FzfSectionWindow.Of(frame, layout, layout.HeaderLines, styles.Header, direction, styles);
            PaintLines(window, layout, layout.HeaderLines, 0, view with { Text = [] });
        }
    }

    private void PaintLines(FzfSectionWindow window, FzfScreenLayout layout, FzfSection? section, int firstLine, FzfHeaderView view)
    {
        int indent = FzfSectionIndent.Of(layout, section, listSettings);
        int maxWidth = window.Area.Width - indent - layout.ScrollbarColumns;
        int height = Math.Min(section is null ? layout.HeaderLinesInList : int.MaxValue, window.Area.Height);
        foreach ((int line, FzfListItem item) in PlacedText(window, firstLine, view.Text).Concat(PlacedLines(firstLine + view.Text.Count, WithBlanks(view, height))))
        {
            if (window.Holds(line))
            {
                FzfSectionText.WriteLine(window, line, item, indent, maxWidth, styles.Header, listSettings);
            }
        }
    }

    /// <summary>
    /// The header text on the lines that read downwards on the screen. Text with no room is dropped before its colours are
    /// read, so a colour it leaves on does not carry over.
    /// </summary>
    private static IEnumerable<(int Line, FzfListItem Item)> PlacedText(FzfSectionWindow window, int firstLine, IReadOnlyList<string> text)
    {
        (int Line, string Text)[] shown = [.. text
            .Select((line, index) => (Line: firstLine + (window.CountsFromTop ? index : text.Count - index - 1), Text: line))
            .Where(placed => window.Holds(placed.Line))];
        return shown.Select(placed => placed.Line).Zip(FzfAnsiLines.Of(shown.Select(placed => placed.Text)));
    }

    /// <summary>fzf's <c>UpdateHeader</c>: once the first header line is read, those still to come are blank lines up to the <paramref name="height"/> of the header, which is no more than its window's.</summary>
    private static IReadOnlyList<FzfListItem> WithBlanks(FzfHeaderView view, int height) =>
        view.Lines.Count == 0 ? [] : [.. view.Lines, .. Enumerable.Repeat(new FzfListItem(string.Empty), Math.Max(0, height - view.Text.Count - view.Lines.Count))];

    private static IEnumerable<(int Line, FzfListItem Item)> PlacedLines(int firstLine, IReadOnlyList<FzfListItem> lines) =>
        lines.Select((item, index) => (firstLine + index, item));
}
