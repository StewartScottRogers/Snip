using Snip.Walk;

namespace Snip.Fd;

/// <summary>Reads the length fd compares with <c>-S</c>.</summary>
internal static class FdFileLength
{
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
            return RegularFileCheck.LeadsToRegularFile(path) ? new FileInfo(ListedPath.OfEntry(path)).Length : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
