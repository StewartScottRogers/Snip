using System.Text;

using Snip.Globset;

namespace Snip.Ignore;

/// <summary>Reads and parses the ignore files <see cref="IgnoreOptions"/> selects.</summary>
internal sealed class IgnoreFileLoader(IgnoreOptions options, IIgnoreFileSystem fileSystem, string workingDirectory)
{
    private readonly IgnoreFileKind[] _kinds = SelectKinds(options);

    /// <summary>The options that select the files.</summary>
    public IgnoreOptions Options => options;

    /// <summary>The full path relative paths start from.</summary>
    public string WorkingDirectory => workingDirectory;

    /// <summary>The kinds of per-directory ignore file the options select, highest precedence first.</summary>
    public IReadOnlyList<IgnoreFileKind> Kinds => _kinds;

    /// <summary>
    /// The real path of a search root, whose directories above it can hold rules; null when it has none, or when no selected file could be
    /// there. Then no directory above it counts, as in both upstreams.
    /// </summary>
    public string? FindRealPath(string searchRoot) =>
        _kinds.Length > 0 || options.GlobalGitIgnoreFile is not null ? fileSystem.FindRealPath(searchRoot) : null;

    /// <summary>Whether <paramref name="directory"/> is the top of a git or Jujutsu repository.</summary>
    public bool IsRepository(string directory) =>
        fileSystem.Exists(Path.Join(directory, ".git")) || fileSystem.Exists(Path.Join(directory, ".jj"));

    /// <summary>What goes before the name of an entry of <paramref name="walkedPath"/> to match a pattern anchored to the working directory.</summary>
    public string RelativeToWorkingDirectory(string walkedPath) =>
        WalkedPath.RelativeTo(walkedPath, workingDirectory, comparesSegments: OperatingSystem.IsWindows());

    /// <summary>
    /// The name of the working directory when <paramref name="walkedPath"/> holds it and it matches anchored patterns as
    /// an empty path; otherwise null. fd takes the whole path off, so <c>/*</c> skips it; ripgrep 16.0.0 does not.
    /// </summary>
    public string? NameMatchedAsEmptyPath(string walkedPath)
    {
        string name = Path.GetFileName(workingDirectory);
        return options.Rules != GlobRules.Ripgrep16 && RelativeToWorkingDirectory(walkedPath + name + "/").Length == 0 ? name : null;
    }

    /// <summary>The rules of the file of <paramref name="kind"/> in <paramref name="directory"/>; null when it holds none or cannot be read.</summary>
    public IgnoreRules? LoadDirectoryFile(IgnoreFileKind kind, string directory, List<IgnoreFileError> errors)
    {
        string? path = kind.FileName is null ? GitExcludeFile.Locate(this, directory) : Path.Join(directory, kind.FileName);
        return path is null ? null : LoadWhenReadable(path, errors);
    }

    /// <summary>The rules of git's global excludes file; null when there is none. Its errors are dropped, as ripgrep drops them.</summary>
    public IgnoreRules? LoadGlobal() =>
        options.GlobalGitIgnoreFile is string path ? LoadWhenReadable(Path.Combine(workingDirectory, path), []) : null;

    /// <summary>
    /// The rules of the explicit ignore files, highest precedence first. One that cannot be read is an error. A named pipe is
    /// read like a file, because the caller named it.
    /// </summary>
    public IEnumerable<IgnoreRules> LoadExplicit(List<IgnoreFileError> errors)
    {
        List<IgnoreRules> loaded = [];
        foreach (string path in options.ExplicitIgnoreFiles)
        {
            try
            {
                loaded.Add(IgnoreRules.Parse(path, ReadExisting(Path.Combine(workingDirectory, path)), caseInsensitive: false, options.Rules, errors, options.BackslashIsSeparatorBesideDoubleStar));
            }
            catch (Exception exception) when (IsReadFailure(exception))
            {
                errors.Add(new IgnoreFileError(path, null, null, exception));
            }
        }

        loaded.Reverse();
        return loaded;
    }

    /// <summary>The file's bytes, or null when it is missing or cannot be read.</summary>
    public byte[]? ReadOrNull(string path)
    {
        try
        {
            return fileSystem.ReadFile(path);
        }
        catch (Exception exception) when (IsReadFailure(exception))
        {
            return null;
        }
    }

    private static IgnoreFileKind[] SelectKinds(IgnoreOptions options) =>
    [
        .. options.CustomFileNames.Select(name => new IgnoreFileKind(name, IsGit: false)),
        .. When(options.UseDotIgnore, new IgnoreFileKind(".ignore", IsGit: false)),
        .. When(options.UseGitIgnore, new IgnoreFileKind(".gitignore", IsGit: true)),
        .. When(options.UseGitExclude, new IgnoreFileKind(null, IsGit: true)),
    ];

    private static IgnoreFileKind[] When(bool isSelected, IgnoreFileKind kind) => isSelected ? [kind] : [];
    private static bool IsReadFailure(Exception exception) => exception is IOException or UnauthorizedAccessException;

    /// <summary>Both upstreams keep quiet about a line that is not UTF-8 when it is the file's only problem, unless the file is explicit.</summary>
    private static bool IsOnlyALineNotUtf8(List<IgnoreFileError> errors) => errors is [{ Exception: DecoderFallbackException }];

    private byte[] ReadExisting(string path)
    {
        if (fileSystem.ReadNamedFile(path) is byte[] content)
        {
            return content;
        }

        throw fileSystem.Exists(path)
            ? new UnauthorizedAccessException($"'{path}' is not a file.")
            : new FileNotFoundException($"'{path}' does not exist.", path);
    }

    private IgnoreRules? LoadWhenReadable(string path, List<IgnoreFileError> errors)
    {
        if (ReadOrNull(path) is not byte[] content)
        {
            return null;
        }

        List<IgnoreFileError> found = [];
        IgnoreRules rules = IgnoreRules.Parse(path, content, options.CaseInsensitive, options.Rules, found, options.BackslashIsSeparatorBesideDoubleStar);
        if (!IsOnlyALineNotUtf8(found))
        {
            errors.AddRange(found);
        }

        return rules.IsEmpty ? null : rules;
    }
}
