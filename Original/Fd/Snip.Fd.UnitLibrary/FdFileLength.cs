namespace Snip.Fd;

/// <summary>Reads the length fd compares with <c>-S</c>.</summary>
internal static class FdFileLength
{
    private const string ExtendedPrefix = @"\\?\";

    /// <summary>
    /// Reads the length of a regular file, or of a link that leads to one, whose own length it is: on Windows 0, elsewhere the
    /// length of the path the link holds. A sparse or compressed file's is its full length.
    /// </summary>
    /// <param name="path">The entry's full path; no directory's.</param>
    /// <returns>The length in bytes, or null for a pipe, a socket, a device, a link to anything but a file, or what cannot be read.</returns>
    public static long? Read(string path)
    {
        try
        {
            return RegularFileCheck.LeadsToRegularFile(path) ? new FileInfo(ExactPath(path, OperatingSystem.IsWindows())).Length : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The path that opens a file whose name ends in a dot or a space on Windows, which otherwise drops them. As in fd, only the
    /// length is read by the exact name: whether it is a file is asked of the name without them, so <c>a.</c> with no
    /// <c>a</c> beside it has no length (measured).
    /// </summary>
    /// <param name="path">A full path.</param>
    /// <param name="isWindows">Whether the path is one of Windows.</param>
    /// <returns>The path to open.</returns>
    internal static string ExactPath(string path, bool isWindows)
    {
        if (!isWindows || !(path.EndsWith('.') || path.EndsWith(' ')) || path.StartsWith(ExtendedPrefix, StringComparison.Ordinal))
        {
            return path;
        }

        // Only the name keeps its end: Windows drops the dot of a folder's name, and so does fd.
        int name = path.LastIndexOf('\\') + 1;
        string folder = Path.GetFullPath(path[..name]);
        return (folder.StartsWith(@"\\", StringComparison.Ordinal) ? string.Concat(ExtendedPrefix, @"UNC\", folder.AsSpan(2)) : ExtendedPrefix + folder) + path[name..];
    }
}
