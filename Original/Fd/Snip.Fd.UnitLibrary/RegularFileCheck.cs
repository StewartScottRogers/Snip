using System.Diagnostics.CodeAnalysis;
using Snip.Fd.Output;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// Tells a regular file from a named pipe, a socket or a device, whose reader could wait for ever or never come to an end.
/// <see cref="File.Exists(string)"/> answers yes for all of them.
/// </summary>
internal static class RegularFileCheck
{
    /// <summary>Whether <paramref name="path"/> leads to a regular file once links are followed. Nothing is read from it.</summary>
    /// <param name="path">A full path.</param>
    /// <returns><see langword="true"/> for a regular file; <see langword="false"/> for anything else, or for nothing.</returns>
    public static bool LeadsToRegularFile(string path) => IsDiskFile(path);

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static bool IsDiskFile(string path) => OperatingSystem.IsWindows()
        ? File.Exists(path) && IsWindowsDiskFile(path)
        : UnixFdPathStatus.OfTarget(path)?.Kind == FdFileKind.File;

    // Windows has a volume and file index to give for a file on a disk only.
    private static bool IsWindowsDiskFile(string path)
    {
        try
        {
            _ = new DiskWalkFileSystem().Follow(Path.GetFullPath(path));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
