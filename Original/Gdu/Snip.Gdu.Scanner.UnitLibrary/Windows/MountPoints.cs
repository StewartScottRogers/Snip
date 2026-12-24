using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Windows;

/// <summary>
/// Tells a Windows mount point - a directory junction or a mounted volume - from a symbolic link by its reparse tag, as
/// Go does (ADR-0219). <c>System.IO</c> gives a <see cref="FileSystemInfo.LinkTarget"/> for both, and not the tag.
/// </summary>
internal static class MountPoints
{
    private const uint MountPointTag = 0xA0000003;
    private const int FindDataLength = 592;
    private const int ReparseTagOffset = 36;
    private const nint InvalidHandle = -1;

    /// <summary>Tells whether an entry is a mount point; off Windows none is.</summary>
    /// <param name="info">The entry.</param>
    public static bool Includes(FileSystemInfo info) =>
        info.Attributes.HasFlag(FileAttributes.Directory | FileAttributes.ReparsePoint) && HasMountPointTagHere(info.FullName);

    /// <summary>The text a link or mount point holds. .NET leaves the <c>\\?\</c> out of a mounted volume's, without which it leads nowhere.</summary>
    /// <param name="info">The entry.</param>
    /// <returns>The text, or <see langword="null"/> when the entry is neither.</returns>
    public static string? LinkTextOf(FileSystemInfo info)
    {
        string? text = info.LinkTarget;
        return text is not null && text.StartsWith("Volume{", StringComparison.Ordinal) && Includes(info) ? @"\\?\" + text : text;
    }

    /// <summary>Tells whether a mount point is at a path; off Windows none is.</summary>
    /// <param name="path">The path, absolute or from the working directory.</param>
    public static bool HasMountPointTagAt(string path) => HasMountPointTagHere(Path.GetFullPath(path));

    /// <summary>Tells whether the entry at a path has the mount point tag, on Windows.</summary>
    /// <param name="fullPath">The entry's absolute path.</param>
    /// <returns><see langword="false"/> also when nothing is there.</returns>
    internal static bool HasMountPointTag(string fullPath)
    {
        // A WIN32_FIND_DATAW, whose dwReserved0 is the tag of a reparse point. It is read from the directory that holds the
        // entry, so an entry this user may not open is told too.
        byte[] found = new byte[FindDataLength];
        nint search = FindFirstFileW(Verbatim(fullPath), found);
        if (search == InvalidHandle)
        {
            return false;
        }

        _ = FindClose(search);
        return BinaryPrimitives.ReadUInt32LittleEndian(found.AsSpan(ReparseTagOffset)) == MountPointTag;
    }

    /// <summary>A path in the <c>\\?\</c> form Windows takes as it is, without a length limit.</summary>
    /// <param name="path">The absolute path.</param>
    internal static string Verbatim(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return path;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;
    }

    [ExcludeFromCodeCoverage(Justification = "Only one of the two answers is given on any one system.")]
    private static bool HasMountPointTagHere(string fullPath) => OperatingSystem.IsWindows() && HasMountPointTag(fullPath);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint FindFirstFileW(string path, [Out] byte[] found);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int FindClose(nint search);
}
