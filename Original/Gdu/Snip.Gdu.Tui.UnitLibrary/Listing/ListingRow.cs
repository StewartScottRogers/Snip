using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Listing;

/// <summary>One row of the listing.</summary>
/// <param name="Item">The item, or <see langword="null"/> for the <c>/..</c> row. On a collapsed row, the last directory of the chain.</param>
/// <param name="IsIgnored">Whether the item is left out of the totals and the other items' bars (the I key).</param>
internal readonly record struct ListingRow(DiskItem? Item, bool IsIgnored)
{
    /// <summary>Gets the chain of directories a collapsed row shows (<c>--collapse-path</c>), or <see langword="null"/>.</summary>
    public CollapsedPath? Collapsed { get; init; }
}
