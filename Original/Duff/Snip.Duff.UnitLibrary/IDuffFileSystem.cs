namespace Snip.Duff;

/// <summary>The file system calls duff 0.5.2's driver makes: <c>lstat</c>, <c>stat</c> and <c>readdir</c>.</summary>
public interface IDuffFileSystem
{
    /// <summary>Reads a path's status, as <c>stat</c> when <paramref name="followLink"/> is set and <c>lstat</c> otherwise.</summary>
    /// <param name="path">The path.</param>
    /// <param name="followLink">Whether a symbolic link is followed to its target.</param>
    /// <returns>The status.</returns>
    /// <exception cref="IOException">The path cannot be read; the message is the system's error text.</exception>
    /// <exception cref="UnauthorizedAccessException">The path cannot be read for lack of permission.</exception>
    DuffPathStatus GetStatus(string path, bool followLink);

    /// <summary>Lists the names in a directory, in the order the system gives them.</summary>
    /// <param name="directory">The directory.</param>
    /// <returns>The names.</returns>
    /// <exception cref="IOException">The directory cannot be opened.</exception>
    /// <exception cref="UnauthorizedAccessException">The directory cannot be opened for lack of permission.</exception>
    IReadOnlyList<string> ListNames(string directory);
}
