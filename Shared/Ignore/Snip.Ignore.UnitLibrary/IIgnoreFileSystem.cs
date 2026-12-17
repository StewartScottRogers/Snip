namespace Snip.Ignore;

/// <summary>The file-system questions ignore rules ask. Any number of threads may call it at once.</summary>
public interface IIgnoreFileSystem
{
    /// <summary>Whether a file or directory exists at <paramref name="path"/>.</summary>
    /// <param name="path">A full path.</param>
    bool Exists(string path);

    /// <summary>Reads the whole file at <paramref name="path"/>, or returns null when no file is there.</summary>
    /// <param name="path">A full path.</param>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">Reading the file is not allowed.</exception>
    byte[]? ReadFile(string path);
}
