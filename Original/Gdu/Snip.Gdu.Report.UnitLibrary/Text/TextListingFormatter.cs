using System.Text;
using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Text;

/// <summary>Prints a gdu listing as gdu's non-interactive mode prints it to a pipe (gdu's <c>printItem</c>, <c>printItemPath</c> and <c>printTotalItem</c>), one line each ending in <c>\n</c>.</summary>
public static class TextListingFormatter
{
    private const int SizeWidth = 9;

    private const int ItemCountWidth = 11;

    /// <summary>Formats a listing: a directory's children as flag, size, optional item count and name (a directory's name after <c>/</c> unless the listed items are scanned roots); the top files, the items to a depth and the total as size and path.</summary>
    /// <param name="listing">The listing, in gdu's order.</param>
    /// <param name="options">How each size and line is shown.</param>
    /// <returns>The listing's text.</returns>
    public static string Format(DiskListing listing, TextListingOptions options)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(options);
        StringBuilder text = new();
        foreach (ListingEntry entry in listing.Entries)
        {
            string size = DiskSizeText.Format(options.ShowApparentSize ? entry.Item.ApparentSize : entry.Item.DiskUsage, options).PadLeft(SizeWidth);
            if (listing.Kind == ListingKind.DirectoryChildren)
            {
                AppendChildLine(text, entry, size, listing.IsUnderVirtualTop, options);
                continue;
            }

            text.Append(size).Append(' ').Append(entry.DisplayPath).Append('\n');
        }

        return text.ToString();
    }

    private static void AppendChildLine(StringBuilder text, ListingEntry entry, string size, bool isUnderVirtualTop, TextListingOptions options)
    {
        text.Append(entry.Item.Flag).Append(' ').Append(size).Append(' ');
        if (options.ShowItemCount)
        {
            text.Append(ItemCountText.Format(DisplayedItemCount(entry.Item)).PadLeft(ItemCountWidth)).Append(' ');
        }

        bool isDirectory = entry.Item is DiskDirectory;
        string name = (isDirectory && !isUnderVirtualTop ? "/" : string.Empty) + entry.DisplayPath;
        text.Append(SymlinkTargetText.Format(entry.Item, name, options.ShowSymlinkTarget, static linkName => linkName)).Append('\n');
    }

    // gdu's DisplayedItemCount: a directory's count leaves out the directory itself.
    private static long DisplayedItemCount(DiskItem item) => item is DiskDirectory ? item.ItemCount - 1 : item.ItemCount;
}
