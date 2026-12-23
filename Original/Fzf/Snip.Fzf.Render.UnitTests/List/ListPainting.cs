using Snip.Fzf.Options;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>Paints result lists for the list tests: fzf's options parsed, the dark 256-colour theme, the whole frame the list.</summary>
internal static class ListPainting
{
    /// <summary>The settings and styles fzf's options give.</summary>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The list settings and the styles.</returns>
    public static (FzfListSettings Settings, FzfStyles Styles) Of(params string[] arguments)
    {
        FzfOptions options = FzfStylesMeasured.OptionsOf(arguments);
        return (FzfListSettings.From(options, _ => null), FzfStyles.From(options, _ => null, TerminalColourDepth.Extended256));
    }

    /// <summary>Paints <paramref name="view"/> into a whole frame of the given size.</summary>
    /// <param name="view">What the list shows.</param>
    /// <param name="columns">The frame's columns.</param>
    /// <param name="rows">The frame's rows.</param>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The frame.</returns>
    public static ScreenFrame Paint(FzfListView view, int columns, int rows, params string[] arguments)
    {
        (FzfListSettings settings, FzfStyles styles) = Of(arguments);
        ScreenFrame frame = new(new TerminalSize(columns, rows));
        PaintInto(frame, new FzfListArea(0, 0, rows, columns), view, settings, styles);
        return frame;
    }

    /// <summary>Paints <paramref name="view"/> into an area of a frame, without a scroll bar.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="area">The list's rectangle.</param>
    /// <param name="view">What the list shows.</param>
    /// <param name="settings">The list settings; every option beyond them has its default.</param>
    /// <param name="styles">The styles.</param>
    public static void PaintInto(ScreenFrame frame, FzfListArea area, FzfListView view, FzfListSettings settings, FzfStyles styles)
    {
        FzfAdvancedListSettings advanced = FzfAdvancedListSettings.Default with { List = settings, Scrollbar = string.Empty };
        FzfAdvancedListView results = new([.. view.Items.Select(item => new FzfAdvancedListItem(item))], view.CurrentIndex)
        {
            NthCoversWholeLine = view.NthCoversWholeLine,
            HasRightNeighbour = view.ScrollbarColumns > 0,
        };
        new FzfAdvancedListPainter(advanced, styles).Paint(frame, area, results);
    }

    /// <summary>Paints one line, the current one when <paramref name="current"/> is set, in a frame one row high.</summary>
    /// <param name="item">The result.</param>
    /// <param name="columns">The frame's columns.</param>
    /// <param name="current">Whether the cursor is on it.</param>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The frame.</returns>
    public static ScreenFrame PaintOne(FzfListItem item, int columns, bool current, params string[] arguments) =>
        Paint(new FzfListView([item], current ? 0 : -1), columns, 1, arguments);

    /// <summary>The styles of the dark 256-colour theme with <paramref name="arguments"/>.</summary>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The styles.</returns>
    public static FzfStyles StylesOf(params string[] arguments) => Of(arguments).Styles;
}
