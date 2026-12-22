using System.Collections.Concurrent;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// The ignore rules of each directory a walk goes into, and the reports of what is wrong with their files.
/// The walk itself is given no ignore rules, because <c>-g</c> and <c>-t</c> can keep an entry they would skip (ADR-0174).
/// </summary>
internal sealed class WalkedIgnoreRules
{
    private readonly IgnoreOptions options;
    private readonly RipgrepEnvironment environment;
    private readonly IgnoreErrorReport report;
    private readonly string shownPrefix;
    private readonly int explicitErrorCount;
    private readonly ConcurrentDictionary<string, IgnoreDirectory> directories = new(StringComparer.Ordinal);

    /// <summary>Reads the <c>--ignore-file</c> files and reports what is wrong with them, before the walk starts.</summary>
    /// <param name="options">Which ignore files apply.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="report">Words the problems.</param>
    /// <param name="shownPrefix">What rg puts before a walked path in its messages: <c>./</c> when no path was given, otherwise nothing.</param>
    public WalkedIgnoreRules(IgnoreOptions options, RipgrepEnvironment environment, IgnoreErrorReport report, string shownPrefix)
    {
        this.options = options;
        this.environment = environment;
        this.report = report;
        this.shownPrefix = shownPrefix;
        IgnoreOptions explicitOnly = new() { Rules = options.Rules, ExplicitIgnoreFiles = options.ExplicitIgnoreFiles, UseDotIgnore = false, UseGitIgnore = false, UseGitExclude = false };
        IReadOnlyList<IgnoreFileError> errors = Open(explicitOnly, string.Empty).Errors;
        explicitErrorCount = errors.Count;
        report.ReportExplicit(errors);
    }

    /// <summary>Opens the rules of a directory the walk goes into.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="reportsOwnFiles">Whether problems in the directory's own files are reported.</param>
    public void Enter(WalkEntry directory, bool reportsOwnFiles)
    {
        IgnoreDirectory opened;
        List<IgnoreFileError> own;
        if (directory.Depth == 0)
        {
            opened = Open(options, directory.Path);
            ILookup<bool, IgnoreFileError> errors = opened.Errors.Skip(explicitErrorCount).ToLookup(error => IsBelow(error.Path, directory.FullPath));
            report.ReportAbove([.. errors[false]]);
            own = [.. errors[true]];
        }
        else
        {
            opened = ParentOf(directory.Path, directory.Name).OpenChild(directory.Name);
            own = [.. opened.Errors];
        }

        directories[KeyOf(directory.Path)] = opened;
        if (reportsOwnFiles)
        {
            report.ReportWalked(own, directory.FullPath, shownPrefix + directory.Path);
        }
    }

    /// <summary>The rules of the directory an entry is in.</summary>
    /// <param name="path">The entry's path, as the walk gives it.</param>
    /// <param name="name">The entry's name.</param>
    public IgnoreDirectory ParentOf(string path, string name) => directories[KeyOf(path[..^name.Length])];

    // A search root may be given with a trailing separator, and the walk joins names with one.
    private static string KeyOf(string directory) => directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static bool IsBelow(string path, string directory) =>
        path.StartsWith(Path.TrimEndingDirectorySeparator(directory) + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private IgnoreDirectory Open(IgnoreOptions chosen, string searchRoot) =>
        IgnoreDirectory.OpenRoot(chosen, environment.IgnoreFiles, environment.WorkingDirectory, searchRoot);
}
