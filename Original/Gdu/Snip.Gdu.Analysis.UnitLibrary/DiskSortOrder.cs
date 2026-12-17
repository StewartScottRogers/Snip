namespace Snip.Gdu.Analysis;

/// <summary>Which way gdu sorts (gdu's <c>fs.SortOrder</c>).</summary>
public enum DiskSortOrder
{
    /// <summary>Smallest first.</summary>
    Ascending,

    /// <summary>Largest first, the exact reverse of ascending, ties included.</summary>
    Descending,
}
