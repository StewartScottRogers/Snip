using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Index;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Status;

/// <summary>
/// The --git status eza 0.23.5 shows for the entries of one repository's working tree. Each file gets its staged and
/// unstaged column; each directory gets, per column, the highest-ranked status of the files under it (see
/// <see cref="GitStatusCode"/>), or "I" when git ignores it whole. What is not tracked follows <see cref="GitWorkTreeFolders"/>.
/// The tracked statuses are computed once when opened; untracked files are found on demand. One instance is not safe to share between threads.
/// </summary>
/// <remarks>
/// With <c>core.ignorecase</c> on, a tracked path matches the name on disk in any case but keeps the case git recorded, so
/// an entry whose name on disk differs shows no status, as in eza.
/// </remarks>
public sealed class GitRepositoryStatus
{
    private readonly string _workTreeDirectory;
    private readonly GitWorkTreeFolders _folders;
    private readonly GitWorkTreeFiles _files;
    private readonly HashSet<string> _trackedNames;
    private readonly Dictionary<string, GitStatus> _trackedFiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GitStatus> _trackedDirectories = new(StringComparer.Ordinal);

    private GitRepositoryStatus(GitRepositoryLocation location, GitUserFiles userFiles, GitSubmoduleVisits visits)
    {
        GitRepositoryOptions options = GitRepositoryOptions.Read(location, userFiles);
        StringComparer comparer = options.IgnoresCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        _workTreeDirectory = options.WorkTreeDirectory;
        _files = new GitWorkTreeFiles(_workTreeDirectory, comparer);
        IReadOnlyList<GitIndexEntry> index = GitIndexReader.ReadFromGitDirectory(location.GitDirectory);
        GitIgnoreCheck ignoreCheck = new(_workTreeDirectory, location, userFiles.ExcludesFile, options.IgnoresCase);
        _trackedNames = new HashSet<string>(comparer);
        Dictionary<string, GitTreeFile> head = new(comparer);
        foreach ((string path, GitTreeFile file) in GitTreeFlattener.FlattenHead(location))
        {
            head[path] = file;
        }

        _folders = new GitWorkTreeFolders(_files, ignoreCheck, index.Select(entry => entry.Path), index.Where(IsSubmodule).Select(entry => entry.Path), head.Keys, comparer);
        GitIndexWorkTreeComparer workTreeComparer = new(options.ComparesExecutableBit, options.HasLinks);
        GitSubmodules submodules = new(_workTreeDirectory, userFiles, visits);
        AddIndexed(index, head, entry => IsSubmodule(entry) ? submodules.Compare(entry, _files.Find(entry.Path)) : workTreeComparer.Compare(entry, _files.Find(entry.Path)));
        AddOnlyInHead(head);
    }

    /// <summary>Gets the full path of the top of the repository's working tree.</summary>
    public string WorkTreeDirectory => _workTreeDirectory;

    /// <summary>Opens the status of a repository that <see cref="GitRepositoryFormat.CanBeOpened"/>.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="userFiles">The files outside it that change how it is read.</param>
    /// <returns>The repository's status.</returns>
    /// <exception cref="InvalidDataException">HEAD, a ref, the index, an object or a setting the status needs is malformed.</exception>
    public static GitRepositoryStatus Open(GitRepositoryLocation location, GitUserFiles userFiles)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(userFiles);
        return Open(location, userFiles, new GitSubmoduleVisits());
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

    /// <summary>
    /// Returns the status eza shows for a link to a directory: the status git has for the directory's own path, such as a
    /// submodule's, and not that of what is in it.
    /// </summary>
    /// <param name="path">The full path of the directory the link leads to.</param>
    /// <returns>The status; "--" for a path outside the working tree.</returns>
    public GitStatus StatusOfLinkedDirectory(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (RelativePath(path) is not string relativePath || relativePath.Length == 0)
        {
            return GitStatus.Unmodified;
        }

        GitStatus tracked = _trackedFiles.GetValueOrDefault(relativePath);
        GitStatusCode alone = _folders.StatusOfDirectoryAlone(relativePath);
        return alone == GitStatusCode.Unmodified ? tracked : tracked with { Unstaged = alone };
    }

