namespace Snip.Eza.Render.Long;

/// <summary>Chooses between eza's long and grid-details views for a <c>-l</c> listing.</summary>
public static class LongOutput
{
    /// <summary>
    /// Lays the listing out as grid-details when <c>-G</c>/<c>--grid</c> was given and the width
    /// is known, and as a long table otherwise (eza 0.23.5 prints <c>-l -x</c> as a long table).
    /// </summary>
    /// <param name="listing">The columns, entries and header settings.</param>
    /// <param name="grid">Whether <c>-G</c>/<c>--grid</c> was given.</param>
    /// <param name="width">The width from <see cref="Grid.GridWidth.Resolve"/>, or <see langword="null"/>.</param>
    /// <returns>The listing's text.</returns>
    public static string Render(LongListing listing, bool grid, ulong? width) =>
        grid && width is ulong known ? GridDetailsLayout.Render(listing, known) : LongLayout.Render(listing);
}
