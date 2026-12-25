using System.Text;
using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Text.Colour;

/// <summary>Prints a gdu listing as gdu's non-interactive mode prints it to a terminal without <c>-c</c> (gdu's <c>printItem</c>, <c>printItemPath</c> and <c>printTotalItem</c> with <c>UseColors</c> on), one line each ending in <c>\n</c>.</summary>
/// <remarks>gdu pads the painted text, escapes included, to <c>%23s</c>, <c>%25s</c> and <c>%20s</c>, so a painted size shows in a column as wide as the plain listing's and a longer one pushes the line right.</remarks>
public static class ColouredTextListingFormatter
{
    private const int SizeWidth = 23;

    private const int ItemCountWidth = 25;

    private const int PathSizeWidth = 20;

    /// <summary>Formats a listing: a directory's children as flag, size, optional item count and name (a directory's name in blue, after <c>/</c> unless the listed items are scanned roots); the top files and the items to a depth as size and path (a directory's in blue); the total as size and name.</summary>
    /// <param name="listing">The listing, in gdu's order.</param>
    /// <param name="options">How each size and line is shown.</param>
    /// <param name="colours">How sizes, counts and directories are painted.</param>
    /// <returns>The listing's lines, each made when it is asked for, so that a listing far larger than its tree is never held whole.</returns>
    public static IEnumerable<string> FormatLines(DiskListing listing, TextListingOptions options, BoldColourText colours)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(colours);
        return listing.Entries.Select(entry => Line(entry, listing, options, colours));
    }

    private static string Line(ListingEntry entry, DiskListing listing, TextListingOptions options, BoldColourText colours)
    {
        string size = ColouredSizeText.FormatSize(options.ShowApparentSize ? entry.Item.ApparentSize : entry.Item.DiskUsage, options, colours);
        return listing.Kind switch
        {
            ListingKind.DirectoryChildren => ChildLine(entry, size, listing.IsUnderVirtualTop, options, colours),
            ListingKind.Total => size.PadLeft(PathSizeWidth) + " " + options.Shown(entry.DisplayPath) + "\n",
            _ => size.PadLeft(PathSizeWidth) + " " + DirectoryInBlue(entry.Item, options.Shown(entry.DisplayPath), colours) + "\n",
        };
    }

    private static string ChildLine(ListingEntry entry, string size, bool isUnderVirtualTop, TextListingOptions options, BoldColourText colours)
    {
        StringBuilder line = new();
        line.Append(entry.Item.Flag).Append(' ').Append(size.PadLeft(SizeWidth)).Append(' ');
        if (options.ShowItemCount)
        {
            line.Append(ColouredSizeText.FormatItemCount(DisplayedItemCount(entry.Item), colours).PadLeft(ItemCountWidth)).Append(' ');
        }

        string name = (entry.Item is DiskDirectory && !isUnderVirtualTop ? "/" : string.Empty) + options.Shown(entry.DisplayPath);
        string painted = DirectoryInBlue(entry.Item, name, colours);
        return line.Append(SymlinkTargetText.Format(entry.Item, painted, options, colours.Cyan)).Append('\n').ToString();
    }

    private static string DirectoryInBlue(DiskItem item, string name, BoldColourText colours) => item is DiskDirectory ? colours.Blue(name) : name;

    // gdu's DisplayedItemCount: a directory's count leaves out the directory itself.
    private static long DisplayedItemCount(DiskItem item) => item is DiskDirectory ? item.ItemCount - 1 : item.ItemCount;
}
