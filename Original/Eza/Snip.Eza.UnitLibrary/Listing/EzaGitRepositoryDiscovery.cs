using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Listing;

/// <summary>
/// Finds the repositories eza 0.23.5 opens, as measured: a folder's <c>.git</c> must name a git directory that
/// <see cref="GitRepositoryFormat.CanBeOpened"/>. Looking upwards, a <c>.git</c> folder that is not a git directory is passed over, but a
/// <c>.git</c> file that does not name one, or a git directory that cannot be opened, ends the search with no repository.
/// </summary>
internal static class EzaGitRepositoryDiscovery
{
    private const string GitName = ".git";

    private static readonly EnumerationOptions EveryDirectory = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = true };

    /// <summary>Finds the repository whose working tree holds a path.</summary>
    /// <param name="fullPath">The full path of a file or directory.</param>
    /// <param name="userFiles">The configuration outside the repository.</param>
    /// <returns>The repository, or <see langword="null"/> when the path is in none, in one that cannot be opened or in a bare one.</returns>
    public static GitRepositoryLocation? Find(string fullPath, GitUserFiles userFiles)
    {
        for (string? directory = fullPath; directory is not null; directory = Path.GetDirectoryName(directory))
        {
            if (GitDirectoryOf(directory) is { } location)
            {
                return HasStatus(location, userFiles) ? location : null;
            }

            string dotGit = Path.Join(directory, GitName);
            if (Path.Exists(dotGit) && !Directory.Exists(dotGit))
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns whether eza shows the <c>--git-repos</c> column for a FILE argument, which then every listing of the run has:
    /// the argument is the top of a working tree, or a directory directly in it is that or a git directory (a bare repository
    /// or a <c>.git</c> folder). Neither a folder further down nor one inside a working tree counts.
    /// </summary>
    /// <param name="path">The argument.</param>
    /// <param name="userFiles">The configuration outside the repository.</param>
    /// <returns><see langword="true"/> when the argument gives the run the column.</returns>
    public static bool IsOrHoldsRepository(string path, GitUserFiles userFiles) =>
        Directory.Exists(path)
        && (CanBeOpened(GitRepositoryLocator.At(Path.GetFullPath(path)), userFiles)
            || Directory.EnumerateDirectories(Path.GetFullPath(path), "*", EveryDirectory)
                .Any(child => CanBeOpened(GitRepositoryLocator.At(child), userFiles) || CanBeOpened(GitRepositoryLocator.AsGitDirectory(child), userFiles)));

    private static GitRepositoryLocation? GitDirectoryOf(string directory) =>
        GitRepositoryLocator.At(directory) is { } location && GitRepositoryFormat.IsGitDirectory(location.GitDirectory, location.CommonDirectory) ? location : null;

    private static bool HasStatus(GitRepositoryLocation location, GitUserFiles userFiles) =>
        GitRepositoryFormat.CanBeOpened(location, userFiles) && !GitRepositoryFormat.IsBare(location);

    private static bool CanBeOpened(GitRepositoryLocation? location, GitUserFiles userFiles) =>
        location is not null && GitRepositoryFormat.CanBeOpened(location, userFiles);
}
