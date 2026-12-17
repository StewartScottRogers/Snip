namespace Snip.Ignore;

/// <summary>
/// Decides which entries of one directory to skip, by the ignore files that reach it. A walk opens its search root with
/// <see cref="OpenRoot"/> and each directory it descends into with <see cref="OpenChild"/>. An instance never changes,
/// so threads can share it.
/// <para>
/// The kind of file decides first: custom files, <c>.ignore</c>, <c>.gitignore</c>, <c>info/exclude</c>, git's global
/// excludes, then explicit files. Within a kind the file nearest the entry decides, and within a file the last matching
/// line.
/// </para>
/// <para>
/// Rules apply to the named entry only: a caller skips what is below a directory by not descending into it. The search
/// root itself is never tested.
/// </para>
/// </summary>
public sealed class IgnoreDirectory
{
    private readonly IgnoreFileLoader _loader;
    private readonly string _fullPath;
    private readonly bool _isInRepository;

    // One array per kind, highest precedence first, each nearest file first. The last two are the global and explicit files.
    private readonly AppliedIgnoreRules[][] _rulesByKind;

    private IgnoreDirectory(IgnoreFileLoader loader, string fullPath, bool isInRepository, AppliedIgnoreRules[][] rulesByKind, IReadOnlyList<IgnoreFileError> errors)
    {
        _loader = loader;
        _fullPath = fullPath;
        _isInRepository = isInRepository;
        _rulesByKind = rulesByKind;
        Errors = errors;
    }

    /// <summary>
    /// The problems found while opening this directory. A search root's include those of the directories above it and of
    /// the explicit files; a child's are only its own.
    /// </summary>
    public IReadOnlyList<IgnoreFileError> Errors { get; }

