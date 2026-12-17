namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// The file-system reads that finding and reading a Git repository needs, as a seam for tests.
/// </summary>
public interface IGitRepositoryFiles
{
    /// <summary>Returns whether a file exists at the path.</summary>
    /// <param name="path">The full path.</param>
    /// <returns><see langword="true"/> when a file is there.</returns>
    bool FileExists(string path);

    /// <summary>Returns whether a directory exists at the path.</summary>
    /// <param name="path">The full path.</param>
    /// <returns><see langword="true"/> when a directory is there.</returns>
    bool DirectoryExists(string path);

    /// <summary>Reads a whole file.</summary>
    /// <param name="path">The full path.</param>
    /// <returns>The file's bytes.</returns>
    /// <exception cref="IOException">The file cannot be read.</exception>
    byte[] ReadAllBytes(string path);

    /// <summary>Lists the files directly in a directory whose names end with an extension.</summary>
    /// <param name="directory">The full path of the directory.</param>
    /// <param name="extension">The extension, with its dot (<c>.idx</c>).</param>
    /// <returns>The files' full paths, empty when the directory does not exist.</returns>
    IReadOnlyList<string> FilesWithExtension(string directory, string extension);
}
