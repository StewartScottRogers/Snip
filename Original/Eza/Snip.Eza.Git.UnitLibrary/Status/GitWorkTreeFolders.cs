using System.Diagnostics.CodeAnalysis;
using Snip.Eza.Metadata.Reading;
using Snip.Ignore;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Gives the unstaged status of what git does not track, by the rules measured on eza 0.23.5:
/// <list type="bullet">
/// <item>A directory a pattern ignores is ignored with everything in it, unless a tracked path is in it. Then git goes through it, and
/// an untracked file directly in it has no status, neither new nor ignored; a directory in it with no tracked path is ignored.</item>
/// <item>An untracked directory that holds anything named <c>.git</c>, broken or not, is one untracked entry with no status below it,
/// or, when it holds no file git would keep, ignored with everything below it.</item>
/// <item>The top's own <c>.git</c> is ignored; one in a directory git goes through has no status, nor has anything in it.</item>
/// <item>Any other untracked file is new or ignored, and a directory is new when a new file is anywhere below it.</item>
/// </list>
/// </summary>
internal sealed class GitWorkTreeFolders
{
    private const string GitName = ".git";
    private readonly GitWorkTreeFiles files;
    private readonly GitIgnoreCheck ignoreCheck;
    private readonly HashSet<string> trackedPaths;
    private readonly HashSet<string> submodules;
    private readonly HashSet<string> pathsOnlyInHead;
    private readonly HashSet<string> trackedFolders;
    private readonly Dictionary<string, GitFolder> folders = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> foldersHoldingNew = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="GitWorkTreeFolders"/> class.</summary>
    /// <param name="files">The names on disk.</param>
    /// <param name="ignoreCheck">The ignore rules.</param>
    /// <param name="indexedPaths">The paths of the index.</param>
    /// <param name="submodulePaths">Those of them that are submodules.</param>
    /// <param name="headPaths">The paths of HEAD. A file still at one the index lacks is counted by that path.</param>
    /// <param name="comparer">Compares paths, by core.ignorecase.</param>
    public GitWorkTreeFolders(
        GitWorkTreeFiles files,
        GitIgnoreCheck ignoreCheck,
        IEnumerable<string> indexedPaths,
        IEnumerable<string> submodulePaths,
        IEnumerable<string> headPaths,
        StringComparer comparer)
    {
        this.files = files;
        this.ignoreCheck = ignoreCheck;
        trackedPaths = new HashSet<string>(indexedPaths, comparer);
        submodules = new HashSet<string>(submodulePaths, comparer);
        pathsOnlyInHead = new HashSet<string>(headPaths.Where(path => !trackedPaths.Contains(path)), comparer);
        trackedFolders = new HashSet<string>(comparer);
        foreach (string path in trackedPaths)
        {
            for (int slash = path.LastIndexOf('/'); slash > 0 && trackedFolders.Add(path[..slash]); slash = path.LastIndexOf('/', slash - 1))
            {
            }
        }

        folders[string.Empty] = new GitFolder(GitFolderKind.Entered, ignoreCheck.IgnoresTop);
    }

    /// <summary>Returns how git looks at a directory.</summary>
    /// <param name="path">The directory's path relative to the top.</param>
    /// <returns>The answer; <see cref="GitFolderKind.Opaque"/> for the top of a repository of its own and for what is below it.</returns>
    public GitFolder FolderAt(string path)
    {
        if (!folders.TryGetValue(path, out GitFolder folder))
        {
            (string parent, string name) = GitPath.Split(path);
            folder = Decide(path, name, FolderAt(parent), parent);
            folders[path] = folder;
        }

        return folder;
    }

    /// <summary>Returns the status of an untracked file.</summary>
    /// <param name="path">The file's path relative to the top.</param>
    /// <returns><see cref="GitStatusCode.New"/>, <see cref="GitStatusCode.Ignored"/>, or <see cref="GitStatusCode.Unmodified"/> where git gives none.</returns>
    public GitStatusCode StatusOfFile(string path)
    {
        (string parent, string name) = GitPath.Split(path);
        GitFolder folder = FolderAt(parent);
        return folder.Kind switch
        {
            GitFolderKind.Ignored => GitStatusCode.Ignored,
            GitFolderKind.Opaque => GitStatusCode.Unmodified,
            _ => StatusOfFileIn(folder, parent, name),
        };
    }

    /// <summary>Returns the status of a directory by what is untracked in it.</summary>
    /// <param name="path">The directory's path relative to the top.</param>
    /// <returns><see cref="GitStatusCode.New"/>, <see cref="GitStatusCode.Ignored"/> or <see cref="GitStatusCode.Unmodified"/>.</returns>
    public GitStatusCode StatusOfDirectory(string path) => FolderAt(path).Kind switch
    {
        GitFolderKind.Ignored => GitStatusCode.Ignored,
        GitFolderKind.Opaque => IsTopOfRepository(path) ? GitStatusCode.New : GitStatusCode.Unmodified,
        _ => HoldsNew(path) ? GitStatusCode.New : GitStatusCode.Unmodified,
    };

