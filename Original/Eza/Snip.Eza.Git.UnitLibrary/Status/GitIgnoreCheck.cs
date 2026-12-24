using System.Text;
using System.Text.RegularExpressions;
using Snip.Eza.Git.Objects;
using Snip.Globset;
using Snip.Ignore;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Matches the entries of a working tree against its .gitignore files, the repository's info/exclude and git's global excludes
/// file. It tells what the rules say of the named entry only: what an ignored directory means for the entries in it is
/// <see cref="GitWorkTreeFolders"/>'s to decide. Opened directories are cached, so one instance is not safe to share between threads.
/// </summary>
internal sealed partial class GitIgnoreCheck
{
    private readonly GitIgnoreFiles _files;
    private readonly IgnoreDirectory _root;
    private readonly Dictionary<string, IgnoreDirectory> _openedDirectories = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="GitIgnoreCheck"/> class.</summary>
    /// <param name="workTreeDirectory">The full path of the top of the working tree.</param>
    /// <param name="location">The repository.</param>
    /// <param name="globalExcludesFile">The full path of git's global excludes file, or <see langword="null"/> for none.</param>
    /// <param name="ignoresCase">Whether core.ignorecase is on.</param>
    public GitIgnoreCheck(string workTreeDirectory, GitRepositoryLocation location, string? globalExcludesFile, bool ignoresCase)
    {
        _files = new GitIgnoreFiles(workTreeDirectory, location, ignoresCase);
        IgnoreOptions options = new()
        {
            UseDotIgnore = false,
            UseParentDirectories = false,
            CaseInsensitive = ignoresCase,
            Rules = GlobRules.Ripgrep16,
            GlobalGitIgnoreFile = globalExcludesFile,
        };
        _root = IgnoreDirectory.OpenRoot(options, _files, workTreeDirectory, workTreeDirectory);
        IgnoresTop = new[] { Path.Join(workTreeDirectory, ".gitignore"), Path.Join(workTreeDirectory, ".git", "info", "exclude"), globalExcludesFile }
            .Select(TopMatchIn)
            .FirstOrDefault(match => match != IgnoreMatch.None) == IgnoreMatch.Ignored;
    }

    /// <summary>
    /// Gets a value indicating whether the rules ignore the top itself, which only a pattern of nothing but wildcards and
    /// slashes, such as <c>*</c> or <c>/*</c>, does.
    /// </summary>
    public bool IgnoresTop { get; }

    /// <summary>Returns what the rules say of a directory's entry.</summary>
    /// <param name="directory">The directory's path relative to the top, with '/' separators; empty for the top.</param>
    /// <param name="name">The entry's name.</param>
    /// <param name="isDirectory">Whether the entry is a directory.</param>
    /// <returns>Whether they ignore it, keep it or say nothing.</returns>
    public IgnoreMatch Match(string directory, string name, bool isDirectory) => DirectoryAt(directory).Match(name, isDirectory);

    [GeneratedRegex(@"^!?/?(\*\*/)*\*+/?$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex OnlyWildcards();

    private IgnoreMatch TopMatchIn(string? path)
    {
        string text = path is not null && _files.ReadFile(path) is byte[] content ? Encoding.Latin1.GetString(content) : string.Empty;
        string? last = text.Split('\n').Select(line => line.TrimEnd('\r', ' ')).LastOrDefault(OnlyWildcards().IsMatch);
        if (last is null)
        {
            return IgnoreMatch.None;
        }

        return last[0] == '!' ? IgnoreMatch.Whitelisted : IgnoreMatch.Ignored;
    }

    private IgnoreDirectory DirectoryAt(string directory)
    {
        if (directory.Length == 0)
        {
            return _root;
        }

        if (!_openedDirectories.TryGetValue(directory, out IgnoreDirectory? opened))
        {
            (string parent, string name) = GitPath.Split(directory);
            opened = DirectoryAt(parent).OpenChild(name);
            _openedDirectories[directory] = opened;
        }

        return opened;
    }
}
