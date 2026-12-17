using Snip.Ignore;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Decides whether git ignores a path of a working tree: by the .gitignore files from the top of the working tree down,
/// .git/info/exclude and git's global excludes file. A .git folder is always ignored, and so is everything under an
/// ignored directory. Opened directories are cached, so one instance is not safe to share between threads.
/// </summary>
internal sealed class GitIgnoreCheck
{
    private const string GitFolderName = ".git";
    private readonly IgnoreDirectory _root;
    private readonly Dictionary<string, IgnoreDirectory> _openedDirectories = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="GitIgnoreCheck"/> class.</summary>
    /// <param name="workTreeDirectory">The full path of the top of the working tree.</param>
    /// <param name="globalExcludesFile">The full path of git's global excludes file, or <see langword="null"/> for none.</param>
    public GitIgnoreCheck(string workTreeDirectory, string? globalExcludesFile)
    {
        IgnoreOptions options = new()
        {
            UseDotIgnore = false,
            UseParentDirectories = false,
            GlobalGitIgnoreFile = globalExcludesFile,
        };
        _root = IgnoreDirectory.OpenRoot(options, new DiskIgnoreFileSystem(), workTreeDirectory, workTreeDirectory);
    }

    /// <summary>Returns whether git ignores the path.</summary>
    /// <param name="relativePath">The path relative to the top of the working tree, with '/' separators.</param>
    /// <param name="isDirectory">Whether the path is a directory.</param>
    /// <returns><see langword="true"/> when the path or a directory above it is ignored.</returns>
    public bool IsIgnored(string relativePath, bool isDirectory)
    {
        string[] names = relativePath.Split('/');
        IgnoreDirectory directory = _root;
        for (int depth = 0; depth < names.Length - 1; depth++)
        {
            if (IsIgnoredIn(directory, names[depth], isDirectory: true))
            {
                return true;
            }

            directory = OpenChild(directory, string.Join('/', names, 0, depth + 1), names[depth]);
        }

        return IsIgnoredIn(directory, names[^1], isDirectory);
    }

    private static bool IsIgnoredIn(IgnoreDirectory directory, string name, bool isDirectory) =>
        name == GitFolderName || directory.Match(name, isDirectory) == IgnoreMatch.Ignored;

    private IgnoreDirectory OpenChild(IgnoreDirectory parent, string relativePath, string name)
    {
        if (!_openedDirectories.TryGetValue(relativePath, out IgnoreDirectory? child))
        {
            child = parent.OpenChild(name);
            _openedDirectories[relativePath] = child;
        }

        return child;
    }
}
