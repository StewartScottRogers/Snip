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
    /// Builds the walk: hidden entries skipped unless <c>-H</c>, ignore files read unless <c>-I</c> or the switch
    /// for their kind turns them off, the search roots themselves not shown, <c>-d</c> or <c>--exact-depth</c> as the depth limit, links followed with <c>-L</c> (a link to nothing then shows
    /// even when it is ignored or hidden), other file systems not entered with <c>--one-file-system</c>, and one thread in ordinal name order so the output is
    /// the same on every run (ADR-0024).
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="globalIgnoreFiles">Finds the user's own ignore files; not asked for one that the options turn off.</param>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    public static WalkOptions From(FdOptions options, FdGlobalIgnoreFiles globalIgnoreFiles, string workingDirectory) => new()
    {
        Ignore = IgnoreFilesFrom(options, globalIgnoreFiles, workingDirectory),
        FollowLinks = options.Follow,
        ReportIgnoredLinksNotFollowed = options.Follow,
        StayOnFileSystem = options.OneFileSystem,
        MinimumDepth = 1,
        MaximumDepth = (options.MaxDepth ?? options.ExactDepth) is ulong depth ? AsDepth(depth) : null,
        NameOrder = StringComparer.Ordinal,
    };

    /// <summary>The shallowest depth whose entries are results: <c>--min-depth</c> or <c>--exact-depth</c>, and never a search root's own.</summary>
    /// <param name="options">The parsed command line.</param>
    public static int MinimumResultDepth(FdOptions options) => Math.Max(1, AsDepth(options.MinDepth ?? options.ExactDepth ?? 1));

    private static int AsDepth(ulong depth) => (int)Math.Min(depth, int.MaxValue);

    private static IgnoreOptions IgnoreFilesFrom(FdOptions options, FdGlobalIgnoreFiles globalIgnoreFiles, string workingDirectory)
    {
        bool readIgnoreFiles = !options.NoIgnore;
        bool readGitFiles = readIgnoreFiles && !options.NoIgnoreVcs;
        return new IgnoreOptions
        {
            CustomFileNames = readIgnoreFiles ? [FdIgnoreFileName] : [],
            UseDotIgnore = readIgnoreFiles,
            UseGitIgnore = readGitFiles,
            UseGitExclude = readGitFiles,
            GlobalGitIgnoreFile = readGitFiles ? globalIgnoreFiles.LocateGitExcludes(workingDirectory) : null,
            // The --ignore-file files come last, where they override fd's own.
            ExplicitIgnoreFiles = [.. FdGlobalIgnoreFileFrom(options, globalIgnoreFiles, workingDirectory), .. options.IgnoreFiles],
            UseParentDirectories = readIgnoreFiles && !options.NoIgnoreParent,
            RequireGitRepository = !options.NoRequireGit,
            IncludeHidden = options.Hidden,
            BackslashIsSeparatorBesideDoubleStar = OperatingSystem.IsWindows(),
        };
    }

    private static string[] FdGlobalIgnoreFileFrom(FdOptions options, FdGlobalIgnoreFiles globalIgnoreFiles, string workingDirectory) =>
        !options.NoIgnore && !options.NoGlobalIgnoreFile && globalIgnoreFiles.LocateFdIgnore(workingDirectory) is string file ? [file] : [];
}
