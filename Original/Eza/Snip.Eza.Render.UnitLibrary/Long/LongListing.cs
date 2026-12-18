using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Long;

/// <summary>The entries of one long view and how its header is printed.</summary>
/// <param name="Columns">The columns, from <see cref="LongColumnSelection.Select"/>.</param>
/// <param name="Rows">The entries, each with one cell per column.</param>
/// <param name="Header">Whether <c>-h</c>/<c>--header</c> prints a header line.</param>
/// <param name="UnderlineHeader">Whether colour is on, so each header is painted in <see cref="HeaderStyle"/>.</param>
/// <param name="Windows">Whether the permissions column holds Windows attributes, headed <c>Mode</c>.</param>
public sealed record LongListing(IReadOnlyList<LongColumn> Columns, IReadOnlyList<LongRow> Rows, bool Header, bool UnderlineHeader, bool Windows)
{
    /// <summary>
    /// Gets the style each header is painted in while colour is on: the theme's <c>hd</c>, or <see langword="null"/> for eza's
    /// default <c>hd</c>, an underline (<c>ESC[4m</c>). Measured on eza 0.23.5: <c>EZA_COLORS="hd=38;5;18"</c> paints each header
    /// <c>ESC[38;5;18mModeESC[0m</c>, and <c>hd=0</c> leaves the headers bare.
    /// </summary>
    public AnsiStyle? HeaderStyle { get; init; }
}
