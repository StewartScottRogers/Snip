using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Index;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Gives the unstaged column of a submodule, as measured on eza 0.23.5: modified when the commit checked out is not the index's or, unless
/// <c>ignore</c> in <c>.gitmodules</c> says otherwise, when anything in its own working tree changed. One not checked out is unmodified.
/// </summary>
internal sealed class GitSubmodules
{
    private static readonly string[] IgnoreValues = ["all", "dirty", "untracked", "none"];
    private readonly GitUserFiles userFiles;
    private readonly GitSubmoduleVisits visits;
    private readonly Lazy<GitConfiguration> modules;

    /// <summary>Initializes a new instance of the <see cref="GitSubmodules"/> class.</summary>
    /// <param name="workTreeDirectory">The full path of the top of the working tree the submodules are in.</param>
    /// <param name="userFiles">The files outside the repository that change how it is read.</param>
    /// <param name="visits">The submodules already looked into.</param>
    public GitSubmodules(string workTreeDirectory, GitUserFiles userFiles, GitSubmoduleVisits visits)
    {
        this.userFiles = userFiles;
        this.visits = visits;
        modules = new Lazy<GitConfiguration>(() => GitConfiguration.Read(Path.Join(workTreeDirectory, ".gitmodules")));
    }

    /// <summary>Compares a submodule's index entry with its working tree.</summary>
    /// <param name="entry">The index's entry.</param>
    /// <param name="onDisk">What stands at its path, or <see langword="null"/> for nothing.</param>
    /// <returns>The unstaged column's status.</returns>
    /// <exception cref="InvalidDataException"><c>.gitmodules</c> is malformed or its <c>ignore</c> has a value git does not know.</exception>
    public GitStatusCode Compare(GitIndexEntry entry, FileSystemInfo? onDisk)
    {
        string ignore = IgnoreSettingOf(entry.Path);
        if (onDisk is null)
        {
            return GitStatusCode.Deleted;
        }

        if (!GitWorkTreeFiles.IsDirectory(onDisk))
        {
            return GitStatusCode.TypeChange;
        }

        bool isCheckedOut = Path.Exists(Path.Join(onDisk.FullName, ".git"));
        return ignore != "all" && isCheckedOut && !IsUnchanged(entry.BlobId, onDisk.FullName, ignore) ? GitStatusCode.Modified : GitStatusCode.Unmodified;
    }

    // Measured: a submodule whose name is not its path keeps the default.
    private string IgnoreSettingOf(string path)
    {
        if (modules.Value.Find("submodule", path, "ignore") is not { } setting)
        {
            return "none";
        }

        return IgnoreValues.FirstOrDefault(value => value == setting.Value) ?? throw new InvalidDataException($"The submodule setting ignore is '{setting.Value}'.");
    }

    private bool IsUnchanged(string commitId, string directory, string ignore) =>
        GitRepositoryLocator.At(directory) is { } location
        && GitRepositoryFormat.CanBeOpened(location, userFiles)
        && CommitOf(location) == commitId
        && (ignore == "dirty" || visits.IsClean(location.GitDirectory, directory, ignore == "none", () => IsClean(location, commitId, ignore == "none")));

    private static string? CommitOf(GitRepositoryLocation location)
    {
        try
        {
            return GitReferenceReader.ReadHead(location).CommitId;
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }
    }

    // Measured: a submodule whose index cannot be read, or that lacks the commit checked out, counts as clean.
    private bool IsClean(GitRepositoryLocation location, string commitId, bool countsUntracked)
    {
        try
        {
            return GitObjectDatabase.Open(location).Read(commitId) is null || !GitRepositoryStatus.Open(location, userFiles, visits).IsChanged(countsUntracked);
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return true;
        }
    }
}
