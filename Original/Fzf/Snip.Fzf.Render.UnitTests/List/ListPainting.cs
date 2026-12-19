using Snip.Fzf.Options;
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
        new FzfListPainter(settings, styles).Paint(frame, new FzfListArea(0, 0, rows, columns), view);
        return frame;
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
