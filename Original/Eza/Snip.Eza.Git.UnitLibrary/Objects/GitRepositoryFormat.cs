using System.Globalization;
using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Files;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Git.Objects;

/// <summary>
/// Tells whether eza 0.23.5 opens a repository, as measured: its git directory holds a <c>HEAD</c> file and its common directory
/// <c>objects</c> and <c>refs</c>, every configuration file can be parsed, <c>core.repositoryformatversion</c> is 0 or 1, and
/// version 1 names no extension eza does not know, such as SHA-256 objects or the reftable format.
/// </summary>
public static class GitRepositoryFormat
{
    private static readonly HashSet<string> KnownExtensions = ["noop", "preciousobjects", "objectformat", "worktreeconfig", "relativeworktrees"];

    /// <summary>Returns whether eza opens the repository.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="userFiles">The configuration outside it, which must be readable too.</param>
    /// <returns><see langword="true"/> when it does; a bare repository counts.</returns>
    public static bool CanBeOpened(GitRepositoryLocation location, GitUserFiles userFiles)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(userFiles);
        if (!IsGitDirectory(location.GitDirectory, location.CommonDirectory))
        {
            return false;
        }

        try
        {
            GitConfiguration.ReadFor(location, userFiles.HomeDirectory, userFiles.ConfigurationFiles);
            GitConfiguration configuration = ReadOwnConfiguration(location, userFiles.HomeDirectory);
            _ = configuration.IsOn("core", "bare", defaultValue: false);
            return IsKnownFormat(configuration);
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return false;
        }
    }

    /// <summary>Returns whether a repository that can be opened says it has no working tree, by <c>core.bare</c>.</summary>
    /// <param name="location">The repository.</param>
    /// <returns><see langword="true"/> when eza shows no status for it.</returns>
    public static bool IsBare(GitRepositoryLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return ReadOwnConfiguration(location, home: null).IsOn("core", "bare", defaultValue: false);
    }

    /// <summary>Returns whether a directory is a git directory: a <c>.git</c> folder or a bare repository.</summary>
    /// <param name="gitDirectory">The directory that must hold <c>HEAD</c>.</param>
    /// <param name="commonDirectory">The directory that must hold <c>objects</c> and <c>refs</c>.</param>
    /// <returns><see langword="true"/> when it holds all three.</returns>
    public static bool IsGitDirectory(string gitDirectory, string commonDirectory) =>
        SystemRegularFile.Exists(Path.Join(gitDirectory, "HEAD"))
        && Directory.Exists(Path.Join(commonDirectory, "objects"))
        && Directory.Exists(Path.Join(commonDirectory, "refs"));

    private static GitConfiguration ReadOwnConfiguration(GitRepositoryLocation location, string? home) =>
        GitConfiguration.ReadFor(location, home, [Path.Join(location.CommonDirectory, "config")]);

    private static bool IsKnownFormat(GitConfiguration configuration)
    {
        string version = configuration.Find("core", string.Empty, "repositoryformatversion")?.Value ?? "0";
        return int.TryParse(version, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number)
            && (number == 0 || (number == 1 && HasOnlyKnownExtensions(configuration)));
    }

    private static bool HasOnlyKnownExtensions(GitConfiguration configuration) =>
        configuration.NamesIn("extensions").All(KnownExtensions.Contains)
        && (configuration.Find("extensions", string.Empty, "objectformat") is not { } format || format.Value == "sha1");
}
