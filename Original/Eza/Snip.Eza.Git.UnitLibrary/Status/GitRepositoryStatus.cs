using Snip.Eza.Git.Index;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Status;

/// <summary>
/// The --git status eza 0.23.5 shows for the entries of one repository's working tree. Each file gets its staged and
/// unstaged column; each directory gets, per column, the highest-ranked status of the files under it (see
/// <see cref="GitStatusCode"/>), or "-I" when git ignores it. Outside a repository eza shows no git column at all, so
/// <see cref="Open"/> returns <see langword="null"/> there. The tracked statuses are computed once when opened; untracked
/// files are found on demand. One instance is not safe to share between threads.
/// </summary>
public sealed class GitRepositoryStatus
{
    private readonly string _workTreeDirectory;
    private readonly GitIgnoreCheck _ignoreCheck;
    private readonly HashSet<string> _indexedPaths = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GitStatus> _trackedFiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GitStatus> _trackedDirectories = new(StringComparer.Ordinal);

    private GitRepositoryStatus(GitRepositoryLocation location, string? globalExcludesFile)
    {
        _workTreeDirectory = location.WorkTreeDirectory;
        _ignoreCheck = new GitIgnoreCheck(_workTreeDirectory, globalExcludesFile);
        IReadOnlyDictionary<string, GitTreeFile> head = GitTreeFlattener.FlattenHead(location);
        Dictionary<string, GitIndexEntry> index = new(StringComparer.Ordinal);
        foreach (GitIndexEntry entry in GitIndexReader.ReadFromGitDirectory(location.GitDirectory))
        {
            _indexedPaths.Add(entry.Path);
            if (entry.Stage == 0)
            {
                index[entry.Path] = entry;
            }
            else
            {
                AddTracked(entry.Path, new GitStatus(GitStatusCode.Unmodified, GitStatusCode.Conflicted));
            }
        }

        foreach (string path in head.Keys.Union(index.Keys).Where(path => !_trackedFiles.ContainsKey(path)))
        {
            GitTreeFile? headFile = head.GetValueOrDefault(path);
            GitIndexEntry? indexEntry = index.GetValueOrDefault(path);
            AddTracked(path, new GitStatus(GitHeadIndexComparer.Compare(headFile, indexEntry), CompareWorkTree(path, indexEntry)));
        }
    }

    /// <summary>Gets the full path of the top of the repository's working tree.</summary>
    public string WorkTreeDirectory => _workTreeDirectory;

    /// <summary>Opens the status of the repository holding <paramref name="directory"/>.</summary>
    /// <param name="directory">A directory eza lists, or the directory holding a file it lists.</param>
    /// <param name="globalExcludesFile">The full path of git's global excludes file, or <see langword="null"/> for none.</param>
    /// <returns>The repository's status, or <see langword="null"/> when <paramref name="directory"/> is in no repository, where eza prints no git column.</returns>
    public static GitRepositoryStatus? Open(string directory, string? globalExcludesFile)
    {
        ArgumentNullException.ThrowIfNull(directory);
        GitRepositoryLocation? location = GitRepositoryLocator.Find(directory);
        return location is null ? null : new GitRepositoryStatus(location, globalExcludesFile);
    }

    /// <summary>Returns the status eza shows for an entry.</summary>
    /// <param name="path">The entry's path, full or relative to the current directory.</param>
    /// <param name="isDirectory">Whether eza lists the entry as a directory.</param>
    /// <returns>The entry's status; "--" for a path outside the working tree.</returns>
    public GitStatus StatusOf(string path, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        string? relativePath = RelativePath(path);
        if (relativePath is null)
        {
            return GitStatus.Unmodified;
        }

        return isDirectory ? DirectoryStatus(relativePath) : FileStatus(relativePath);
    }

