using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>How eza's <c>--tree</c> and <c>--recurse</c> walks read each directory and how deep they go.</summary>
/// <param name="Filter">Decides which entries of each directory are listed (and so walked into).</param>
/// <param name="Sort">Orders each directory's entries.</param>
public sealed record EzaWalkOptions(EzaEntryFilter Filter, EzaSortOptions Sort)
{
    /// <summary>Gets the <c>-L</c>/<c>--level</c> depth limit, or null for no limit.</summary>
    public int? Level { get; init; }

    /// <summary>Gets a value indicating whether symbolic links to directories are walked into (<c>--follow-symlinks</c>).</summary>
    public bool FollowSymlinks { get; init; }

    /// <summary>
    /// Gets a value indicating whether <c>-r</c> also reverses the entries that sort alike in a tree, and in the order <c>--recurse</c>
    /// walks into them. eza 0.23.5 does; a directory's own listing keeps them in the directory's order (ADR-0344).
    /// </summary>
    public bool ReversesTies { get; init; }
}
