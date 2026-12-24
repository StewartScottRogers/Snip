using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Objects;
using Snip.Ignore;

namespace Snip.Eza.Listing;

/// <summary>
/// Finds git's configuration outside a repository as eza 0.23.5 does. Measured: the user's is looked for in HOME before
/// USERPROFILE, and GIT_CONFIG_GLOBAL is not read.
/// </summary>
/// <param name="readEnvironmentVariable">Reads the variables that say where the files are.</param>
internal sealed class EzaGitUserFiles(Func<string, string?> readEnvironmentVariable)
{
    private readonly string? home = readEnvironmentVariable("HOME") ?? readEnvironmentVariable("USERPROFILE");
    private readonly string? configurationHome = readEnvironmentVariable("XDG_CONFIG_HOME");

    /// <summary>Gets the files of every repository: the system's and the user's configuration, and no excludes file.</summary>
    public GitUserFiles WithoutExcludes => new(null, [.. ConfigurationFiles()]);

    /// <summary>Returns the files of one repository, whose own configuration may name the global excludes file.</summary>
    /// <param name="repository">The repository.</param>
    /// <returns>The files.</returns>
    public GitUserFiles For(GitRepositoryLocation repository) => WithoutExcludes with
    {
        ExcludesFile = GitGlobalExcludesFile.Locate(
            new DiskIgnoreFileSystem(),
            repository.WorkTreeDirectory,
            home,
            configurationHome,
            rules: Globset.GlobRules.Ripgrep16,
            repositoryConfiguration: Path.Join(repository.CommonDirectory, "config")),
    };

    private IEnumerable<string> ConfigurationFiles()
    {
        yield return Path.GetFullPath("/etc/gitconfig");
        if (!string.IsNullOrEmpty(configurationHome) || home is not null)
        {
            yield return Path.GetFullPath(Path.Join(string.IsNullOrEmpty(configurationHome) ? Path.Join(home, ".config") : configurationHome, "git", "config"));
        }

        if (home is not null)
        {
            yield return Path.GetFullPath(Path.Join(home, ".gitconfig"));
        }
    }
}
