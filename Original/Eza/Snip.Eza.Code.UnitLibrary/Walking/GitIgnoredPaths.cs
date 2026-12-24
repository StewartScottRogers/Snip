using System.Text;
using Snip.Eza.Git.Objects;
using Snip.Ignore;

namespace Snip.Eza.Code.Walking;

/// <summary>
/// Which paths eza 0.23.5 leaves out of a count because git ignores them, by the <c>.gitignore</c> files,
/// <c>info/exclude</c> and the global excludes file of the repository a walk starts in. A tracked file that a pattern
/// matches is left out too.
/// </summary>
/// <remarks>
/// The path itself is matched first and then each directory above it, and the first that a pattern names decides, so
/// <c>*</c> with <c>!*.rs</c> keeps <c>sub/a.rs</c> when the walk starts in <c>sub</c>. Measured, the two builds differ:
/// <list type="bullet">
/// <item>On Unix the paths are relative to the top of the working tree and every directory's <c>.gitignore</c> applies.</item>
/// <item>On Windows only the one at the top applies, and it is matched against the absolute path. So <c>/build</c> and
/// <c>src/gen</c> ignore nothing, <c>**/src/gen</c> does, and a pattern naming a directory above the working tree ignores
/// everything.</item>
/// </list>
/// </remarks>
internal sealed class GitIgnoredPaths
{
    private readonly string baseDirectory;
    private readonly Dictionary<string, IgnoreDirectory> directories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IgnoreMatch> directoryMatches = new(StringComparer.Ordinal);

    private GitIgnoredPaths(string baseDirectory, IgnoreDirectory root)
    {
        this.baseDirectory = baseDirectory;
        directories[string.Empty] = root;
        directoryMatches[string.Empty] = IgnoreMatch.None;
    }

    /// <summary>Opens the ignore rules of the repository a directory is in.</summary>
    /// <param name="directory">The directory a walk starts in.</param>
    /// <param name="readEnvironmentVariable">Reads the variables that say where git's own configuration is.</param>
    /// <param name="windows">Whether to match as eza's Windows build does.</param>
    /// <returns>The rules, or <see langword="null"/> when the directory is in no repository, where nothing is ignored.</returns>
    public static GitIgnoredPaths? Open(string directory, Func<string, string?> readEnvironmentVariable, bool windows)
    {
        if (GitRepositoryLocator.Find(directory) is not { } repository || !File.Exists(Path.Join(repository.GitDirectory, "HEAD")))
        {
            return null;
        }

        string configurationFile = Path.Join(repository.CommonDirectory, "config");
        string? home = readEnvironmentVariable("HOME") ?? readEnvironmentVariable("USERPROFILE");
        DiskIgnoreFileSystem disk = new();
        IgnoreOptions options = new()
        {
            UseDotIgnore = false,
            UseParentDirectories = false,
            CaseInsensitive = IgnoresCase(ReadOrEmpty(disk, configurationFile)),
            Rules = Globset.GlobRules.Ripgrep16,
            GlobalGitIgnoreFile = GitGlobalExcludesFile.Locate(
                disk, repository.WorkTreeDirectory, home, readEnvironmentVariable("XDG_CONFIG_HOME"), rules: Globset.GlobRules.Ripgrep16, repositoryConfiguration: configurationFile),
        };
        string top = repository.WorkTreeDirectory;
        return windows
            ? new GitIgnoredPaths(string.Empty, IgnoreDirectory.OpenRoot(
                options, new TopOnlyIgnoreFileSystem(repository, options.GlobalGitIgnoreFile), TopOnlyIgnoreFileSystem.Root, TopOnlyIgnoreFileSystem.Root))
            : new GitIgnoredPaths(top, IgnoreDirectory.OpenRoot(options, disk, top, top));
    }

    /// <summary>Returns whether git ignores a path.</summary>
    /// <param name="fullPath">The full path, inside the working tree.</param>
    /// <param name="isDirectory">Whether it is a directory.</param>
    /// <returns><see langword="true"/> when a walk leaves it out.</returns>
    public bool IsIgnored(string fullPath, bool isDirectory)
    {
        string path = baseDirectory.Length == 0 ? fullPath : Path.GetRelativePath(baseDirectory, fullPath);
        return Match(string.Join('/', path.Split(['/', Path.DirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries)), isDirectory) == IgnoreMatch.Ignored;
    }

    private static bool IgnoresCase(byte[] configuration)
    {
        using StreamReader lines = new(new MemoryStream(configuration), Encoding.UTF8);
        while (lines.ReadLine() is string line)
        {
            if (SetsIgnoreCase(line))
            {
                return true;
            }
        }

        return false;
    }

    // A configuration that may not be read counts as an empty one, as in eza.
    private static byte[] ReadOrEmpty(DiskIgnoreFileSystem disk, string path)
    {
        try
        {
            return disk.ReadFile(path) ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static bool SetsIgnoreCase(string line)
    {
        string[] setting = line.Split('=', StringSplitOptions.TrimEntries);
        return setting.SequenceEqual(["ignorecase", "true"], StringComparer.OrdinalIgnoreCase);
    }

    private static (string Parent, string Name) Split(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? (string.Empty, path) : (path[..slash], path[(slash + 1)..]);
    }

    private IgnoreMatch Match(string path, bool isDirectory)
    {
        (string parent, string name) = Split(path);
        IgnoreMatch own = DirectoryAt(parent).Match(name, isDirectory);
        return own == IgnoreMatch.None ? DirectoryMatch(parent) : own;
    }

    private IgnoreMatch DirectoryMatch(string path)
    {
        if (!directoryMatches.TryGetValue(path, out IgnoreMatch match))
        {
            match = Match(path, isDirectory: true);
            directoryMatches[path] = match;
        }

        return match;
    }

    private IgnoreDirectory DirectoryAt(string path)
    {
        if (!directories.TryGetValue(path, out IgnoreDirectory? directory))
        {
            (string parent, string name) = Split(path);
            directory = DirectoryAt(parent).OpenChild(name);
            directories[path] = directory;
        }

        return directory;
    }
}
