using System.Diagnostics.CodeAnalysis;

namespace Snip.UnixPaths;

/// <summary>
/// The file functions a port needs for a path that may stand for bytes that are not UTF-8: through <see cref="UnixFiles"/> on Linux and
/// macOS, where .NET's own would reach the file named with U+FFFD, and through .NET's own on Windows.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
public static class PathFiles
{
    /// <summary>Makes a path absolute, without asking whether anything is there.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The full path.</returns>
    public static string FullPath(string path) =>
        OperatingSystem.IsWindows() || Path.IsPathRooted(path) || path.Length == 0 ? Path.GetFullPath(path) : Path.GetFullPath(path, UnixFiles.WorkingDirectory());

    /// <summary>Gives the working directory's path.</summary>
    /// <returns>The full path.</returns>
    /// <exception cref="IOException">The working directory was deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not search it.</exception>
    public static string WorkingDirectory() => OperatingSystem.IsWindows() ? Directory.GetCurrentDirectory() : UnixFiles.WorkingDirectory();

    /// <summary>Lists the full or relative paths of a directory's entries.</summary>
    /// <param name="directory">The directory's path.</param>
    /// <returns>Each entry's name joined to <paramref name="directory"/>, in the order the directory gives them.</returns>
    /// <exception cref="IOException">The directory cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the directory.</exception>
    public static string[] EntriesOf(string directory) =>
        OperatingSystem.IsWindows() ? Directory.GetFileSystemEntries(directory) : [.. UnixFiles.NamesIn(directory).Select(entry => Path.Join(directory, entry.Name))];

    /// <summary>Tells whether a directory holds nothing, reading no more than its first entry.</summary>
    /// <param name="directory">The directory's path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    /// <exception cref="IOException">The directory cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the directory.</exception>
    public static bool IsEmptyDirectory(string directory) =>
        OperatingSystem.IsWindows() ? !Directory.EnumerateFileSystemEntries(directory).Any() : UnixFiles.IsEmptyDirectory(directory);

    /// <summary>Reads a whole file.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>Its bytes.</returns>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the file.</exception>
    public static byte[] ReadAllBytes(string path)
    {
        if (OperatingSystem.IsWindows() || !PathBytes.HasByteOutsideUtf8(path))
        {
            return File.ReadAllBytes(path);
        }

        using FileStream file = UnixFiles.OpenFile(path);
        using MemoryStream bytes = new();
        file.CopyTo(bytes);
        return bytes.ToArray();
    }
}
