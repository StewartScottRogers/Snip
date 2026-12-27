using Snip.Fd.Filters;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Hands each walked entry that passes fd's filters to <paramref name="reportMatch"/>, and each walk error to <paramref name="reportProblem"/>.</summary>
/// <param name="filter">The filters an entry must pass.</param>
/// <param name="inspector">Describes an entry to the filters.</param>
/// <param name="reads">What the filters need read about an entry.</param>
/// <param name="minimumDepth">The minimum depth of a result: an entry nearer its search root is not one.</param>
/// <param name="reportMatch">Takes each match, and the same entry with a followed link given as its target: prints it, or keeps it for <c>--exec</c>.</param>
/// <param name="reportProblem">Takes each path the walk could not use, but for a link to nothing, which is an entry.</param>
internal sealed class FdResultVisitor(
    EntryFilter filter, FdEntryInspector inspector, FdEntryReads reads, int minimumDepth, Action<WalkEntry, WalkEntry> reportMatch, Action<WalkProblem> reportProblem)
    : IWalkVisitor
{
    private readonly bool readsOwner = filter.Owner is not null;

    /// <summary>The root being walked, which says how its paths are shown; as walked until it is set.</summary>
    public FdWalkedRoot Root { get; set; } = new(string.Empty, string.Empty);

    /// <summary>The entries left out with all below them; none when not set.</summary>
    public FdEntryExclusions Exclusions { get; init; } = FdEntryExclusions.None;

    /// <summary>Whether a directory that is a result is not searched.</summary>
    public bool Prune { get; init; }

    /// <summary>How many results end the search; <see langword="null"/>, when not set, for all.</summary>
    public ulong? ResultLimit { get; init; }

    /// <summary>How many results were reported.</summary>
    public ulong ResultCount { get; private set; }

    /// <summary>Whether <see cref="ResultLimit"/> results were reported, so that nothing more is one.</summary>
    public bool HasEnough => ResultCount >= ResultLimit;

    /// <inheritdoc/>
    public WalkAction VisitEntry(WalkEntry entry)
    {
        // A link to nothing may have been the last result, and reporting a problem cannot stop the walk.
        if (HasEnough)
        {
            return WalkAction.Stop;
        }

        WalkEntry shown = entry with { Path = Root.Show(entry.Path) };
        if (Exclusions.LeavesOut(shown))
        {
            return WalkAction.SkipContents;
        }

        if (shown.Depth < minimumDepth)
        {
            return WalkAction.Continue;
        }

        return ActionAfter(ReportIfMatch(shown, AsRead(shown)));
    }

    private WalkAction ActionAfter(bool isResult)
    {
        if (HasEnough)
        {
            return WalkAction.Stop;
        }

        return isResult && Prune ? WalkAction.SkipContents : WalkAction.Continue;
    }

    // What the filters read about an entry: under -L, what a link leads to.
    private WalkEntry AsRead(WalkEntry shown) => reads.LinkTargets && shown.IsLink
        ? shown with { IsLink = false, FullPath = FinalTarget(shown.FullPath) }
        : shown;

    /// <summary>
    /// Takes a link whose target is missing as an entry, a link, as fd does with <c>-L</c>, the only time the
    /// walk follows links below a search root; any other problem goes to <c>reportProblem</c>.
    /// </summary>
    /// <param name="problem">The problem.</param>
    public void VisitProblem(WalkProblem problem)
    {
        // From the walked path, which holds no .. for Path.GetFullPath to drop.
        string fullPath = Path.GetFullPath(problem.Path, reads.WorkingDirectory);
        WalkProblem shown = Shown(problem);
        if (!FdWalkErrorText.IsLinkToNothing(shown, OperatingSystem.IsWindows()) || IsLostByItsPlainPath(shown.Path, fullPath))
        {
            reportProblem(shown);
        }
        else if (shown.Depth >= minimumDepth && !HasEnough)
        {
            VisitLinkToNothing(shown, fullPath);
        }
    }

    private WalkProblem Shown(WalkProblem problem) => problem with
    {
        Path = Root.Show(problem.Path),
        LoopAncestorPath = problem.LoopAncestorPath is string ancestor ? Root.Show(ancestor) : null,
    };

    // fd looks at such a link once more, by its plain path. Windows then drops a dot or a space from the end of the name, and
    // what fd finds there, if anything, is another entry: the link is an error unless that is a link too (measured).
    private static bool IsLostByItsPlainPath(string path, string fullPath) =>
        (path.EndsWith('.') || path.EndsWith(' ')) && !FdPathFiles.IsLink(fullPath);

    private void VisitLinkToNothing(WalkProblem problem, string fullPath)
    {
        WalkEntry link = new(problem.Path, fullPath, Path.GetFileName(problem.Path), problem.Depth, FileAttributes.ReparsePoint, IsDirectory: false, IsLink: true);
        ReportIfMatch(link, link);
    }

    /// <summary>Drops the problem: fd shows no ignore file errors, not even with <c>--show-errors</c> (measured).</summary>
    /// <param name="error">The problem.</param>
    public void VisitIgnoreFileError(IgnoreFileError error)
    {
    }

    /// <summary>What a link leads to once every link is followed, or the path itself when it is no link or cannot be followed.</summary>
    /// <param name="path">The link's full path.</param>
    /// <returns>A full path.</returns>
    internal static string FinalTarget(string path)
    {
        try
        {
            return FdPathFiles.FinalTarget(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return path;
        }
    }

    private bool ReportIfMatch(WalkEntry entry, WalkEntry read)
    {
        // The name first, as fd does: an entry whose name is not wanted has nothing read about it.
        if (!filter.MatchesName(entry.Name, reads.SearchedPath ? FdSearchedPath.Of(entry.Path, reads.WorkingDirectory, Path.DirectorySeparatorChar) : null))
        {
            return false;
        }

        FilterEntry described = inspector.Describe(read, entry.FullPath, filter.Types, reads.LastWriteTime, readsOwner);
        if (!filter.MatchesTypeAndOwner(described) || !filter.MatchesSizeAndTime(WithLengthIfNeeded(described, read)))
        {
            return false;
        }

        ResultCount++;
        reportMatch(entry, read);
        return true;
    }

    // Reading a length costs a look at the disk, so only an entry that passed the filters before it has one read, as in fd.
    private FilterEntry WithLengthIfNeeded(FilterEntry described, WalkEntry read) =>
        filter.Sizes.Count == 0 ? described : described with { Length = read.IsDirectory ? null : FdFileLength.Read(read.FullPath) };
}
