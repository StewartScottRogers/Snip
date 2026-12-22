using Snip.Ignore;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Finds the files a run searches and hands each to it, from several threads at once unless the walk is serial.
/// </summary>
/// <param name="settings">How to walk.</param>
/// <param name="rules">Decides which entries are skipped.</param>
/// <param name="ignoreRules">The ignore rules of each directory.</param>
/// <param name="filter">Leaves out files that no rule skips but rg does not search.</param>
/// <param name="environment">The machine.</param>
/// <param name="messages">Where problems with paths are reported.</param>
/// <param name="visit">Takes a file, and tells whether to go on.</param>
internal sealed class HaystackWalk(
    WalkSettings settings, EntryRules rules, WalkedIgnoreRules ignoreRules, WalkedFileFilter filter, RipgrepEnvironment environment, RipgrepMessages messages, Func<Haystack, bool> visit) : IWalkVisitor
{
    // The error a path that is empty gives: Windows' ERROR_PATH_NOT_FOUND, or ENOENT.
    private readonly int emptyPathError = environment.IsWindows ? unchecked((int)0x80070003) : 2;
    private volatile bool isStopped;

    /// <summary>Walks every path.</summary>
    /// <param name="cancellation">Stops the walk.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> was cancelled.</exception>
    public void Run(CancellationToken cancellation)
    {
        DirectoryWalker walker = new(settings.ToWalkOptions(), environment.Disk, environment.IgnoreFiles);
        foreach (string[] group in Groups().TakeWhile(_ => !isStopped))
        {
            if (IsWalked(group[0]))
            {
                walker.WalkAsync([.. group.Select(ToRoot)], environment.WorkingDirectory, this, cancellation).GetAwaiter().GetResult();
            }
            else if (group[0].Length == 0)
            {
                Report(string.Empty, new IOException(string.Empty, emptyPathError));
            }
            else
            {
                Visit(Haystack.StandardInput);
            }
        }
    }

    /// <inheritdoc/>
    public WalkAction VisitEntry(WalkEntry entry)
    {
        if (entry.Depth > 0 && IsSkipped(entry.Path, entry.Name, entry.IsDirectory, entry.Attributes.HasFlag(FileAttributes.Hidden)))
        {
            return WalkAction.SkipContents;
        }

        if (entry.IsDirectory)
        {
            // With one thread rg does not look into a directory at the depth limit, its ignore files included.
            ignoreRules.Enter(entry, reportsOwnFiles: !settings.IsSerial || entry.Depth != settings.MaximumDepth);
            return WalkAction.Continue;
        }

        return VisitFile(entry);
    }

    /// <inheritdoc/>
    public void VisitProblem(WalkProblem problem)
    {
        if (problem.Kind == WalkProblemKind.LinkLoop)
        {
            messages.ReportError($"File system loop found: {Shown(problem.Path)} points to an ancestor {Shown(problem.LoopAncestorPath!)}");
        }
        else if (problem.Kind != WalkProblemKind.LinkNotFollowed || problem.Depth == 0 || !IsSkippedLink(problem.Path))
        {
            Report(Shown(problem.Path), problem.Exception!);
        }
    }

    /// <summary>Never called: the walk is given no ignore rules.</summary>
    /// <param name="error">The problem.</param>
    void IWalkVisitor.VisitIgnoreFileError(IgnoreFileError error) => throw new NotSupportedException();

    private WalkAction VisitFile(WalkEntry entry)
    {
        bool isExplicit = entry.Depth == 0;
        bool isSearched = isExplicit || filter.Accepts(entry);
        return !isSearched || Visit(new Haystack(entry.Path, entry.FullPath, isExplicit)) ? WalkAction.Continue : WalkAction.Stop;
    }

    // Several threads take every path at once, so only standard input, which the walk cannot read, stands apart.
    private IEnumerable<string[]> Groups()
    {
        if (settings.IsSerial)
        {
            return settings.Paths.Paths.Select(path => new[] { path });
        }

        ILookup<bool, string> paths = settings.Paths.Paths.ToLookup(IsWalked);
        IEnumerable<string[]> apart = paths[false].Select(path => new[] { path });
        return paths.Contains(true) ? apart.Prepend([.. paths[true]]) : apart;
    }

    private static bool IsWalked(string path) => path is not (SearchPaths.StandardInputPath or "");

    // The walk takes an empty root as the working directory, and then adds nothing to the paths.
    private string ToRoot(string path) => settings.Paths.IsImplicit ? string.Empty : path;

    private string Shown(string path) => settings.Paths.IsImplicit ? SearchPaths.WorkingDirectoryPath + path : path;

    private bool IsSkippedLink(string path) => IsSkipped(path, Path.GetFileName(path), isDirectory: false, hasHiddenAttribute: false);

    private bool IsSkipped(string path, string name, bool isDirectory, bool hasHiddenAttribute) =>
        rules.IsSkipped(ignoreRules.ParentOf(path, name), path, name, isDirectory, hasHiddenAttribute);

    private bool Visit(Haystack haystack)
    {
        bool goesOn = visit(haystack);
        isStopped |= !goesOn;
        return goesOn;
    }

    private void Report(string path, Exception exception)
    {
        string reason = FileSystemErrorText.Describe(exception, environment.IsWindows);
        messages.ReportError(settings.IsSerial ? $"{path}: IO error for operation on {path}: {reason}" : $"{path}: {reason}");
    }
}
