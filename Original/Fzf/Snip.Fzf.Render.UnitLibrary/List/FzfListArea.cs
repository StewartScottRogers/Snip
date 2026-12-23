using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Render.List;

/// <summary>The rectangle of a frame the result list is drawn in.</summary>
/// <param name="Top">The first row, from zero.</param>
/// <param name="Left">The first column, from zero.</param>
/// <param name="Rows">The rows the list has.</param>
/// <param name="Columns">The columns the list has, the scroll bar's column included.</param>
public readonly record struct FzfListArea(int Top, int Left, int Rows, int Columns)
{
    /// <summary>The frame row of list line <paramref name="line"/>: lines grow upwards from the bottom in the default layout, downwards otherwise.</summary>
    internal int FrameRowOf(int line, FzfLayout layout) => layout == FzfLayout.Default ? Top + Rows - 1 - line : Top + line;
}
