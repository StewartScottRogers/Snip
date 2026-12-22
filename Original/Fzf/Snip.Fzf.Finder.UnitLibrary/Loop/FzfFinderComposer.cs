using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Composes the finder's screen from the painters of Snip.Fzf.Render: the same look, view and time always give the same screen.</summary>
/// <param name="timeProvider">The clock the spinner turns by.</param>
internal sealed class FzfFinderComposer(TimeProvider timeProvider)
{
    /// <summary>Where the list's results go: the list window, less the input and header lines drawn in it.</summary>
    /// <param name="layout">Where each section is.</param>
    /// <param name="direction">The layout direction, which decides whether those lines are above or below the results.</param>
    /// <returns>The area, with no rows when nothing is left.</returns>
    public static FzfListArea ListAreaOf(FzfScreenLayout layout, FzfLayout direction)
    {
        FzfRectangle window = layout.List.Content;
        int otherLines = layout.InputLinesInList + layout.HeaderLinesInList;
        int top = direction == FzfLayout.Reverse ? window.Top + otherLines : window.Top;
        return new FzfListArea(top, window.Left, Math.Max(0, window.Height - otherLines), window.Width);
    }

    /// <summary>Composes one screen.</summary>
    /// <param name="size">The columns and rows the finder has.</param>
    /// <param name="layout">Where each section is.</param>
    /// <param name="look">How the sections look.</param>
    /// <param name="view">What they show.</param>
    /// <returns>The screen.</returns>
    public FzfFinderPicture Compose(TerminalSize size, FzfScreenLayout layout, FzfFinderLook look, FzfFinderView view)
    {
        ScreenFrame frame = new(size);
        PaintBorders(frame, layout, look);
        FzfListArea area = ListAreaOf(layout, look.Layout.Layout);
        if (area is { Rows: > 0, Columns: > 0 })
        {
            new FzfAdvancedListPainter(look.List, look.Styles).Paint(frame, area, view.List);
        }

        FzfPaintedInput input = new FzfInputPainter(look.Input, look.List.List, look.Styles).Paint(frame, layout, view.Input);
        new FzfInfoPainter(look.Info, look.List.List, look.Styles, timeProvider).Paint(frame, layout, view.Info with { InputEndColumn = input.EndColumn });
        new FzfHeaderPainter(look.List.List, look.Styles).Paint(frame, layout, view.Header);
        new FzfFooterPainter(look.List.List, look.Styles).Paint(frame, layout, look.Footer);
        return new FzfFinderPicture(frame, view.ShowsCursor ? input.Cursor : null, input.HorizontalOffset);
    }

    private static void PaintBorders(ScreenFrame frame, FzfScreenLayout layout, FzfFinderLook look)
    {
        if (layout.Border is FzfSection around)
        {
            FzfBorderLabel label = new(look.BorderLabel.Text, look.BorderLabel.Position, look.Styles.BorderLabel, look.List.List.Ellipsis);
            FzfBorderPainter.Paint(frame, around.Window, new FzfBorder(around.Border, look.SectionBorders.Unicode, look.Styles.Border, label));
        }

        FzfBorderLabel listLabel = new(look.ListLabel.Text, look.ListLabel.Position, look.Styles.ListLabel, look.List.List.Ellipsis);
        FzfBorderPainter.Paint(frame, layout.List.Window, new FzfBorder(layout.List.Border, look.SectionBorders.Unicode, look.Styles.ListBorder, listLabel));
        new FzfSectionBorderPainter(look.SectionBorders, look.List.List, look.Styles).Paint(frame, layout);
    }
}
