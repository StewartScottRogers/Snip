using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>Reads directories for eza's <c>--tree</c> and <c>--recurse</c> walks.</summary>
public interface IEzaDirectorySource
{
    /// <summary>Returns the entries of a directory, without <c>.</c> and <c>..</c>, in the order that entries which sort alike keep.</summary>
    /// <param name="directoryPath">The directory's path, as the walk built it.</param>
    /// <returns>The directory's entries.</returns>
    /// <exception cref="IOException">The directory cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the directory.</exception>
    IReadOnlyList<EzaEntry> ReadEntries(string directoryPath);

    /// <summary>
    /// Returns the directory's identity: its full path with every symbolic link resolved, so two paths that reach
    /// one directory give the same identity.
    /// </summary>
    /// <param name="directoryPath">The directory's path, as the walk built it.</param>
    /// <returns>The directory's identity.</returns>
    string IdentityOf(string directoryPath);
}
