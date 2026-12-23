using Snip.Fd.Options;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>The walk fd's options ask for.</summary>
internal static class FdWalkOptions
{
    /// <summary>fd's own ignore file, read beside <c>.gitignore</c> and <c>.ignore</c>.</summary>
    internal const string FdIgnoreFileName = ".fdignore";

    /// <summary>
    /// Builds the walk: hidden entries skipped unless <c>-H</c>, ignore files read unless <c>-I</c>, the search roots
    /// themselves not shown, <c>-d</c> as the depth limit, links followed with <c>-L</c> (a link to nothing then shows
    /// even when it is ignored or hidden), other file systems not entered with <c>--one-file-system</c>, and one thread in ordinal name order so the output is
    /// the same on every run (ADR-0024).
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="globalIgnoreFiles">Finds the user's own ignore files; not asked with <c>-I</c>.</param>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    public static WalkOptions From(FdOptions options, FdGlobalIgnoreFiles globalIgnoreFiles, string workingDirectory) => new()
    {
        Ignore = new IgnoreOptions
        {
            CustomFileNames = options.NoIgnore ? [] : [FdIgnoreFileName],
            UseDotIgnore = !options.NoIgnore,
            UseGitIgnore = !options.NoIgnore,
            UseGitExclude = !options.NoIgnore,
            GlobalGitIgnoreFile = options.NoIgnore ? null : globalIgnoreFiles.LocateGitExcludes(workingDirectory),
            ExplicitIgnoreFiles = !options.NoIgnore && globalIgnoreFiles.LocateFdIgnore(workingDirectory) is string fdIgnore ? [fdIgnore] : [],
            UseParentDirectories = !options.NoIgnore,
            IncludeHidden = options.Hidden,
        },
        FollowLinks = options.Follow,
        ReportIgnoredLinksNotFollowed = options.Follow,
        StayOnFileSystem = options.OneFileSystem,
        MinimumDepth = 1,
        MaximumDepth = options.MaxDepth is ulong depth ? (int)Math.Min(depth, int.MaxValue) : null,
        NameOrder = StringComparer.Ordinal,
    };
}
