namespace Snip.Eza.Sorting;

/// <summary>eza's sorting options, as the command line set them.</summary>
public sealed record EzaSortOptions
{
    /// <summary>Gets the field to sort by (<c>-s</c>); <see cref="SortField.Name"/> when not given.</summary>
    public SortField Field { get; init; }

    /// <summary>Gets a value indicating whether the order is reversed (<c>-r</c>).</summary>
    public bool Reverse { get; init; }

    /// <summary>Gets where directories go (<c>--group-directories-first</c> or <c>-last</c>).</summary>
    public DirectoryGrouping Grouping { get; init; }
}