    /// <summary>Returns the status git has for a directory's own path, not for what is in it: what eza shows for a link to it.</summary>
    /// <param name="path">The directory's path relative to the top.</param>
    /// <returns>The status.</returns>
    public GitStatusCode StatusOfDirectoryAlone(string path) =>
        FolderAt(path).Kind == GitFolderKind.Entered ? GitStatusCode.Unmodified : StatusOfDirectory(path);

    // git passes over pipes, sockets and devices, which only Linux and macOS have.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static GitStatusCode UnlessSpecial(GitStatusCode status, FileSystemInfo? entry) =>
        entry?.LinkTarget is null && SystemRegularFile.IsSpecial(entry?.FullName) ? GitStatusCode.Unmodified : status;

    private static GitStatusCode StatusByRules(IgnoreMatch match, bool folderIsIgnored)
    {
        GitStatusCode status = match == IgnoreMatch.Ignored ? GitStatusCode.Ignored : GitStatusCode.New;
        return folderIsIgnored && match != IgnoreMatch.Whitelisted ? GitStatusCode.Unmodified : status;
    }

    private GitStatusCode StatusOfFileIn(GitFolder folder, string parent, string name)
    {
        if (name == GitName)
        {
            return parent.Length == 0 ? GitStatusCode.Ignored : GitStatusCode.Unmodified;
        }

        GitStatusCode status = StatusByRules(ignoreCheck.Match(parent, name, isDirectory: false), folder.IsIgnored);
        return UnlessSpecial(status, files.Find(GitPath.Join(parent, name)));
    }

    private GitFolder Decide(string path, string name, GitFolder parentFolder, string parent)
    {
        if (parentFolder.Kind != GitFolderKind.Entered)
        {
            return parentFolder;
        }

        if (submodules.Contains(path))
        {
            return new GitFolder(GitFolderKind.Opaque, IsIgnored: false);
        }

        bool isIgnored = Ignores(ignoreCheck.Match(parent, name, isDirectory: true), parentFolder.IsIgnored);
        return new GitFolder(trackedFolders.Contains(path) ? GitFolderKind.Entered : KindOfUntracked(path, name, parent, isIgnored), isIgnored);
    }

    private static bool Ignores(IgnoreMatch match, bool parentIsIgnored) =>
        match == IgnoreMatch.None ? parentIsIgnored : match == IgnoreMatch.Ignored;

    private static GitFolderKind KindOfGitFolder(string parent) => parent.Length == 0 ? GitFolderKind.Ignored : GitFolderKind.Opaque;

    private GitFolderKind KindOfUntracked(string path, string name, string parent, bool isIgnored)
    {
        if (name == GitName)
        {
            return KindOfGitFolder(parent);
        }

        if (isIgnored)
        {
            return GitFolderKind.Ignored;
        }

        // With core.ignorecase on, .GIT is found too, but it makes a repository only where the disk takes it for .git.
        if (!files.EntriesOf(path).ContainsKey(GitName) || !Path.Exists(Path.Join(files.Top, path, GitName)))
        {
            return GitFolderKind.Entered;
        }

        return HoldsKeptFile(path) ? GitFolderKind.Opaque : GitFolderKind.Ignored;
    }

    private bool IsTopOfRepository(string path)
    {
        (string parent, string name) = GitPath.Split(path);
        return name != GitName && !submodules.Contains(path) && FolderAt(parent).Kind == GitFolderKind.Entered;
    }

    private bool HoldsKeptFile(string directory) => files.EntriesOf(directory).Any(entry =>
    {
        bool isDirectory = GitWorkTreeFiles.IsDirectory(entry.Value);
        return entry.Key != GitName
            && ignoreCheck.Match(directory, entry.Key, isDirectory) != IgnoreMatch.Ignored
            && (!isDirectory || HoldsKeptFile(GitPath.Join(directory, entry.Key)));
    });

    private bool HoldsNew(string directory)
    {
        if (!foldersHoldingNew.TryGetValue(directory, out bool holdsNew))
        {
            holdsNew = files.EntriesOf(directory).Any(entry => IsNew(GitPath.Join(directory, entry.Key), entry.Value));
            foldersHoldingNew[directory] = holdsNew;
        }

        return holdsNew;
    }

    private bool IsNew(string path, FileSystemInfo entry)
    {
        if (GitWorkTreeFiles.IsDirectory(entry))
        {
            return StatusOfDirectory(path) == GitStatusCode.New;
        }

        return !trackedPaths.Contains(path) && !pathsOnlyInHead.Contains(path) && StatusOfFile(path) == GitStatusCode.New;
    }
}
