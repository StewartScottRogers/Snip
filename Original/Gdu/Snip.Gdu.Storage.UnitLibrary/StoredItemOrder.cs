namespace Snip.Gdu.Storage;

/// <summary>The order of gdu's index on <c>items(parent_id, name)</c>, in which it reads a directory's entries: the root first, then by parent, name in UTF-8 byte order, and id.</summary>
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
        int byName = byParent != 0 ? byParent : CompareAsUtf8(x.Name, y.Name);
        return byName != 0 ? byName : x.Id.CompareTo(y.Id);
    }

    // UTF-16 code units sort as UTF-8 bytes do, but for surrogates, which stand for characters after all others.
    private static int CompareAsUtf8(string first, string second)
    {
        int length = first.AsSpan().CommonPrefixLength(second);
        if (length == first.Length || length == second.Length)
        {
            return first.Length.CompareTo(second.Length);
        }

        (char one, char other) = (first[length], second[length]);
        int bySurrogate = char.IsSurrogate(one).CompareTo(char.IsSurrogate(other));
        return bySurrogate != 0 ? bySurrogate : one.CompareTo(other);
    }
}
