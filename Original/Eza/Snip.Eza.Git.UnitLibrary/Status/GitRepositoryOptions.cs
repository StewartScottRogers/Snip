using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Status;

/// <summary>The settings of git's configuration that change a status. eza 0.23.5 takes each as on when none says otherwise, on Windows too.</summary>
/// <param name="WorkTreeDirectory">The full path of the working tree: core.worktree, or the directory holding .git.</param>
/// <param name="IgnoresCase">core.ignorecase, which is off when none says otherwise.</param>
/// <param name="ComparesExecutableBit">core.filemode.</param>
/// <param name="HasLinks">core.symlinks.</param>
internal sealed record GitRepositoryOptions(string WorkTreeDirectory, bool IgnoresCase, bool ComparesExecutableBit, bool HasLinks)
{
    /// <summary>Reads the options of a repository.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="userFiles">The configuration outside it, which its own overrides.</param>
    /// <returns>The options.</returns>
    /// <exception cref="InvalidDataException">A configuration file is malformed, core.ignorecase is neither true nor false, or core.worktree is on a network share.</exception>
    public static GitRepositoryOptions Read(GitRepositoryLocation location, GitUserFiles userFiles)
    {
        string ownFile = Path.Join(location.CommonDirectory, "config");
        GitConfiguration configuration = GitConfiguration.ReadFor(location, userFiles.HomeDirectory, [.. userFiles.ConfigurationFiles, ownFile]);
        string? workTree = GitConfiguration.ReadFor(location, userFiles.HomeDirectory, [ownFile]).Find("core", string.Empty, "worktree")?.Value;
        return new GitRepositoryOptions(
            workTree is null
                ? location.WorkTreeDirectory
                : Path.TrimEndingDirectorySeparator(GitPathInRepository.Resolve(location.GitDirectory, workTree) ?? throw new InvalidDataException("core.worktree cannot be followed.")),
            configuration.IsOn("core", "ignorecase", defaultValue: false),
            IsOnUnlessOff(configuration, "filemode"),
            IsOnUnlessOff(configuration, "symlinks"));
    }

    // Measured: unlike core.ignorecase, a value that is neither true nor false here is no error.
    private static bool IsOnUnlessOff(GitConfiguration configuration, string name)
    {
        try
        {
            return configuration.IsOn("core", name, defaultValue: true);
        }
        catch (InvalidDataException)
        {
            return true;
        }
    }
}
