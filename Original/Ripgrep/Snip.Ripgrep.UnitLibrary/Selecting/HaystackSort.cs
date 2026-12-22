using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Selecting;

/// <summary>Sorts the files of <c>--sort</c> and <c>--sortr</c> when the walk itself cannot visit them in that order.</summary>
internal static class HaystackSort
{
    /// <summary>Whether every file must be found before the first is searched: any order but ascending paths.</summary>
    /// <param name="sort">The order; null for none.</param>
    public static bool NeedsEveryFile(RipgrepSort? sort) => sort is not (null or { Key: RipgrepSortKey.Path, Reverse: false });

    /// <summary>Sorts the files. A file whose time cannot be read comes last, or with <c>--sortr</c> first.</summary>
    /// <param name="files">The files, in the order the walk found them, which equal times keep.</param>
    /// <param name="sort">The order.</param>
    public static IEnumerable<Haystack> Sort(IEnumerable<Haystack> files, RipgrepSort sort) =>
        sort.Key == RipgrepSortKey.Path ? files.OrderByDescending(file => file.Path, PathOrder.ByComponents) : SortByTime(files, sort);

    private static IEnumerable<Haystack> SortByTime(IEnumerable<Haystack> files, RipgrepSort sort)
    {
        TimedFile[] timed = [.. files.Select(file => new TimedFile(file, TimeOf(file, sort.Key) ?? DateTime.MaxValue))];
        return (sort.Reverse ? timed.OrderByDescending(entry => entry.Time) : timed.OrderBy(entry => entry.Time)).Select(entry => entry.File);
    }

    private static DateTime? TimeOf(Haystack file, RipgrepSortKey key)
    {
        if (!File.Exists(file.FullPath))
        {
            return null;
        }

        return key switch
        {
            RipgrepSortKey.Modified => File.GetLastWriteTimeUtc(file.FullPath),
            RipgrepSortKey.Accessed => File.GetLastAccessTimeUtc(file.FullPath),
            _ => File.GetCreationTimeUtc(file.FullPath),
        };
    }

    /// <summary>A file and what it is sorted by.</summary>
    /// <param name="File">The file.</param>
    /// <param name="Time">Its time; the latest there is when it cannot be read.</param>
    private sealed record TimedFile(Haystack File, DateTime Time);
}
