namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>What <see cref="WindowsArgumentExpander"/> asks of the file system while it matches a wildcard argument. No member throws for a path that cannot be read.</summary>
public interface IArgumentFileSystem
{
    /// <summary>Python's <c>os.path.lexists</c>: whether <paramref name="path"/> names a file, a directory or a link, even one whose target is missing.</summary>
    /// <param name="path">The path, in Windows form.</param>
    /// <returns>Whether it exists.</returns>
    bool Exists(string path);

    /// <summary>Python's <c>os.path.isdir</c>: whether <paramref name="path"/> names a directory.</summary>
    /// <param name="path">The path, in Windows form.</param>
    /// <returns>Whether it is a directory.</returns>
    bool IsDirectory(string path);

    /// <summary>Python's <c>os.scandir</c> as <c>glob</c> uses it: the names in <paramref name="directory"/>, in the order the file system gives them.</summary>
    /// <param name="directory">The directory, in Windows form.</param>
    /// <returns>The names, without <c>.</c> and <c>..</c>; none when it is not a directory or cannot be read.</returns>
    IReadOnlyList<string> ListNames(string directory);
}
