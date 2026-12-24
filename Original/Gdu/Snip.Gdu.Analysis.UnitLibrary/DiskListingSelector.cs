using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>Chooses and orders what gdu's non-interactive mode prints for a scanned tree (gdu's <c>printAnalyzedDir</c>): the top files, the items to a depth, the total, or the root's children.</summary>
public static class DiskListingSelector
{
    /// <summary>Selects the listing for a scanned tree: a file root is always its total; otherwise <c>--top</c> wins over <c>--depth</c>, which wins over <c>--summarize</c>.</summary>
    /// <param name="root">The scanned tree's root, with its totals computed.</param>
    /// <param name="options">The options that choose and order the report.</param>
    /// <returns>The listing, in gdu's order, which reads the tree as its entries are asked for.</returns>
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
            return new(ListingKind.ItemsToDepth, ItemsToDepth(directory, options, order), false);
        }

        return options.Summarize ? Total(root, order) : Children(directory, options, order);
    }

    private static DiskListing Total(DiskItem root, DiskItemOrder order) =>
        new(ListingKind.Total, [new ListingEntry(root, order.BaseName(root), 0)], false);

    private static DiskListing Children(DiskDirectory directory, ListingOptions options, DiskItemOrder order)
    {
        bool underVirtualTop = DiskItemOrder.IsVirtualTop(directory);
        IReadOnlyList<DiskItem> children = order.Sort(directory.Children, options.ListingSortKey, options.ListingSortOrder);
        return new(ListingKind.DirectoryChildren, children.Select(child => new ListingEntry(child, underVirtualTop ? child.FullPath : child.Name, 1)), underVirtualTop);
    }

    private static DiskListing TopFiles(DiskDirectory directory, ListingOptions options, DiskItemOrder order)
    {
        TopFileList top = new(options.Top, options.SizeSortKey, order);
        WalkFiles(directory, top, order);
        return new(ListingKind.TopFiles, top.Sort(top.Entries, DiskSortOrder.Descending).Select(file => file with { DisplayPath = file.Item.FullPath }), false);
    }

    // gdu walks each directory largest disk usage first whatever the shown size, which decides which of equal files are kept.
    // The directories being walked are kept on the heap, so a deep tree cannot use up the stack. An imported file's path is
    // joined from every name above it, so only the files kept in the end get theirs.
    private static void WalkFiles(DiskDirectory directory, TopFileList top, DiskItemOrder order)
    {
        Stack<IEnumerator<DiskItem>> open = new([LargestFirst(directory, order)]);
        while (open.TryPeek(out IEnumerator<DiskItem>? items))
        {
            if (!items.MoveNext())
            {
                open.Pop();
                continue;
            }

            if (items.Current is DiskDirectory child)
            {
                open.Push(LargestFirst(child, order));
                continue;
            }

            top.Add(new ListingEntry(items.Current, items.Current.Name, open.Count));
        }
    }

    private static IEnumerator<DiskItem> LargestFirst(DiskDirectory directory, DiskItemOrder order) =>
        order.Sort(directory.Children, DiskSortKey.Size, DiskSortOrder.Descending).GetEnumerator();

    private static IEnumerable<ListingEntry> ItemsToDepth(DiskDirectory directory, ListingOptions options, DiskItemOrder order)
    {
        // The items still to list are kept on the heap, so a deep tree cannot use up the stack. No path is kept once its line is made.
        Stack<(DiskItem Item, int Depth)> pending = new([(directory, 0)]);
        while (pending.TryPop(out (DiskItem Item, int Depth) next))
        {
            yield return new ListingEntry(next.Item, DiskItemOrder.IsVirtualTop(next.Item) ? DiskItemOrder.VirtualTopName : next.Item.FullPath, next.Depth);
            if (next.Depth < options.Depth && next.Item is DiskDirectory listed)
            {
                foreach (DiskItem child in order.Sort(listed.Children, options.ListingSortKey, options.ListingSortOrder).Reverse())
                {
                    pending.Push((child, next.Depth + 1));
                }
            }
        }
    }
}
