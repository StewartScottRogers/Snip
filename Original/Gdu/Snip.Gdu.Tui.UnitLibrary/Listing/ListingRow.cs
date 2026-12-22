using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Listing;

/// <summary>One row of the listing.</summary>
/// <param name="Item">The item, or <see langword="null"/> for the <c>/..</c> row.</param>
/// <param name="IsIgnored">Whether the item is left out of the totals and the other items' bars (the I key).</param>
internal readonly record struct ListingRow(DiskItem? Item, bool IsIgnored);
