namespace Snip.Ignore;

/// <summary>The file-system questions ignore rules ask. Any number of threads may call it at once.</summary>
public interface IIgnoreFileSystem
{
    /// <summary>Whether a file or directory exists at <paramref name="path"/>.</summary>
    /// <param name="path">A full path.</param>
    bool Exists(string path);

    /// <summary>
    /// Reads the whole file at <paramref name="path"/>, which was found and not named by the caller, or returns null when no
    /// regular file is there. A named pipe, a socket or a device is passed over, because reading it might never end (ADR-0383).
    /// </summary>
    /// <param name="path">A full path.</param>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">Reading the file is not allowed.</exception>
    byte[]? ReadFile(string path);

    /// <summary>
    /// Reads the whole file at <paramref name="path"/>, which the caller named for this run, or returns null when no file is
    /// there. A named pipe is read until its writers close it, as in <c>--ignore-file &lt;(...)</c>, and waits for one that has
    /// none. Without an implementation of its own it answers as <see cref="ReadFile"/> does.
    /// </summary>
    /// <param name="path">A full path.</param>
    /// <exception cref="IOException">The file cannot be read, or is no regular file and does not end.</exception>
    /// <exception cref="UnauthorizedAccessException">Reading the file is not allowed.</exception>
    byte[]? ReadNamedFile(string path) => ReadFile(path);

    /// <summary>
    /// The real path of a directory, with its links followed and each name in the letter case it has on disk, or null when there is none.
    /// The directories above a search root are those of its real path. Without an implementation of its own it answers with the path itself.
    /// </summary>
    /// <param name="path">A full path.</param>
    string? FindRealPath(string path) => path;
}
