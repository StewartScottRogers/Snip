using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>Sorts a directory's items as gdu's <c>sortFiles</c> does: by a key, ties by base name in natural order, descending the exact reverse of ascending.</summary>
/// <param name="separator">The separator between names in a scanned path, which decides a root's base name.</param>
public sealed class DiskItemOrder(char separator)
{
    /// <summary>The label gdu gives the virtual top level over several scanned roots.</summary>
    public const string VirtualTopName = "(multiple)";

    /// <summary>Tells whether an item is the virtual top level the scanner puts over several roots.</summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="true"/> for the virtual top level.</returns>
    public static bool IsVirtualTop(DiskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item is DiskDirectory { Parent: null, FullPath.Length: 0 };
    }

    /// <summary>Gives the item count gdu shows and sorts by: the items below a directory, 1 for a file (gdu's <c>DisplayedItemCount</c>).</summary>
    /// <param name="item">The item.</param>
    /// <returns>Its displayed item count.</returns>
    public static long DisplayedItemCount(DiskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item is DiskDirectory ? item.ItemCount - 1 : item.ItemCount;
    }

    /// <summary>Gives an item's base name as Go's <c>filepath.Base</c> gives it, which gdu names a scanned root by: <see cref="VirtualTopName"/> for the virtual top level.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Its base name.</returns>
    public string BaseName(DiskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (IsVirtualTop(item))
        {
            return VirtualTopName;
        }

        // The name, not the path: a file inside a browsed archive has a / before its name on Windows too.
        string trimmed = item.Name.TrimEnd(separator);
        string name = trimmed[(trimmed.LastIndexOf(separator) + 1)..];
        return name.Length == 0 || name.EndsWith(':') ? separator.ToString() : name;
    }

    /// <summary>Compares two items ascending by a key, then by base name in natural order.</summary>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <param name="key">What to compare by first.</param>
    /// <returns>Less than zero when <paramref name="first"/> sorts first, zero when they tie, greater than zero otherwise.</returns>
    public int Compare(DiskItem first, DiskItem second, DiskSortKey key)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        int byKey = key switch
        {
            DiskSortKey.Size => first.DiskUsage.CompareTo(second.DiskUsage),
            DiskSortKey.ApparentSize => first.ApparentSize.CompareTo(second.ApparentSize),
            DiskSortKey.ItemCount => DisplayedItemCount(first).CompareTo(DisplayedItemCount(second)),
            DiskSortKey.ModificationTime => first.ModificationTime.CompareTo(second.ModificationTime),
            _ => 0,
        };
        return byKey != 0 ? byKey : NaturalOrder.Compare(BaseName(first), BaseName(second));
    }

    /// <summary>Sorts items by a key in an order, keeping the given order of items that tie on key and name.</summary>
    /// <param name="items">The items.</param>
    /// <param name="key">What to sort by.</param>
    /// <param name="order">Which way.</param>
    /// <returns>The items sorted.</returns>
    public IReadOnlyList<DiskItem> Sort(IEnumerable<DiskItem> items, DiskSortKey key, DiskSortOrder order)
    {
        ArgumentNullException.ThrowIfNull(items);
        Comparer<DiskItem> comparer = order == DiskSortOrder.Ascending
            ? Comparer<DiskItem>.Create((first, second) => Compare(first, second, key))
            : Comparer<DiskItem>.Create((first, second) => Compare(second, first, key));
        return [.. items.Order(comparer)];
    }
}
