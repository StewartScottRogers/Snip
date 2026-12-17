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
}
