using Snip.Ignore;
using Snip.Ripgrep.Logging;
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
/// <param name="log">Where <c>--debug</c> tells why entries are skipped; null without it.</param>
/// <param name="visit">Takes a file, and tells whether to go on.</param>
internal sealed class HaystackWalk(
    WalkSettings settings, EntryRules rules, WalkedIgnoreRules ignoreRules, WalkedFileFilter filter, RipgrepEnvironment environment, RipgrepMessages messages, RipgrepLog? log, Func<Haystack, bool> visit) : IWalkVisitor
{
    // The error a path that is empty gives: Windows' ERROR_PATH_NOT_FOUND, or ENOENT.
    private readonly int emptyPathError = environment.IsWindows ? unchecked((int)0x80070003) : 2;
    private volatile bool isStopped;
    private SearchRoot current;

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
                Walk(walker, group, cancellation);
            }
            else if (group[0].Length == 0)
            {
                ignoreRules.PassFile();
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
        entry = entry with { Path = current.Show(entry.Path) };
        if (entry.Depth > 0 && IsSkipped(entry.Path, entry.Name, entry.Depth, entry.IsDirectory, entry.Attributes.HasFlag(FileAttributes.Hidden)))
        {
            return WalkAction.SkipContents;
        }

        if (entry.IsDirectory)
        {
            // With one thread rg does not look into a directory at the depth limit, its ignore files included.
            ignoreRules.Enter(entry, reportsOwnFiles: !settings.IsSerial || entry.Depth != settings.MaximumDepth, current.IsRerouted ? entry.FullPath : null);
            return WalkAction.Continue;
        }

        return VisitFile(entry);
    }

    /// <inheritdoc/>
    public void VisitProblem(WalkProblem problem)
    {
        problem = AsShown(problem);
        if (problem.Depth == 0)
        {
            PassRoot(problem.Path);
        }

        if (problem.Kind == WalkProblemKind.LinkLoop)
        {
            messages.ReportError($"File system loop found: {Shown(problem.Path)} points to an ancestor {Shown(problem.LoopAncestorPath!)}");
        }
        else if (problem.Kind != WalkProblemKind.LinkNotFollowed || problem.Depth == 0 || !IsSkippedLink(problem))
        {
            Report(Shown(problem.Path), problem.Exception!);
        }
    }

    /// <summary>Never called: the walk is given no ignore rules.</summary>
    /// <param name="error">The problem.</param>
    void IWalkVisitor.VisitIgnoreFileError(IgnoreFileError error) => throw new NotSupportedException();

    private WalkProblem AsShown(WalkProblem problem) => problem with
    {
        Path = current.Show(problem.Path),
        LoopAncestorPath = problem.LoopAncestorPath is string ancestor ? current.Show(ancestor) : null,
    };

    private void PassRoot(string path)
    {
        if (!RipgrepPathFiles.IsDirectory(Path.Combine(environment.WorkingDirectory, path)))
        {
            ignoreRules.PassFile();
        }
    }

    private WalkAction VisitFile(WalkEntry entry)
    {
        if (entry.Depth == 0)
        {
            ignoreRules.PassFile();
        }
        else if (!filter.Accepts(entry))
        {
            if (log is not null)
            {
                filter.Explain(log, entry, Shown(entry.Path));
            }

            return WalkAction.Continue;
        }

        return Visit(new Haystack(entry.Path, entry.FullPath, IsExplicit: entry.Depth == 0)) ? WalkAction.Continue : WalkAction.Stop;
    }

    // A group of several paths holds none that is rerouted, so the first one tells how all of them are shown.
    private void Walk(DirectoryWalker walker, string[] group, CancellationToken cancellation)
    {
        current = RootOf(group[0]);
        if (current.Walked is null)
        {
            ignoreRules.PassFile();
            Report(current.Shown, environment.FailureOfPath(Path.Combine(environment.WorkingDirectory, current.Shown)));
            return;
        }

        string[] roots = settings.Paths.IsImplicit || group.Length > 1 ? [.. group.Select(ToRoot)] : [current.Walked];
        walker.WalkAsync(roots, environment.WorkingDirectory, this, cancellation).GetAwaiter().GetResult();
    }

    private SearchRoot RootOf(string path) => SearchRoot.Of(path, environment.WorkingDirectory, environment.IsWindows, environment.IgnoreFiles.FindRealPath);

    // Several threads take every path at once, except standard input, which the walk cannot read, and a rerouted one, which is walked alone.
    private IEnumerable<string[]> Groups()
    {
        if (settings.IsSerial)
        {
            return settings.Paths.Paths.Select(path => new[] { path });
        }

        ILookup<bool, string> paths = settings.Paths.Paths.ToLookup(path => IsWalked(path) && !RootOf(path).IsRerouted);
        IEnumerable<string[]> apart = paths[false].Select(path => new[] { path });
        return paths.Contains(true) ? apart.Prepend([.. paths[true]]) : apart;
    }

    private static bool IsWalked(string path) => path is not (SearchPaths.StandardInputPath or "");

    // The walk takes an empty root as the working directory, and then adds nothing to the paths.
    private string ToRoot(string path) => settings.Paths.IsImplicit ? string.Empty : path;

    private string Shown(string path) => settings.Paths.IsImplicit ? SearchPaths.WorkingDirectoryPath + path : path;

    private bool IsSkippedLink(WalkProblem link) =>
        IsSkipped(link.Path, Path.GetFileName(link.Path), link.Depth, isDirectory: false, hasHiddenAttribute: false);

    private bool IsSkipped(string path, string name, int depth, bool isDirectory, bool hasHiddenAttribute)
    {
        IgnoreDirectory parent = ignoreRules.ParentOf(path, name, depth);
        if (log is not null)
        {
            LogDecision(log, parent, path, name, depth, isDirectory, hasHiddenAttribute);
        }

        return rules.IsSkipped(parent, path, name, isDirectory, hasHiddenAttribute);
    }

    // Apart from IsSkipped, so that an entry costs nothing more when there is no log.
    private void LogDecision(RipgrepLog decisions, IgnoreDirectory parent, string path, string name, int depth, bool isDirectory, bool hasHiddenAttribute)
    {
        EntryDecision? decision = rules.Explain(parent, rule => ignoreRules.NameFile(rule, path, name, depth), path, name, isDirectory, hasHiddenAttribute);
        if (decision is not null)
        {
            decisions.Write(decision.IsSkipped ? LogSource.Skipped : LogSource.Kept, $"{(decision.IsSkipped ? "ignoring" : "whitelisting")} {Shown(path)}: {decision}");
        }
    }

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
