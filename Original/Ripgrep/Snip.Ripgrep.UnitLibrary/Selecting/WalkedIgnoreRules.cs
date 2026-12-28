using System.Collections.Concurrent;
using System.Text;
using Snip.Ignore;
using Snip.Ripgrep.Logging;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// The ignore rules of each directory a walk goes into, and the reports of what is wrong with their files.
/// The walk itself is given no ignore rules, because <c>-g</c> and <c>-t</c> can keep an entry they would skip (ADR-0176).
/// </summary>
internal sealed class WalkedIgnoreRules
{
    private readonly IgnoreOptions options;
    private readonly RipgrepEnvironment environment;
    private readonly IIgnoreFileSystem files;
    private readonly IgnoreErrorReport report;
    private readonly RipgrepLog? log;
    private readonly IgnoreFileNames names;
    private readonly AncestorsRead ancestors;
    private readonly string shownPrefix;
    private readonly bool readsAbove;
    private readonly ConcurrentDictionary<DirectoryKey, WalkedDirectory> directories = new();
    private int explicitErrorCount;
    private int explicitReadCount;
    private readonly int globalReadCount;

    /// <summary>Reads the <c>--ignore-file</c> files and reports what is wrong with them, before the walk starts.</summary>
    /// <param name="options">Which ignore files apply.</param>
    /// <param name="walk">How the run walks.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="report">Words the problems.</param>
    /// <param name="log">Where <c>--debug</c> tells which files are read; null without it.</param>
    public WalkedIgnoreRules(IgnoreOptions options, WalkSettings walk, RipgrepEnvironment environment, IgnoreErrorReport report, RipgrepLog? log)
    {
        this.options = options;
        this.environment = environment;
        this.report = report;
        this.log = log;
        NamedFilesReadOnce once = new(environment.IgnoreFiles);
        files = log is null ? once : new ReadIgnoreFiles(once);
        names = new IgnoreFileNames(options);
        ancestors = new AncestorsRead(walk.IsSerial);

        // What rg puts before a walked path in its messages.
        shownPrefix = walk.Paths.IsImplicit ? SearchPaths.WorkingDirectoryPath : string.Empty;
        readsAbove = ReadsAbove(options, walk);
        ReadExplicit();
        globalReadCount = log is null ? 0 : LogGlobal(log, options.GlobalGitIgnoreFile);
    }

    /// <summary>Opens the rules of a directory the walk goes into.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="reportsOwnFiles">Whether the directory's own files are reported and logged.</param>
    /// <param name="readFrom">The full path of a search root that the system reaches by another path than its text names; null otherwise.</param>
    public void Enter(WalkEntry directory, bool reportsOwnFiles, string? readFrom = null)
    {
        WalkedDirectory? opened = null;
        IEnumerable<string> read = [];
        if (log is null)
        {
            opened = Open(directory, readFrom);
        }
        else
        {
            read = ReadIgnoreFiles.Record(() => opened = Open(directory, readFrom));
        }

        directories[KeyOf(directory)] = opened!;
        IReadOnlyList<IgnoreFileError> errors = opened!.Rules.Errors;
        if (directory.Depth == 0)
        {
            errors = [.. errors.Skip(explicitErrorCount)];
            read = read.Skip(explicitReadCount).SkipLast(globalReadCount);
        }

        // Opening a directory also reads files of git's that are not ignore files.
        string[] ignoreFiles = [.. read.Where(names.IsIgnoreFile)];
        if (directory.Depth == 0)
        {
            ReportAbove(errors, ignoreFiles, opened.Root);
            errors = [.. errors.Where(error => IsOwn(error.Path, opened.Root))];
            ignoreFiles = [.. ignoreFiles.Where(path => IsOwn(path, opened.Root))];
        }

        if (reportsOwnFiles)
        {
            LogOpened(ignoreFiles, path => names.Name(path, opened.Root));
            report.Report(errors, path => names.Name(path, opened.Root));
        }
    }

    /// <summary>Notes that the walk starts from a path that is not a directory.</summary>
    public void PassFile() => ancestors.Leave();

    /// <summary>The rules of the directory an entry is in.</summary>
    /// <param name="path">The entry's path, as the walk gives it.</param>
    /// <param name="name">The entry's name.</param>
    /// <param name="depth">How far the entry is below its search root.</param>
    public IgnoreDirectory ParentOf(string path, string name, int depth) => Find(path, name, depth).Rules;

    /// <summary>The ignore file of a rule about an entry, as rg names it.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="path">The entry's path, as the walk gives it.</param>
    /// <param name="name">The entry's name.</param>
    /// <param name="depth">How far the entry is below its search root.</param>
    public string NameFile(IgnoreRule rule, string path, string name, int depth) => names.Name(rule.FilePath, Find(path, name, depth).Root);

    // rg does not look above a search root when no option needs it.
    private static bool ReadsAbove(IgnoreOptions options, WalkSettings walk) => options.UseParentDirectories || options.UseGitIgnore || walk.FollowsLinks;

    // What the paths of its entries start with: the walk joins their names on, with a separator when one is missing.
    private static DirectoryKey KeyOf(WalkEntry directory) => new(ShownPath.Join(directory.Path, "x")[..^1], directory.Depth);

