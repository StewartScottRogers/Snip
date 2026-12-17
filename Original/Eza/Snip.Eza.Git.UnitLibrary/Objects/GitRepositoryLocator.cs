namespace Snip.Eza.Git.Objects;

/// <summary>Finds the repository a directory belongs to, walking up to the nearest .git folder or "gitdir:" file.</summary>
public static class GitRepositoryLocator
{
    private const string GitDirectoryPrefix = "gitdir:";

    /// <summary>Returns the repository holding <paramref name="startDirectory"/>, or <see langword="null"/> when no directory from it up to the root has a .git.</summary>
    /// <param name="startDirectory">The directory to start from.</param>
    /// <returns>The repository's location, or <see langword="null"/>.</returns>
    public static GitRepositoryLocation? Find(string startDirectory)
    {
        ArgumentNullException.ThrowIfNull(startDirectory);
        for (DirectoryInfo? directory = new(Path.GetFullPath(startDirectory)); directory is not null; directory = directory.Parent)
        {
            string? gitDirectory = ReadGitDirectory(directory.FullName);
            if (gitDirectory is not null)
            {
                return new GitRepositoryLocation(directory.FullName, gitDirectory, ReadCommonDirectory(gitDirectory));
            }
        }

        return null;
    }

    private static string? ReadGitDirectory(string workTree)
    {
        string dotGit = Path.Combine(workTree, ".git");
        if (Directory.Exists(dotGit))
        {
            return dotGit;
        }

        if (!File.Exists(dotGit))
        {
            return null;
        }

        string text = File.ReadAllText(dotGit).Trim();
        return text.StartsWith(GitDirectoryPrefix, StringComparison.Ordinal)
            ? Path.GetFullPath(Path.Combine(workTree, text[GitDirectoryPrefix.Length..].Trim()))
            : null;
    }

    private static string ReadCommonDirectory(string gitDirectory)
    {
        string commonFile = Path.Combine(gitDirectory, "commondir");
        return File.Exists(commonFile)
            ? Path.GetFullPath(Path.Combine(gitDirectory, File.ReadAllText(commonFile).Trim()))
            : gitDirectory;
    }
}
