namespace Snip.Eza.Render.Long;

/// <summary>Chooses between eza's long and grid-details views for a <c>-l</c> listing.</summary>
public static class LongOutput
{
    /// <summary>
    /// Lays the listing out as grid-details when <c>-G</c>/<c>--grid</c> was given, the width is known and the grid fills enough
    /// lines, and as a long table otherwise (eza 0.23.5 prints <c>-l -x</c> as a long table).
    /// </summary>
    /// <param name="table">The listing as the long table prints it: links with their targets.</param>
    /// <param name="grid">The listing as the grid-details view prints it, without them, or <see langword="null"/> without <c>-G</c>/<c>--grid</c>.</param>
    /// <param name="width">The width from <see cref="Grid.GridWidth.Resolve"/>, or <see langword="null"/>.</param>
    /// <param name="minimumGridRows">The fewest lines the grid is used for, from <see cref="Grid.GridRows.Resolve"/>.</param>
    /// <returns>The listing's text.</returns>
    public static string Render(LongListing table, LongListing? grid, ulong? width, ulong minimumGridRows = 0) =>
        (grid is not null && width is ulong known ? GridDetailsLayout.Render(grid, known, minimumGridRows) : null) ?? LongLayout.Render(table);
}
