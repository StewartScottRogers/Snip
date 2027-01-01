namespace Snip.Diff;

/// <summary>The disk as <c>snip diff</c> sees it: read only.</summary>
internal interface IDiffFileSystem
{
    /// <summary>Gives the words a symbolic link holds, without following it.</summary>
    /// <param name="path">The path; one that ends in a separator names what a link leads to.</param>
    /// <returns>The target as diff writes it, or <see langword="null"/> when the path is no link.</returns>
    string? LinkTarget(string path);

    /// <summary>Tells whether a path names a directory.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for a directory, or a link to one.</returns>
    bool IsDirectory(string path);

    /// <summary>Tells whether a path names anything, without reading it.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool Exists(string path);

    /// <summary>Finds what a path leads to, without opening a pipe or a device.</summary>
    /// <param name="path">The path.</param>
    /// <returns>What it is.</returns>
    DiffEntry Look(string path);

    /// <summary>Gives the names in a directory, in no particular order.</summary>
    /// <param name="path">The directory.</param>
    /// <returns>The names.</returns>
    IEnumerable<string> List(string path);

    /// <summary>Opens a file to read it.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Its contents and the time they were last written.</returns>
    (Stream Content, DateTime ModifiedUtc) Open(string path);
}
