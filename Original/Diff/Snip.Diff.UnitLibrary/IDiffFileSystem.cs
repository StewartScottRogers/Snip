namespace Snip.Diff;

/// <summary>The disk as <c>snip diff</c> sees it: read only.</summary>
internal interface IDiffFileSystem
{
    /// <summary>Tells whether a path names a directory.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for a directory, or a link to one.</returns>
    bool IsDirectory(string path);

    /// <summary>Tells whether a path names anything, without reading it.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool Exists(string path);

    /// <summary>Opens a file to read it.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Its contents and the time they were last written.</returns>
    (Stream Content, DateTime ModifiedUtc) Open(string path);
}
