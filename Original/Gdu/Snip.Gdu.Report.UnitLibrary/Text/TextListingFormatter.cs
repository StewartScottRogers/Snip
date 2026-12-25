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
    /// <returns>The listing's lines, each made when it is asked for, so that a listing far larger than its tree is never held whole.</returns>
    public static IEnumerable<string> FormatLines(DiskListing listing, TextListingOptions options)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(options);
        return listing.Entries.Select(entry => Line(entry, listing, options));
    }

    private static string Line(ListingEntry entry, DiskListing listing, TextListingOptions options)
    {
        string size = DiskSizeText.Format(options.ShowApparentSize ? entry.Item.ApparentSize : entry.Item.DiskUsage, options).PadLeft(SizeWidth);
        return listing.Kind == ListingKind.DirectoryChildren
            ? ChildLine(entry, size, listing.IsUnderVirtualTop, options)
            : size + " " + options.Shown(entry.DisplayPath) + "\n";
    }

    private static string ChildLine(ListingEntry entry, string size, bool isUnderVirtualTop, TextListingOptions options)
    {
        StringBuilder line = new();
        line.Append(entry.Item.Flag).Append(' ').Append(size).Append(' ');
        if (options.ShowItemCount)
        {
            line.Append(ItemCountText.Format(DisplayedItemCount(entry.Item)).PadLeft(ItemCountWidth)).Append(' ');
        }

        bool isDirectory = entry.Item is DiskDirectory;
        string name = (isDirectory && !isUnderVirtualTop ? "/" : string.Empty) + options.Shown(entry.DisplayPath);
        return line.Append(SymlinkTargetText.Format(entry.Item, name, options, static linkName => linkName)).Append('\n').ToString();
    }

    // gdu's DisplayedItemCount: a directory's count leaves out the directory itself.
    private static long DisplayedItemCount(DiskItem item) => item is DiskDirectory ? item.ItemCount - 1 : item.ItemCount;
}
