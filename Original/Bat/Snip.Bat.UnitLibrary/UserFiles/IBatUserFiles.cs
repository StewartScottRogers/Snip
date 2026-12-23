namespace Snip.Bat.UserFiles;

/// <summary>bat's own files in the user's profile, the config file and the cache directory, as a seam: tests give a fake or a
/// temporary directory. An error is the operating system's text, as Rust's <c>io::Error</c> prints it.</summary>
internal interface IBatUserFiles
{
    /// <summary>Whether a path names a file or a directory.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool Exists(string path);

    /// <summary>Whether a path names a file.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    bool IsFile(string path);

    /// <summary>Reads a whole file.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its bytes, or the error.</returns>
    BatFileContents Read(string path);

    /// <summary>Lists a directory, not what is below it.</summary>
    /// <param name="path">The directory.</param>
    /// <returns>Its entries, or the error.</returns>
    BatDirectoryContents List(string path);

    /// <summary>Creates a directory and those above it, where they do not exist.</summary>
    /// <param name="path">The directory; empty for the working directory.</param>
    /// <returns>The error, or <see langword="null"/>.</returns>
    string? CreateDirectory(string path);

    /// <summary>Writes a file, replacing what it held.</summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text, written as UTF-8.</param>
    /// <returns>The error, or <see langword="null"/>.</returns>
    string? Write(string path, string text);

    /// <summary>Deletes one file, never a directory. A read-only file is deleted too, and of a symbolic link the link alone.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The error, or <see langword="null"/>.</returns>
    string? DeleteFile(string path);
}
