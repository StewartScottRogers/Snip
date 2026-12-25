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

    /// <summary>Whether a path is a symbolic link, broken or not.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    bool IsLink(string path);

    /// <summary>Reads the start of a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="most">The most bytes read.</param>
    /// <returns>The bytes, fewer when the file is shorter, or the error.</returns>
    BatFileContents ReadStart(string path, int most);

    /// <summary>Finds the files of one extension in a directory and those below it.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="extension">The extension, with its dot.</param>
    /// <param name="comparison">How the extension is compared.</param>
    /// <param name="inNameOrder">Whether a folder is read in ordinal order of name, rather than in the order the disk gives.</param>
    /// <returns>The files.</returns>
    BatSourceFiles FindBelow(string directory, string extension, StringComparison comparison, bool inNameOrder);

    /// <summary>Writes a file that does not exist yet; one that cannot be written whole is deleted again.</summary>
    /// <param name="path">The file.</param>
    /// <param name="contents">Its bytes.</param>
    /// <returns>The error, or <see langword="null"/>.</returns>
    string? WriteNew(string path, byte[] contents);

    /// <summary>Gives a file the name of another in the same directory, which it replaces in one step.</summary>
    /// <param name="path">The file.</param>
    /// <param name="replaced">The name it gets.</param>
    /// <returns>The error, or <see langword="null"/>.</returns>
    string? MoveOver(string path, string replaced);
}
