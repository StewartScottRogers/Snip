using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.List;

/// <summary>One result for a row painter to draw, with everything the drawing depends on.</summary>
/// <param name="Item">The result.</param>
/// <param name="Index">Its index among the visible results, from zero; odd ones take the alternate colours.</param>
/// <param name="Line">The list line it starts on, from zero at the list's start (the bottom in the default layout).</param>
/// <param name="Area">The list's rectangle.</param>
/// <param name="View">What the whole list shows.</param>
/// <param name="Settings">The list options.</param>
/// <param name="Styles">The theme's styles.</param>
public sealed record FzfListRow(FzfListItem Item, int Index, int Line, FzfListArea Area, FzfListView View, FzfListSettings Settings, FzfStyles Styles)
{
    /// <summary>Whether the cursor is on this result.</summary>
    public bool IsCurrent => View.CurrentIndex == Index;

    /// <summary>The frame row of list line <paramref name="line"/>: lines grow upwards from the bottom in the default layout, downwards otherwise.</summary>
    /// <param name="line">The list line, from zero.</param>
    /// <returns>The frame row.</returns>
    public int FrameRowOf(int line) => FzfListPainter.FrameRow(Area, Settings.Layout, line);
}
