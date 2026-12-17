namespace Snip.Gdu.Analysis;

/// <summary>The options that choose and order gdu's non-interactive report.</summary>
public sealed record ListingOptions
{
    /// <summary>Gets a value indicating whether sizes are apparent sizes rather than disk usage (<c>-a</c>).</summary>
    public bool ShowApparentSize { get; init; }

    /// <summary>Gets how many of the largest files to list (<c>-t</c>, <c>--top</c>); 0 or less lists none.</summary>
    public int Top { get; init; }

    /// <summary>Gets how deep to list (<c>--depth</c>); 0 or less is ignored.</summary>
    public int Depth { get; init; }

    /// <summary>Gets a value indicating whether to print the total only (<c>-s</c>, <c>--summarize</c>).</summary>
    public bool Summarize { get; init; }

    /// <summary>Gets a value indicating whether to flip the configured sort order (<c>--reverse-sort</c>).</summary>
    public bool ReverseSort { get; init; }

    /// <summary>Gets the configured sort field (<c>name</c>, <c>size</c>, <c>itemCount</c> or <c>mtime</c>); anything else sorts by size.</summary>
    public string? SortBy { get; init; }

    /// <summary>Gets the configured sort order (<c>asc</c>); anything else sorts descending.</summary>
    public string? SortOrder { get; init; }

    /// <summary>Gets the separator between names in a scanned path, which decides a root's base name.</summary>
    public char DirectorySeparator { get; init; } = Path.DirectorySeparatorChar;

    /// <summary>Gets the key a directory's items are sorted by: the configured field, size meaning apparent size under <c>-a</c> (gdu's <c>sortSettings</c>).</summary>
    public DiskSortKey ListingSortKey
    {
        get
        {
            DiskSortKey configured = SortBy switch
            {
                "name" => DiskSortKey.Name,
                "itemCount" => DiskSortKey.ItemCount,
                "mtime" => DiskSortKey.ModificationTime,
                _ => DiskSortKey.Size,
            };
            return configured == DiskSortKey.Size ? SizeSortKey : configured;
        }
    }

    /// <summary>Gets the order a directory's items are sorted in: the configured order, flipped by <c>--reverse-sort</c>.</summary>
    public DiskSortOrder ListingSortOrder => (SortOrder == "asc") != ReverseSort ? DiskSortOrder.Ascending : DiskSortOrder.Descending;

    /// <summary>Gets the size key the shown size is ranked by: apparent size under <c>-a</c>, disk usage otherwise.</summary>
    public DiskSortKey SizeSortKey => ShowApparentSize ? DiskSortKey.ApparentSize : DiskSortKey.Size;
}
