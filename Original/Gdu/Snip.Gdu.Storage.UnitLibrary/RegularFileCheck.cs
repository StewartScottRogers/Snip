using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage;

/// <summary>Tells a regular file from a pipe, a socket or a device without opening it (ADR-0366).</summary>
public static class RegularFileCheck
{
    /// <summary>Whether a path names Windows' <c>NUL</c>, which <c>System.IO</c> says is not there.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="isWindows">Whether the machine runs Windows.</param>
    /// <returns><see langword="true"/> for the device, in any directory.</returns>
    public static bool IsNulDevice(string path, bool isWindows) =>
        // Path.GetFileName takes all of \\.\NUL for a root, and gives no name.
        isWindows && path.AsSpan(path.AsSpan().LastIndexOfAny('\\', '/') + 1).Equals("NUL", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether an entry is a regular file. Without <c>lstat</c> (musl, an unknown processor) <c>System.IO</c> calls a pipe, a socket and a
    /// device a regular file of no bytes, so there an empty file is none either.
    /// </summary>
    /// <param name="entry">What is at a path, no link followed.</param>
    /// <param name="isWindows">Whether the machine runs Windows.</param>
    /// <returns><see langword="true"/> for a regular file.</returns>
    public static bool IsRegularFile(ScanEntry entry, bool isWindows) =>
        entry is { Kind: ScanEntryKind.RegularFile, IsPipeSocketOrDevice: false } && (isWindows || entry.Inode is not null || entry.ApparentSize > 0);
}
