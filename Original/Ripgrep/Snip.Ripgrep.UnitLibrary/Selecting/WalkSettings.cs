using Snip.Ripgrep.Options.Flags;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>How a run walks its paths.</summary>
/// <param name="Paths">Where it starts.</param>
/// <param name="Threads">How many threads it uses. With one, ripgrep goes through the paths in order and words its messages differently.</param>
/// <param name="SortsByPath">Whether each directory's entries are visited in the order of their names' bytes (<c>--sort path</c>).</param>
/// <param name="MaximumDepth">The <c>--max-depth</c> limit; null for none.</param>
/// <param name="FollowsLinks">Whether links are followed (<c>-L</c>).</param>
/// <param name="StaysOnFileSystem">Whether directories on other file systems are left out (<c>--one-file-system</c>).</param>
internal sealed record WalkSettings(SearchPaths Paths, int Threads, bool SortsByPath, int? MaximumDepth, bool FollowsLinks, bool StaysOnFileSystem)
{
    /// <summary>Whether the walk goes through one path at a time, in order.</summary>
    public bool IsSerial => Threads == 1;

    /// <summary>Resolves the settings.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="paths">Where the run searches.</param>
    /// <param name="threads">How many threads it uses.</param>
    public static WalkSettings From(RipgrepSettings settings, SearchPaths paths, int threads) => new(
        paths,
        threads,
        settings.Sort is { Key: RipgrepSortKey.Path, Reverse: false },
        settings.MaxDepth is ulong depth ? (int)Math.Min(depth, int.MaxValue) : null,
        settings.Follow,
        settings.OneFileSystem);

    /// <summary>The options of the shared walk. It is given no ignore rules: <see cref="WalkedIgnoreRules"/> applies them.</summary>
    public WalkOptions ToWalkOptions() => new()
    {
        Ignore = null,
        MaximumDepth = MaximumDepth,
        FollowLinks = FollowsLinks,
        StayOnFileSystem = StaysOnFileSystem,
        ThreadCount = Threads,
        NameOrder = NameOrder(),
    };

    // Unsorted, one thread takes names as the file system lists them, which NTFS does by uppercase name.
    private IComparer<string>? NameOrder()
    {
        if (SortsByPath)
        {
            return PathOrder.ByName;
        }

        return IsSerial ? StringComparer.OrdinalIgnoreCase : null;
    }
}
