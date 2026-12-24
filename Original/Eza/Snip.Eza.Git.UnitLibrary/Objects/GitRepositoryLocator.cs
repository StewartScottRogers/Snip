using Snip.Eza.Git.Files;

namespace Snip.Eza.Git.Objects;

/// <summary>
/// Finds the repository a directory belongs to, walking up to the nearest .git folder or "gitdir:" file. A .git that cannot be
/// read as either, such as a pipe or a file naming a network share, is passed over.
/// </summary>
public static class GitRepositoryLocator
{
    private const string GitDirectoryPrefix = "gitdir:";
    private const string CommonDirectoryFile = "commondir";

    /// <summary>Returns the repository holding <paramref name="startDirectory"/>, or <see langword="null"/> when no directory from it up to the root has a .git.</summary>
    /// <param name="startDirectory">The directory to start from.</param>
    /// <returns>The repository's location, or <see langword="null"/>.</returns>
    public static GitRepositoryLocation? Find(string startDirectory)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);
        for (DirectoryInfo? directory = new(Path.GetFullPath(startDirectory)); directory is not null; directory = directory.Parent)
        {
            if (At(directory.FullName) is { } location)
            {
                return location;
            }
        }

        return null;
    }

    /// <summary>Returns the repository whose working tree has <paramref name="directory"/> as its top, by the .git folder or file in it.</summary>
    /// <param name="directory">The full path of the directory.</param>
    /// <returns>The repository's location, or <see langword="null"/>.</returns>
    public static GitRepositoryLocation? At(string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        try
        {
            return ReadGitDirectory(directory) is string gitDirectory
                ? new GitRepositoryLocation(directory, gitDirectory, ReadCommonDirectory(gitDirectory))
                : null;
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }
    }

    /// <summary>Returns a directory as a git directory itself: a bare repository or a .git folder.</summary>
    /// <param name="gitDirectory">The full path of the directory.</param>
    /// <returns>The location, with no working tree of its own, or <see langword="null"/> when its commondir cannot be read.</returns>
    public static GitRepositoryLocation? AsGitDirectory(string gitDirectory)
    {
        ArgumentNullException.ThrowIfNull(gitDirectory);
        try
        {
            return new GitRepositoryLocation(gitDirectory, gitDirectory, ReadCommonDirectory(gitDirectory));
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }
    }

    private static string? ReadGitDirectory(string workTree)
    {
        string dotGit = Path.Combine(workTree, ".git");
        if (Directory.Exists(dotGit))
        {
            return dotGit;
        }

        string? text = GitFileReader.ReadSmallText(dotGit)?.Trim();
        return text is not null && text.StartsWith(GitDirectoryPrefix, StringComparison.Ordinal)
            ? GitPathInRepository.Resolve(workTree, text[GitDirectoryPrefix.Length..].Trim())
            : null;
    }

    // Measured: "." is no common directory to eza, though the path is good. One that leads nowhere gives the file itself, which holds no objects, so the repository cannot be opened.
    private static string ReadCommonDirectory(string gitDirectory)
    {
        string commonFile = Path.Combine(gitDirectory, CommonDirectoryFile);
        if (GitFileReader.ReadSmallText(commonFile)?.Trim() is not string text)
        {
            return gitDirectory;
        }

        return text == "." ? commonFile : GitPathInRepository.Resolve(gitDirectory, text) ?? commonFile;
    }
}
