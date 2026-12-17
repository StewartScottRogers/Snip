using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>Chooses and orders what gdu's non-interactive mode prints for a scanned tree (gdu's <c>printAnalyzedDir</c>): the top files, the items to a depth, the total, or the root's children.</summary>
public static class DiskListingSelector
{
    /// <summary>Selects the listing for a scanned tree: a file root is always its total; otherwise <c>--top</c> wins over <c>--depth</c>, which wins over <c>--summarize</c>.</summary>
    /// <param name="root">The scanned tree's root, with its totals computed.</param>
    /// <param name="options">The options that choose and order the report.</param>
    /// <returns>The listing, in gdu's order.</returns>
    public static DiskListing Select(DiskItem root, ListingOptions options)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(options);
        DiskItemOrder order = new(options.DirectorySeparator);
        if (root is not DiskDirectory directory)
        {
            return Total(root, order);
        }

        if (options.Top > 0)
        {
            return TopFiles(directory, options, order);
        }

        if (options.Depth > 0)
        {
            return ItemsToDepth(directory, options, order);
        }

        return options.Summarize ? Total(root, order) : Children(directory, options, order);
    }

    private static DiskListing Total(DiskItem root, DiskItemOrder order) =>
        new(ListingKind.Total, [new ListingEntry(root, order.BaseName(root), 0)], false);

    private static DiskListing Children(DiskDirectory directory, ListingOptions options, DiskItemOrder order)
    {
        bool underVirtualTop = DiskItemOrder.IsVirtualTop(directory);
        IReadOnlyList<DiskItem> children = order.Sort(directory.Children, options.ListingSortKey, options.ListingSortOrder);
        return new(ListingKind.DirectoryChildren, [.. children.Select(child => new ListingEntry(child, underVirtualTop ? child.FullPath : child.Name, 1))], underVirtualTop);
    }

    private static DiskListing TopFiles(DiskDirectory directory, ListingOptions options, DiskItemOrder order)
    {
        TopFileList top = new(options.Top, options.SizeSortKey, order);
        WalkFiles(directory, 0, top, order);
        return new(ListingKind.TopFiles, top.Sort(top.Entries, DiskSortOrder.Descending), false);
    }

    // gdu walks each directory largest disk usage first whatever the shown size, which decides which of equal files are kept.
    private static void WalkFiles(DiskDirectory directory, int depth, TopFileList top, DiskItemOrder order)
    {
        foreach (DiskItem item in order.Sort(directory.Children, DiskSortKey.Size, DiskSortOrder.Descending))
        {
            if (item is DiskDirectory child)
            {
                WalkFiles(child, depth + 1, top, order);
                continue;
            }

            top.Add(new ListingEntry(item, item.FullPath, depth + 1));
        }
    }

    private static DiskListing ItemsToDepth(DiskDirectory directory, ListingOptions options, DiskItemOrder order)
    {
        List<ListingEntry> entries = [];
        AddToDepth(directory, 0, options, order, entries);
        return new(ListingKind.ItemsToDepth, entries, false);
    }

    private static void AddToDepth(DiskItem item, int depth, ListingOptions options, DiskItemOrder order, List<ListingEntry> entries)
    {
        entries.Add(new ListingEntry(item, DiskItemOrder.IsVirtualTop(item) ? DiskItemOrder.VirtualTopName : item.FullPath, depth));
        if (depth >= options.Depth || item is not DiskDirectory directory)
        {
            return;
        }

        foreach (DiskItem child in order.Sort(directory.Children, options.ListingSortKey, options.ListingSortOrder))
        {
            AddToDepth(child, depth + 1, options, order, entries);
        }
    }
}
