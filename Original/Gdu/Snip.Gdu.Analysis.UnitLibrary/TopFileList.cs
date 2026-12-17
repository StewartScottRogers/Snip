namespace Snip.Gdu.Analysis;

/// <summary>The largest files seen so far, as gdu's <c>TopList</c> keeps them: a file joins when it is larger than the smallest kept or the list is not full.</summary>
/// <param name="count">How many files to keep, at least 1.</param>
/// <param name="key">The size key files are ranked by.</param>
/// <param name="order">The order that ranks and breaks ties.</param>
internal sealed class TopFileList(int count, DiskSortKey key, DiskItemOrder order)
{
    private IReadOnlyList<ListingEntry> _entries = [];
    private long _smallestSize;

    /// <summary>Gets the kept files' entries, smallest first.</summary>
    public IReadOnlyList<ListingEntry> Entries => _entries;

    /// <summary>Offers a file's entry to the list.</summary>
    /// <param name="file">The file's entry.</param>
    public void Add(ListingEntry file)
    {
        if (RankedSize(file) <= _smallestSize && _entries.Count >= count)
        {
            return;
        }

        IReadOnlyList<ListingEntry> sorted = Sort([.. _entries, file], DiskSortOrder.Ascending);
        _entries = sorted.Count > count ? [.. sorted.Skip(1)] : sorted;
        _smallestSize = RankedSize(_entries[0]);
    }

    /// <summary>Sorts entries by their items' ranked size, ties by base name, keeping the given order of full ties.</summary>
    /// <param name="entries">The entries.</param>
    /// <param name="direction">Which way.</param>
    /// <returns>The entries sorted.</returns>
    public IReadOnlyList<ListingEntry> Sort(IEnumerable<ListingEntry> entries, DiskSortOrder direction) =>
        direction == DiskSortOrder.Ascending
            ? [.. entries.Order(Comparer<ListingEntry>.Create((first, second) => order.Compare(first.Item, second.Item, key)))]
            : [.. entries.Order(Comparer<ListingEntry>.Create((first, second) => order.Compare(second.Item, first.Item, key)))];

    private long RankedSize(ListingEntry entry) => key == DiskSortKey.ApparentSize ? entry.Item.ApparentSize : entry.Item.DiskUsage;
}