    /// <summary>Returns whether git ignores an entry, the check eza's --git-ignore filters by.</summary>
    /// <param name="path">The entry's path, full or relative to the current directory.</param>
    /// <param name="isDirectory">Whether eza lists the entry as a directory.</param>
    /// <returns><see langword="true"/> when the entry's unstaged column is "I".</returns>
    public bool IsIgnored(string path, bool isDirectory) => StatusOf(path, isDirectory).Unstaged == GitStatusCode.Ignored;

    /// <summary>Opens the status of a repository that may be a submodule.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="userFiles">The files outside it that change how it is read.</param>
    /// <param name="visits">The submodules already looked into.</param>
    /// <returns>The repository's status.</returns>
    internal static GitRepositoryStatus Open(GitRepositoryLocation location, GitUserFiles userFiles, GitSubmoduleVisits visits) => new(location, userFiles, visits);

    /// <summary>Returns whether anything in the working tree or the index changed.</summary>
    /// <param name="countsUntracked">Whether an untracked file is a change.</param>
    /// <returns><see langword="true"/> when something did.</returns>
    internal bool IsChanged(bool countsUntracked) =>
        _trackedDirectories.GetValueOrDefault(string.Empty) != GitStatus.Unmodified
        || (countsUntracked && _folders.StatusOfDirectory(string.Empty) == GitStatusCode.New);

    private static bool IsSubmodule(GitIndexEntry entry) => (entry.Mode & GitIndexWorkTreeComparer.TypeMask) == GitIndexWorkTreeComparer.SubmoduleType;

    private string? RelativePath(string path)
    {
        string relative = Path.GetRelativePath(_workTreeDirectory, Path.GetFullPath(path)).Replace(Path.DirectorySeparatorChar, '/');
        if (relative == ".." || relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            return null;
        }

        return relative == "." ? string.Empty : relative;
    }

    private void AddIndexed(IReadOnlyList<GitIndexEntry> index, Dictionary<string, GitTreeFile> head, Func<GitIndexEntry, GitStatusCode> compareWorkTree)
    {
        foreach (GitIndexEntry entry in index)
        {
            if (entry.Stage != 0)
            {
                AddTracked(entry.Path, new GitStatus(GitStatusCode.Unmodified, GitStatusCode.Conflicted));
                continue;
            }

            GitStatusCode unstaged = entry.IsTakenAsUnchanged ? GitStatusCode.Unmodified : compareWorkTree(entry);
            AddTracked(entry.Path, new GitStatus(GitHeadIndexComparer.Compare(head.GetValueOrDefault(entry.Path), entry), unstaged));
        }
    }

    private void AddOnlyInHead(Dictionary<string, GitTreeFile> head)
    {
        foreach ((string path, GitTreeFile file) in head.Where(entry => !_trackedNames.Contains(entry.Key)))
        {
            bool isFile = _files.Find(path) is { } onDisk && !GitWorkTreeFiles.IsDirectory(onDisk);
            AddTracked(path, new GitStatus(GitHeadIndexComparer.Compare(file, null), isFile ? _folders.StatusOfFile(path) : GitStatusCode.Unmodified));
        }
    }

    private void AddTracked(string path, GitStatus status)
    {
        _trackedNames.Add(path);
        _trackedFiles[path] = status;
        if (status == GitStatus.Unmodified)
        {
            return;
        }

        AddToDirectory(string.Empty, status);
        for (int slash = path.IndexOf('/'); slash >= 0; slash = path.IndexOf('/', slash + 1))
        {
            AddToDirectory(path[..slash], status);
        }
    }

    private void AddToDirectory(string directory, GitStatus status) =>
        _trackedDirectories[directory] = _trackedDirectories.GetValueOrDefault(directory).Combine(status);

    private GitStatus FileStatus(string relativePath)
    {
        if (_trackedFiles.TryGetValue(relativePath, out GitStatus status))
        {
            return status;
        }

        return _trackedNames.Contains(relativePath) ? GitStatus.Unmodified : new GitStatus(GitStatusCode.Unmodified, _folders.StatusOfFile(relativePath));
    }

    private GitStatus DirectoryStatus(string relativePath)
    {
        GitStatus tracked = _trackedDirectories.GetValueOrDefault(relativePath).Combine(_trackedFiles.GetValueOrDefault(relativePath));
        return _folders.StatusOfDirectory(relativePath) switch
        {
            GitStatusCode.Unmodified => tracked,
            GitStatusCode untracked => tracked with { Unstaged = untracked },
        };
    }
}
