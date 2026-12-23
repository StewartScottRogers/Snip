using Snip.Eza.Git.Objects;

namespace Snip.Eza.Listing;

/// <summary>
/// Finds the repositories eza 0.23.5 opens, as measured: a folder's <c>.git</c> must name a git directory holding <c>HEAD</c>,
/// <c>objects</c> and <c>refs</c>. Looking upwards, a <c>.git</c> folder that is not one is passed over, but a <c>.git</c> file
/// that does not name one ends the search with no repository.
/// </summary>
internal static class EzaGitRepositoryDiscovery
{
    private const string GitName = ".git";

    private static readonly EnumerationOptions EveryDirectory = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = true };

    /// <summary>Finds the repository whose working tree holds a path.</summary>
    /// <param name="fullPath">The full path of a file or directory.</param>
    /// <returns>The repository, or <see langword="null"/> when the path is in none.</returns>
    public static GitRepositoryLocation? Find(string fullPath)
    {
        for (string? directory = fullPath; directory is not null; directory = Path.GetDirectoryName(directory))
        {
            if (RepositoryAt(directory) is { } repository)
            {
                return repository;
            }

            if (File.Exists(Path.Join(directory, GitName)))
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
    /// <returns><see langword="true"/> when the argument gives the run the column.</returns>
    public static bool IsOrHoldsRepository(string path) =>
        Directory.Exists(path)
        && (RepositoryAt(path) is not null
            || Directory.EnumerateDirectories(path, "*", EveryDirectory).Any(child => RepositoryAt(child) is not null || IsGitDirectory(child, child)));

    private static GitRepositoryLocation? RepositoryAt(string directory) =>
        Path.Exists(Path.Join(directory, GitName))
        && GitRepositoryLocator.Find(directory) is { } location
        && location.WorkTreeDirectory == Path.GetFullPath(directory)
        && IsGitDirectory(location.GitDirectory, location.CommonDirectory)
            ? location
            : null;

    private static bool IsGitDirectory(string gitDirectory, string commonDirectory) =>
        File.Exists(Path.Join(gitDirectory, "HEAD"))
        && Directory.Exists(Path.Join(commonDirectory, "objects"))
        && Directory.Exists(Path.Join(commonDirectory, "refs"));
}
