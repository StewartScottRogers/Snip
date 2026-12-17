namespace Snip.Gdu.Analysis;

/// <summary>What gdu sorts a directory's items by (gdu's <c>fs.SortBy</c>); every key falls back to the name in natural order.</summary>
public enum DiskSortKey
{
    /// <summary>Disk usage (gdu's <c>SortBySize</c>).</summary>
    Size,

    /// <summary>Name in natural order only (gdu's <c>SortByName</c>).</summary>
    Name,

    /// <summary>The item count shown for it: a directory's items below it, 1 for a file (gdu's <c>SortByItemCount</c>).</summary>
    ItemCount,

    /// <summary>Modification time (gdu's <c>SortByMtime</c>).</summary>
    ModificationTime,

    /// <summary>Apparent size (gdu's <c>SortByApparentSize</c>).</summary>
    ApparentSize,
}
