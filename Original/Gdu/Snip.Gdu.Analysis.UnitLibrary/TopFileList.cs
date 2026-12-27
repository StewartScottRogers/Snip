using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>The largest files seen so far, as gdu's <c>TopList</c> keeps them: a file joins when it is larger than the smallest kept or the list is not full.</summary>
/// <param name="count">How many files to keep, at least 1.</param>
/// <param name="key">The size key files are ranked by.</param>
/// <param name="order">The order that ranks and breaks ties.</param>
internal sealed class TopFileList(int count, DiskSortKey key, DiskItemOrder order)
{
    // The smallest kept file is at the front of the heap, so it is found and dropped without sorting the rest again.
    // Of files that tie on size and name, the one that joined first counts as the smaller.
    private readonly PriorityQueue<ListingEntry, (DiskItem Item, long Arrival)> _kept = new(
        Comparer<(DiskItem Item, long Arrival)>.Create((first, second) =>
        {
            int ranked = order.Compare(first.Item, second.Item, key);
            return ranked != 0 ? ranked : first.Arrival.CompareTo(second.Arrival);
        }));

    private long _arrivals;

    /// <summary>Offers a file's entry to the list.</summary>
    /// <param name="file">The file's entry.</param>
    public void Add(ListingEntry file)
    {
        if (_kept.Count < count)
        {
            _kept.Enqueue(file, (file.Item, _arrivals++));
        }
        else if (RankedSize(file) > RankedSize(_kept.Peek()))
        {
            _kept.DequeueEnqueue(file, (file.Item, _arrivals++));
        }
    }

    /// <summary>Gives the kept files' entries largest first, ties by base name in reverse; full ties stay in the order they joined.</summary>
    /// <returns>The entries.</returns>
    public IReadOnlyList<ListingEntry> LargestFirst() =>
    [
        .. _kept.UnorderedItems
            .Order(Comparer<(ListingEntry Element, (DiskItem Item, long Arrival) Priority)>.Create((first, second) =>
            {
                int ranked = order.Compare(second.Priority.Item, first.Priority.Item, key);
                return ranked != 0 ? ranked : first.Priority.Arrival.CompareTo(second.Priority.Arrival);
            }))
            .Select(kept => kept.Element),
    ];

    private long RankedSize(ListingEntry entry) => key == DiskSortKey.ApparentSize ? entry.Item.ApparentSize : entry.Item.DiskUsage;
}
