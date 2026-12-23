using Snip.Gdu.Options;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu;

/// <summary>
/// gdu's <c>scanSettings</c>: the scan filters the options ask for, built in gdu's order so the first
/// bad value is the one reported (the ignore patterns, then the time filter).
/// </summary>
/// <param name="All">Every filter together.</param>
/// <param name="Time">The time filter alone, which is the only one a file given as the root obeys.</param>
/// <param name="IgnoresByPattern">Whether the options give any pattern of directories to ignore.</param>
internal sealed record GduScanFilters(IScanFilter All, FileTimeFilter Time, bool IgnoresByPattern)
{
    /// <summary>Builds the filters.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="roots">The scan's absolute roots.</param>
    /// <param name="environment">The machine.</param>
    /// <exception cref="ScanFilterException">A pattern, an ignore file or a time value is not valid; the message is gdu's.</exception>
    public static GduScanFilters Build(GduOptions options, IReadOnlyList<string> roots, GduEnvironment environment)
    {
        List<IScanFilter> filters = [new IgnoredDirectoryPathsFilter(options.IgnoreDirs, environment.ScanFiles)];
        if (options.NoHidden)
        {
            filters.Add(HiddenDirectoryFilter.Instance);
        }

        IgnoredDirectoryPatternFilter? patterns = IgnoredDirectoryPatternFilter.Create(
            options.IgnoreDirsPattern, options.IgnoreFrom, options.IgnoreFromGitignore, roots, environment.ScanFiles);
        if (patterns is not null)
        {
            filters.Add(patterns);
        }

        FileTimeFilter time = FileTimeFilter.Create(
            options.Since, options.Until, options.MaxAge, options.MinAge, environment.Clock.GetUtcNow(), environment.TimeZone);
        filters.Add(time);
        filters.Add(new FileTypeFilter(options.Type, options.ExcludeType));
        filters.Add(new MinimumSizeFilter(options.MinSize));
        return new GduScanFilters(new AllOfScanFilter(filters), time, patterns is not null);
    }
}
