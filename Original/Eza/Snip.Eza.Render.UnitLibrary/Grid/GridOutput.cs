namespace Snip.Eza.Render.Grid;

/// <summary>Chooses between eza's one-line and grid layouts for a listing.</summary>
public static class GridOutput
{
    /// <summary>
    /// Lays the cells out one per line under <c>-1</c> or when there is no width, and otherwise
    /// in a grid that fits the width.
    /// </summary>
    /// <param name="cells">The cells in the order they are listed.</param>
    /// <param name="oneLine">Whether <c>-1</c>/<c>--oneline</c> was given.</param>
    /// <param name="direction">Whether the grid fills down (<c>-G</c>) or across (<c>-x</c>).</param>
    /// <param name="width">The width from <see cref="GridWidth.Resolve"/>, or <see langword="null"/>.</param>
    /// <returns>The listing's text.</returns>
    public static string Render(IReadOnlyList<GridCell> cells, bool oneLine, GridDirection direction, ulong? width) =>
        oneLine || width is null
            ? OneLineLayout.Render(cells)
            : GridLayout.Render(cells, direction, width.Value);
}
