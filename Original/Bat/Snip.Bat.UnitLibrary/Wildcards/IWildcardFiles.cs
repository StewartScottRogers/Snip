namespace Snip.Bat.Wildcards;

/// <summary>What the search for a wildcard's matches asks the disk.</summary>
internal interface IWildcardFiles
{
    /// <summary>Whether something has this path, a link that leads nowhere included.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it exists.</returns>
    bool Exists(string path);

    /// <summary>Whether a path is a directory, or a link that leads to one.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for a directory.</returns>
    bool IsDirectory(string path);

    /// <summary>Lists a directory, hidden entries included.</summary>
    /// <param name="directory">The directory's path.</param>
    /// <returns>Its entries in any order, or <see langword="null"/> when it cannot be listed.</returns>
    IReadOnlyList<WildcardEntry>? List(string directory);
}