    /// <summary>Returns whether git ignores an entry, the check eza's --git-ignore filters by.</summary>
    /// <param name="path">The entry's path, full or relative to the current directory.</param>
    /// <param name="isDirectory">Whether eza lists the entry as a directory.</param>
    /// <returns><see langword="true"/> when the entry's status is "-I".</returns>
    public bool IsIgnored(string path, bool isDirectory) => StatusOf(path, isDirectory).Unstaged == GitStatusCode.Ignored;

    private static string JoinRelative(string directory, string name) => directory.Length == 0 ? name : directory + "/" + name;

    private string? RelativePath(string path)
    {
        string relative = Path.GetRelativePath(_workTreeDirectory, Path.GetFullPath(path)).Replace(Path.DirectorySeparatorChar, '/');
        if (relative == ".." || relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            return null;
        }

        return relative == "." ? string.Empty : relative;
    }

    private void AddTracked(string path, GitStatus status)
    {
        _trackedFiles[path] = status;
        AddToDirectory(string.Empty, status);
        for (int slash = path.IndexOf('/'); slash >= 0; slash = path.IndexOf('/', slash + 1))
        {
            AddToDirectory(path[..slash], status);
        }
    }

    private void AddToDirectory(string directory, GitStatus status) =>
        _trackedDirectories[directory] = _trackedDirectories.GetValueOrDefault(directory).Combine(status);

    private GitStatusCode CompareWorkTree(string path, GitIndexEntry? entry)
    {
        string fullPath = Path.Join(_workTreeDirectory, path);
        if (entry is not null)
        {
            return GitIndexWorkTreeComparer.Compare(entry, fullPath);
        }

        return File.Exists(fullPath) ? UntrackedStatus(path, isDirectory: false) : GitStatusCode.Unmodified;
    }

    private GitStatusCode UntrackedStatus(string relativePath, bool isDirectory) =>
        _ignoreCheck.IsIgnored(relativePath, isDirectory) ? GitStatusCode.Ignored : GitStatusCode.New;

    private GitStatus FileStatus(string relativePath) =>
        _trackedFiles.TryGetValue(relativePath, out GitStatus status)
            ? status
            : new GitStatus(GitStatusCode.Unmodified, UntrackedStatus(relativePath, isDirectory: false));

    private GitStatus DirectoryStatus(string relativePath)
    {
        if (relativePath.Length > 0 && _ignoreCheck.IsIgnored(relativePath, isDirectory: true))
        {
            return new GitStatus(GitStatusCode.Unmodified, GitStatusCode.Ignored);
        }

        if (_trackedFiles.TryGetValue(relativePath, out GitStatus submodule))
        {
            return submodule;
        }

        GitStatus tracked = _trackedDirectories.GetValueOrDefault(relativePath);
        return tracked.Unstaged != GitStatusCode.New && HoldsUntrackedFile(relativePath)
            ? tracked with { Unstaged = GitStatusCode.New }
            : tracked;
    }

    private bool HoldsUntrackedFile(string relativeDirectory)
    {
        foreach (FileSystemInfo entry in ReadableEntries(Path.Join(_workTreeDirectory, relativeDirectory)))
        {
            string relativePath = JoinRelative(relativeDirectory, entry.Name);
            bool isDirectory = entry is DirectoryInfo && entry.LinkTarget is null;
            if (IsUntrackedAndKept(relativePath, isDirectory))
            {
                return true;
            }
        }

        return false;
    }

    // Measured on eza 0.23.5: a directory that cannot be read holds nothing untracked, and so does one deleted since it was listed.
    private static FileSystemInfo[] ReadableEntries(string directory)
    {
        try
        {
            return new DirectoryInfo(directory).GetFileSystemInfos();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private bool IsUntrackedAndKept(string relativePath, bool isDirectory)
    {
        if (_indexedPaths.Contains(relativePath))
        {
            return false;
        }

        if (isDirectory)
        {
            return !_ignoreCheck.IsIgnored(relativePath, isDirectory: true) && HoldsUntrackedFile(relativePath);
        }

        return !_ignoreCheck.IsIgnored(relativePath, isDirectory: false);
    }
}
