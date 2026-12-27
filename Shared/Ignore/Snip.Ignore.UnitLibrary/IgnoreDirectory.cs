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
    private readonly string _walkedPath;
    private readonly string? _nameMatchedAsEmptyPath;
    private readonly bool _isInRepository;

    // One array per kind, highest precedence first, each nearest file first. The last two are the global and explicit files.
    private readonly AppliedIgnoreRules[][] _rulesByKind;

    private IgnoreDirectory(IgnoreFileLoader loader, string fullPath, string walkedPath, bool isInRepository, AppliedIgnoreRules[][] rulesByKind, IReadOnlyList<IgnoreFileError> errors)
    {
        _loader = loader;
        _fullPath = fullPath;
        _walkedPath = walkedPath;
        _nameMatchedAsEmptyPath = loader.NameMatchedAsEmptyPath(walkedPath);
        _isInRepository = isInRepository;
        _rulesByKind = rulesByKind;
        Errors = errors;
    }

    /// <summary>
    /// The problems found while opening this directory. A search root's start with those of the explicit files and go
    /// on with those of the directories above it, from the top; a child's are only its own.
    /// </summary>
    public IReadOnlyList<IgnoreFileError> Errors { get; }

    /// <summary>Opens the directory a walk starts from.</summary>
    /// <param name="options">Which ignore files apply.</param>
    /// <param name="fileSystem">Where to read them.</param>
    /// <param name="workingDirectory">The full path relative paths start from.</param>
    /// <param name="searchRoot">
    /// The directory, as the user gave it: global and explicit patterns match the path as written. The directories above it
    /// are those of its real path, by <see cref="IIgnoreFileSystem.FindRealPath"/>, and their patterns match that path.
    /// </param>
    /// <param name="directoryPath">
    /// The full path to read the directory by, when the system reaches another one than the text of <paramref name="searchRoot"/> names,
    /// as through <c>..</c> after a link on Linux and macOS; null to take it from <paramref name="searchRoot"/>.
    /// </param>
    public static IgnoreDirectory OpenRoot(IgnoreOptions options, IIgnoreFileSystem fileSystem, string workingDirectory, string searchRoot, string? directoryPath = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(workingDirectory);
        ArgumentNullException.ThrowIfNull(searchRoot);
        IgnoreFileLoader loader = new(options, fileSystem, workingDirectory);
        List<IgnoreFileError> errors = [];
        string walkedPath = WalkedPath.From(searchRoot);
        string prefix = loader.RelativeToWorkingDirectory(walkedPath);
        AppliedIgnoreRules[] explicitRules = [.. loader.LoadExplicit(errors).Select(rules => new AppliedIgnoreRules(rules, prefix))];
        string fullPath = Path.TrimEndingDirectorySeparator(directoryPath ?? Path.GetFullPath(Path.Combine(workingDirectory, searchRoot)));

        IgnoreDirectory directory = new(loader, "", "", false, [.. Enumerable.Repeat<AppliedIgnoreRules[]>([], loader.Kinds.Count + 2)], []);
        string? realPath = loader.FindRealPath(fullPath);
        foreach (string ancestor in AncestorsFromTheTop(realPath))
        {
            directory = directory.Open(ancestor, Path.GetFileName(ancestor), "", appliesFiles: options.UseParentDirectories, errors);
        }

        directory = directory.Open(fullPath, Path.GetFileName(realPath) ?? "", walkedPath, appliesFiles: true, errors);
        directory._rulesByKind[^2] = loader.LoadGlobal() is IgnoreRules global ? [new AppliedIgnoreRules(global, prefix)] : [];
        directory._rulesByKind[^1] = explicitRules;
        return directory;
    }

    /// <summary>Opens the directory <paramref name="name"/> inside this one.</summary>
    /// <param name="name">The child directory's name, without a path.</param>
    public IgnoreDirectory OpenChild(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Open(Path.Join(_fullPath, name), name, _walkedPath + name + "/", appliesFiles: true, []);
    }

    /// <summary>What the ignore files say about this directory's entry <paramref name="name"/>.</summary>
    /// <param name="name">The entry's name, without a path.</param>
    /// <param name="isDirectory">Whether the entry is a directory.</param>
    public IgnoreMatch Match(string name, bool isDirectory) => FindDecidingRule(name, isDirectory) switch
    {
        null => IgnoreMatch.None,
        { IsWhitelist: true } => IgnoreMatch.Whitelisted,
        _ => IgnoreMatch.Ignored,
    };

    /// <summary>The line of an ignore file that decides about this directory's entry <paramref name="name"/>; null when none matches it.</summary>
    /// <param name="name">The entry's name, without a path.</param>
    /// <param name="isDirectory">Whether the entry is a directory.</param>
    public IgnoreRule? FindDecidingRule(string name, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(name);
        for (int kind = 0; kind < _rulesByKind.Length; kind++)
        {
            IgnoreRule? rule = kind == _rulesByKind.Length - 2 && !GitFilesApply(_isInRepository)
                ? null
                : FindInNearest(_rulesByKind[kind], name, isDirectory, kind >= _loader.Kinds.Count && name == _nameMatchedAsEmptyPath);
            if (rule is not null)
            {
                return rule;
            }
        }

        return null;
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

    private static IgnoreRule? FindInNearest(AppliedIgnoreRules[] nearestFirst, string name, bool isDirectory, bool isEmptyPath)
    {
        foreach (AppliedIgnoreRules rules in nearestFirst)
        {
            IgnoreRule? rule = isEmptyPath ? rules.Rules.Find("", isDirectory) : rules.Find(name, isDirectory);
            if (rule is not null)
            {
                return rule;
            }
        }

        return null;
    }

    private static Stack<string> AncestorsFromTheTop(string? realPath)
    {
        Stack<string> ancestors = new();
        for (string? ancestor = Path.GetDirectoryName(realPath); ancestor is not null; ancestor = Path.GetDirectoryName(ancestor))
        {
            ancestors.Push(ancestor);
        }

        return ancestors;
    }

    private bool GitFilesApply(bool isInRepository) => isInRepository || !_loader.Options.RequireGitRepository;

    /// <summary>Whether a directory's own file of this kind counts.</summary>
    private bool AppliesIn(IgnoreFileKind file, bool isInRepository) => !file.IsGit || GitFilesApply(isInRepository);

    /// <summary>Whether files of this kind from further up stop at the directory.</summary>
    private bool StopsAt(IgnoreFileKind file, bool isRepository) => file.IsGit && isRepository && _loader.Options.RequireGitRepository;

    // The name is the directory's real one, which a search root's full path need not end in.
    private IgnoreDirectory Open(string fullPath, string name, string walkedPath, bool appliesFiles, List<IgnoreFileError> errors)
    {
        bool isRepository = _loader.IsRepository(fullPath);
        bool isInRepository = isRepository || _isInRepository;
        AppliedIgnoreRules[][] rulesByKind =
        [
            .. _rulesByKind.SkipLast(2).Select(inherited => Inside(name, inherited)),
            .. _rulesByKind.TakeLast(2).Select(inherited => InWalkedPath(walkedPath, inherited)),
        ];
        for (int kind = 0; kind < _loader.Kinds.Count; kind++)
        {
            IgnoreFileKind file = _loader.Kinds[kind];
            AppliedIgnoreRules[] inherited = StopsAt(file, isRepository) ? [] : rulesByKind[kind];

            // The upstreams also report the bad lines of files whose rules do not apply: git's outside a repository, and
            // those above the search root without UseParentDirectories.
            IgnoreRules? own = _loader.LoadDirectoryFile(file, fullPath, errors);
            rulesByKind[kind] = own is not null && appliesFiles && AppliesIn(file, isInRepository) ? [new AppliedIgnoreRules(own, ""), .. inherited] : inherited;
        }

        return new IgnoreDirectory(_loader, fullPath, walkedPath, isInRepository, rulesByKind, errors);
    }

    private static AppliedIgnoreRules[] Inside(string childName, AppliedIgnoreRules[] rules) =>
        [.. rules.Select(applied => applied.Inside(childName))];

    /// <summary>Rules anchored to the working directory. A walk that starts above it can come into it.</summary>
    private AppliedIgnoreRules[] InWalkedPath(string walkedPath, AppliedIgnoreRules[] rules)
    {
        if (rules.Length == 0)
        {
            return rules;
        }

        string prefix = _loader.RelativeToWorkingDirectory(walkedPath);
        return [.. rules.Select(applied => applied with { Prefix = prefix })];
    }
}
