namespace Snip.Bat;

/// <summary>The disk reads bat makes for its FILE arguments, as a seam for tests.</summary>
internal interface IBatFiles
{
    /// <summary>Reads a whole file as bat opens it.</summary>
    /// <param name="path">The path as given on the command line.</param>
    /// <returns>The file's bytes, or bat's error text when it cannot be read.</returns>
    BatFileContents Read(string path);

    /// <summary>Reads a file's size, as bat reads it for the <c>Size:</c> header.</summary>
    /// <param name="path">The path as given on the command line.</param>
    /// <returns>The size in bytes, or <see langword="null"/> when there is no file.</returns>
    long? Size(string path);

    /// <summary>Whether a path names a file or a directory.</summary>
    /// <param name="path">The path as given on the command line.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool Exists(string path);
}
