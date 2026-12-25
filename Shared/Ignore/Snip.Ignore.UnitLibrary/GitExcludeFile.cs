using System.Text;

namespace Snip.Ignore;

/// <summary>Finds the <c>info/exclude</c> file of a repository or of a linked worktree.</summary>
internal static class GitExcludeFile
{
    private const string GitDirectoryKey = "gitdir: ";

    /// <summary>
    /// The path the exclude file would have for the repository at <paramref name="directory"/>, or null when its
    /// <c>.git</c> is a file that does not lead to one. A submodule's does not, because its git directory has no
    /// <c>commondir</c> file.
    /// </summary>
    /// <param name="loader">Reads the files, and knows the working directory.</param>
    /// <param name="directory">The full path of the directory holding <c>.git</c>.</param>
    public static string? Locate(IgnoreFileLoader loader, string directory)
    {
        string dotGit = Path.Join(directory, ".git");
        if (loader.ReadOrNull(dotGit) is not byte[] pointer)
        {
            return ExcludeIn(dotGit);
        }

        string line = FirstLine(pointer);
        if (!line.StartsWith(GitDirectoryKey, StringComparison.Ordinal))
        {
            return null;
        }

        // Both upstreams open a relative gitdir as it stands, so it is relative to the working directory, not to the .git file.
        string gitDirectory = Path.Combine(loader.WorkingDirectory, line[GitDirectoryKey.Length..]);
        if (loader.ReadOrNull(Path.Join(gitDirectory, "commondir")) is not { Length: > 0 } common)
        {
            return null;
        }

        // Both upstreams start a relative path at the git directory only when it begins with a dot.
        string commonDirectory = FirstLine(common);
        string start = commonDirectory.StartsWith('.') ? gitDirectory : loader.WorkingDirectory;
        return ExcludeIn(Path.Combine(start, commonDirectory));
    }

    private static string ExcludeIn(string gitDirectory) => Path.Join(gitDirectory, "info", "exclude");

    private static string FirstLine(byte[] content)
    {
        int end = content.AsSpan().IndexOf((byte)'\n');
        return Encoding.UTF8.GetString(content, 0, end < 0 ? content.Length : end).TrimEnd('\r');
    }
}
