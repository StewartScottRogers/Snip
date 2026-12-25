using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Storage;

/// <summary>The order of gdu's index on <c>items(parent_id, name)</c>, in which it reads a directory's entries: the root first, then by parent, name in byte order, and id.</summary>
internal sealed class StoredItemOrder : IComparer<StoredItem>
{
    private StoredItemOrder()
    {
    }

    /// <summary>Gets the order.</summary>
    public static StoredItemOrder Instance { get; } = new();

    /// <inheritdoc/>
    public int Compare(StoredItem? x, StoredItem? y)
    {
        int byParent = Nullable.Compare(x!.ParentId, y!.ParentId);
        int byName = byParent != 0 ? byParent : PathBytes.Compare(x.Name, y.Name);
        return byName != 0 ? byName : x.Id.CompareTo(y.Id);
    }
}