    private WalkedDirectory Find(string path, string name, int depth) => directories[new DirectoryKey(path[..^name.Length], depth - 1)];

    private WalkedDirectory Open(WalkEntry directory, string? readFrom)
    {
        if (directory.Depth == 0)
        {
            return new WalkedDirectory(Open(options, ListedPath.OfIgnoreRoot(directory.Path), readFrom), new WalkedRoot(Path.TrimEndingDirectorySeparator(directory.FullPath), shownPrefix + directory.Path));
        }

        WalkedDirectory parent = Find(directory.Path, directory.Name, directory.Depth);
        return parent with { Rules = parent.Rules.OpenChild(directory.Name) };
    }

    private IgnoreDirectory Open(IgnoreOptions chosen, string searchRoot, string? readFrom = null) =>
        IgnoreDirectory.OpenRoot(chosen, files, environment.WorkingDirectory, searchRoot, readFrom);

    private void ReadExplicit()
    {
        if (options.ExplicitIgnoreFiles.Count > 0)
        {
            log?.Write(LogSource.IgnoreFileDirectory, "automatically discovered CWD: " + environment.WorkingDirectory);
        }

        foreach (string path in options.ExplicitIgnoreFiles)
        {
            IReadOnlyList<IgnoreFileError> errors = ReadAlone(path);
            explicitErrorCount += errors.Count;
            explicitReadCount += WasRead(errors) ? 1 : 0;
            report.Report(errors, name => name);
        }
    }

    // Returns how many files it read. rg says nothing of a file that it cannot read or that is no regular one.
    private int LogGlobal(RipgrepLog reads, string? path)
    {
        if (path is null || !IsReadable(path))
        {
            return 0;
        }

        IReadOnlyList<IgnoreFileError> errors = ReadAlone(path);
        if (IsReported(errors))
        {
            reads.WriteLines(LogSource.GlobalExcludesProblem, report.Describe(errors, name => name));
        }

        return 1;
    }

    private bool IsReadable(string path)
    {
        try
        {
            return files.ReadFile(path) is not null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // rg says nothing about a line of the global excludes that is not UTF-8 when it is the only problem.
    private static bool IsReported(IReadOnlyList<IgnoreFileError> errors) => errors.Count > 1 || errors.Any(error => error.Exception is not DecoderFallbackException);

    // Reads one file that belongs to no directory, only to learn whether it can be read and what is wrong with it.
    private IReadOnlyList<IgnoreFileError> ReadAlone(string path)
    {
        IgnoreOptions alone = new()
        {
            Rules = options.Rules,
            BackslashIsSeparatorBesideDoubleStar = options.BackslashIsSeparatorBesideDoubleStar,
            ExplicitIgnoreFiles = [path],
            UseDotIgnore = false,
            UseGitIgnore = false,
            UseGitExclude = false,
        };
        IReadOnlyList<IgnoreFileError> errors = Open(alone, string.Empty).Errors;
        if (WasRead(errors))
        {
            LogOpened([path], name => name);
        }

        return errors;
    }

    // A file that could not be read is a problem without a line.
    private static bool WasRead(IReadOnlyList<IgnoreFileError> errors) => errors.All(error => error.LineNumber is not null);

    private void ReportAbove(IReadOnlyList<IgnoreFileError> errors, string[] read, WalkedRoot root)
    {
        IReadOnlySet<string> held = ancestors.Enter(errors.Select(error => error.Path).Concat(read).Where(path => !IsOwn(path, root)));
        if (readsAbove)
        {
            LogOpened(read.Where(IsNew), path => names.Name(path, root));
            report.ReportAbove([.. errors.Where(error => IsNew(error.Path))], path => names.Name(path, root));
        }

        bool IsNew(string path) => !IsOwn(path, root) && !held.Contains(path);
    }

    // The exclude file of a linked worktree lies elsewhere, and is read for the directory that holds ".git".
    private bool IsOwn(string path, WalkedRoot root) =>
        names.DirectoryOf(path) is string directory ? directory == root.FullPath : environment.IgnoreFiles.Exists(Path.Join(root.FullPath, ".git"));

    private void LogOpened(IEnumerable<string> paths, Func<string, string> nameFile)
    {
        foreach (string path in log is null ? [] : paths)
        {
            log!.Write(LogSource.IgnoreFileOpened, "opened gitignore file: " + nameFile(path));
        }
    }

    /// <summary>
    /// Tells apart the directories several walks at once go into. The start of the entries' paths is kept as it is written, for on Windows
    /// <c>Z:</c> is not <c>Z:\</c>. The depth keeps <c>a/b</c> found below <c>a</c> apart from <c>a/b</c> given as a path of its own, which
    /// may have other rules, as without those of the directories above it.
    /// </summary>
    /// <param name="Prefix">What the paths of the directory's entries start with.</param>
    /// <param name="Depth">How far the directory is below its search root.</param>
    private readonly record struct DirectoryKey(string Prefix, int Depth);

    /// <summary>A directory the walk went into.</summary>
    /// <param name="Rules">Its ignore rules.</param>
    /// <param name="Root">Where the walk to it started.</param>
    private sealed record WalkedDirectory(IgnoreDirectory Rules, WalkedRoot Root);
}