    /// <summary>Opens the directory a walk starts from.</summary>
    /// <param name="options">Which ignore files apply.</param>
    /// <param name="fileSystem">Where to read them.</param>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    /// <param name="searchRoot">
    /// The directory, as the user gave it: global and explicit patterns match the path as written. Symbolic links in it
    /// are not resolved, so the directories above it are those its text names.
    /// </param>
    public static IgnoreDirectory OpenRoot(IgnoreOptions options, IIgnoreFileSystem fileSystem, string workingDirectory, string searchRoot)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(workingDirectory);
        ArgumentNullException.ThrowIfNull(searchRoot);
        IgnoreFileLoader loader = new(options, fileSystem, workingDirectory);
        List<IgnoreFileError> errors = [];
        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(workingDirectory, searchRoot)));

        IgnoreDirectory directory = new(loader, "", false, [.. Enumerable.Repeat<AppliedIgnoreRules[]>([], loader.Kinds.Count + 2)], []);
        foreach (string ancestor in AncestorsFromTheTop(fullPath))
        {
            directory = directory.Open(ancestor, options.UseParentDirectories, errors);
        }

        directory = directory.Open(fullPath, readsFiles: true, errors);
        string prefix = PrefixFromWorkingDirectory(workingDirectory, searchRoot);
        directory._rulesByKind[^2] = loader.LoadGlobal() is IgnoreRules global ? [new AppliedIgnoreRules(global, prefix)] : [];
        directory._rulesByKind[^1] = [.. loader.LoadExplicit(errors).Select(rules => new AppliedIgnoreRules(rules, prefix))];
        return directory;
    }

    /// <summary>Opens the directory <paramref name="name"/> inside this one.</summary>
    /// <param name="name">The child directory's name, without a path.</param>
    public IgnoreDirectory OpenChild(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Open(Path.Join(_fullPath, name), readsFiles: true, []);
    }

    /// <summary>What the ignore files say about this directory's entry <paramref name="name"/>.</summary>
    /// <param name="name">The entry's name, without a path.</param>
    /// <param name="isDirectory">Whether the entry is a directory.</param>
    public IgnoreMatch Match(string name, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(name);
        for (int kind = 0; kind < _rulesByKind.Length; kind++)
        {
            IgnoreMatch match = kind == _rulesByKind.Length - 2 && !GitFilesApply(_isInRepository)
                ? IgnoreMatch.None
                : MatchNearest(_rulesByKind[kind], name, isDirectory);
            if (match != IgnoreMatch.None)
            {
                return match;
            }
        }

        return IgnoreMatch.None;
    }

    /// <summary>
    /// Whether a walk skips this directory's entry <paramref name="name"/>: an ignore file ignores it, or it is hidden
    /// and neither an ignore file nor <see cref="IgnoreOptions.IncludeHidden"/> keeps it.
    /// </summary>
    /// <param name="name">The entry's name, without a path. One that starts with <c>.</c> is hidden.</param>
    /// <param name="isDirectory">Whether the entry is a directory.</param>
    /// <param name="hasHiddenAttribute">Whether the file system marks the entry hidden, as Windows can.</param>
    public bool IsSkipped(string name, bool isDirectory, bool hasHiddenAttribute) => Match(name, isDirectory) switch
    {
        IgnoreMatch.Ignored => true,
        IgnoreMatch.Whitelisted => false,
        _ => !_loader.Options.IncludeHidden && (hasHiddenAttribute || name.StartsWith('.')),
    };

    private static IgnoreMatch MatchNearest(AppliedIgnoreRules[] nearestFirst, string name, bool isDirectory)
    {
        foreach (AppliedIgnoreRules rules in nearestFirst)
        {
            IgnoreMatch match = rules.Match(name, isDirectory);
            if (match != IgnoreMatch.None)
            {
                return match;
            }
        }

        return IgnoreMatch.None;
    }

    private static Stack<string> AncestorsFromTheTop(string fullPath)
    {
        Stack<string> ancestors = new();
        for (string? ancestor = Path.GetDirectoryName(fullPath); ancestor is not null; ancestor = Path.GetDirectoryName(ancestor))
        {
            ancestors.Push(ancestor);
        }

        return ancestors;
    }

    /// <summary>
    /// What goes before an entry of <paramref name="searchRoot"/> for a pattern anchored to the working directory. Only
    /// the working directory and a leading <c>./</c> come off: ripgrep matches <c>s/../s/a</c> as it is written.
    /// </summary>
    private static string PrefixFromWorkingDirectory(string workingDirectory, string searchRoot)
    {
        string root = WithTrailingSlash(searchRoot);
        string start = Path.IsPathRooted(searchRoot) ? WithTrailingSlash(workingDirectory) : "./";
        return root.StartsWith(start, StringComparison.Ordinal) ? root[start.Length..] : root.TrimStart('/');
    }

    private static string WithTrailingSlash(string path) => path.Replace(Path.DirectorySeparatorChar, '/').TrimEnd('/') + "/";

    private bool GitFilesApply(bool isInRepository) => isInRepository || !_loader.Options.RequireGitRepository;

    /// <summary>Whether a directory's own file of this kind counts.</summary>
    private bool AppliesIn(IgnoreFileKind file, bool isInRepository) => !file.IsGit || GitFilesApply(isInRepository);

    /// <summary>Whether files of this kind from further up stop at the directory.</summary>
    private bool StopsAt(IgnoreFileKind file, bool isRepository) => file.IsGit && isRepository && _loader.Options.RequireGitRepository;

    private IgnoreDirectory Open(string fullPath, bool readsFiles, List<IgnoreFileError> errors)
    {
        string name = Path.GetFileName(fullPath);
        bool isRepository = _loader.IsRepository(fullPath);
        bool isInRepository = isRepository || _isInRepository;
        AppliedIgnoreRules[][] rulesByKind = [.. _rulesByKind.Select(inherited => Inside(name, inherited))];
        for (int kind = 0; kind < _loader.Kinds.Count; kind++)
        {
            IgnoreFileKind file = _loader.Kinds[kind];
            AppliedIgnoreRules[] inherited = StopsAt(file, isRepository) ? [] : rulesByKind[kind];
            rulesByKind[kind] = readsFiles && AppliesIn(file, isInRepository) ? WithOwnFile(file, fullPath, inherited, errors) : inherited;
        }

        return new IgnoreDirectory(_loader, fullPath, isInRepository, rulesByKind, errors);
    }

    private static AppliedIgnoreRules[] Inside(string childName, AppliedIgnoreRules[] rules) =>
        [.. rules.Select(applied => applied.Inside(childName))];

    private AppliedIgnoreRules[] WithOwnFile(IgnoreFileKind kind, string fullPath, AppliedIgnoreRules[] inherited, List<IgnoreFileError> errors) =>
        _loader.LoadDirectoryFile(kind, fullPath, errors) is IgnoreRules own ? [new AppliedIgnoreRules(own, ""), .. inherited] : inherited;
}
