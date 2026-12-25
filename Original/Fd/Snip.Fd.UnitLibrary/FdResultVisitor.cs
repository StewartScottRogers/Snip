using Snip.Fd.Filters;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Hands each walked entry that passes fd's filters to <paramref name="reportMatch"/>, and each walk error to <paramref name="reportProblem"/>.</summary>
/// <param name="filter">The filters an entry must pass.</param>
/// <param name="inspector">Describes an entry to the filters.</param>
/// <param name="reads">What the filters need read about an entry.</param>
/// <param name="minimumDepth">The walk's minimum depth: a link to nothing nearer its search root is not a result.</param>
/// <param name="reportMatch">Takes each match, and the same entry with a followed link given as its target: prints it, or keeps it for <c>--exec</c>.</param>
/// <param name="reportProblem">Takes each path the walk could not use, but for a link to nothing, which is an entry.</param>
internal sealed class FdResultVisitor(
    EntryFilter filter, FdEntryInspector inspector, FdEntryReads reads, int minimumDepth, Action<WalkEntry, WalkEntry> reportMatch, Action<WalkProblem> reportProblem)
    : IWalkVisitor
{
    private readonly bool readsOwner = filter.Owner is not null;

    /// <inheritdoc/>
    public WalkAction VisitEntry(WalkEntry entry)
    {
        WalkEntry read = reads.LinkTargets && entry.IsLink
            ? entry with { IsLink = false, FullPath = FinalTarget(entry.FullPath) }
            : entry;
        ReportIfMatch(entry, read);
        return WalkAction.Continue;
    }

    /// <summary>
    /// Takes a link whose target is missing as an entry, a link, as fd does with <c>-L</c>, the only time the
    /// walk follows links below a search root; any other problem goes to <c>reportProblem</c>.
    /// </summary>
    /// <param name="problem">The problem.</param>
    public void VisitProblem(WalkProblem problem)
    {
        string fullPath = Path.GetFullPath(problem.Path, reads.WorkingDirectory);
        if (!FdWalkErrorText.IsLinkToNothing(problem, OperatingSystem.IsWindows()) || IsLostByItsPlainPath(problem.Path, fullPath))
        {
            reportProblem(problem);
        }
        else if (problem.Depth >= minimumDepth)
        {
            VisitLinkToNothing(problem, fullPath);
        }
    }

    // fd looks at such a link once more, by its plain path. Windows then drops a dot or a space from the end of the name, and
    // what fd finds there, if anything, is another entry: the link is an error unless that is a link too (measured).
    private static bool IsLostByItsPlainPath(string path, string fullPath) =>
        (path.EndsWith('.') || path.EndsWith(' ')) && new FileInfo(fullPath).LinkTarget is null;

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
            return File.ResolveLinkTarget(ListedPath.OfPlainPath(path), returnFinalTarget: true)?.FullName ?? path;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return path;
        }
    }

    private void ReportIfMatch(WalkEntry entry, WalkEntry read)
    {
        // The name first, as fd does: an entry whose name is not wanted has nothing read about it.
        if (!filter.MatchesName(entry.Name, reads.SearchedPath ? FdSearchedPath.Of(entry.Path, reads.WorkingDirectory, Path.DirectorySeparatorChar) : null))
        {
            return;
        }

        FilterEntry described = inspector.Describe(read, entry.FullPath, filter.Types, reads.LastWriteTime, readsOwner);
        if (filter.MatchesTypeAndOwner(described) && filter.MatchesSizeAndTime(WithLengthIfNeeded(described, read)))
        {
            reportMatch(entry, read);
        }
    }

    // Reading a length costs a look at the disk, so only an entry that passed the filters before it has one read, as in fd.
    private FilterEntry WithLengthIfNeeded(FilterEntry described, WalkEntry read) =>
        filter.Sizes.Count == 0 ? described : described with { Length = read.IsDirectory ? null : FdFileLength.Read(read.FullPath) };
}
