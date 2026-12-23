using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// The Windows calls deleting needs and <c>System.IO</c> lacks, made as Go's <c>os.Root</c> makes them: they act on a link
/// itself, delete a read-only file without changing its attributes, which other hard links share, and tell a mount point.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only calls kernel32, whose fallback needs a file system without POSIX deletes; WindowsDeletionFilesTests run it.")]
internal static class Kernel32Entries
{
    private const uint DeleteAccess = 0x00010000;
    private const uint ShareAll = 0x7;
    private const uint OpenExisting = 3;
    private const uint BackupSemanticsOnTheLinkItself = 0x02000000 | 0x00200000;
    private const int AttributeTagInfo = 9;
    private const int DispositionInfo = 4;
    private const int DispositionInfoEx = 21;
    private const uint DeleteWithPosixSemanticsIgnoringReadOnly = 0x1 | 0x2 | 0x4 | 0x10;
    private const int InvalidFunction = 1;
    private const int NotSupported = 50;
    private const int InvalidParameter = 87;

    /// <summary>Reads an entry's attributes and reparse tag, a link's its own.</summary>
    /// <param name="path">The path in its <c>\\?\</c> form.</param>
    /// <param name="attributes">The attributes.</param>
    /// <param name="reparseTag">The tag; it means nothing unless the attributes name a reparse point.</param>
    /// <returns>The system's error code, 0 for none.</returns>
    public static int ReadAttributes(string path, out FileAttributes attributes, out uint reparseTag)
    {
        using SafeFileHandle entry = Open(path, access: 0);
        AttributesAndTag found = default;
        int error = entry.IsInvalid || GetFileInformationByHandleEx(entry, AttributeTagInfo, out found, 8) == 0 ? Marshal.GetLastPInvokeError() : 0;
        attributes = (FileAttributes)found.Attributes;
        reparseTag = found.ReparseTag;
        return error;
    }

    /// <summary>Deletes a file, a link itself or an empty directory.</summary>
    /// <param name="path">The path in its <c>\\?\</c> form.</param>
    /// <returns>The system's error code, 0 for none.</returns>
    public static int Delete(string path)
    {
        using SafeFileHandle entry = Open(path, DeleteAccess);
        if (entry.IsInvalid)
        {
            return Marshal.GetLastPInvokeError();
        }

        uint flags = DeleteWithPosixSemanticsIgnoringReadOnly;
        int error = SetFileInformationByHandle(entry, DispositionInfoEx, ref flags, 4) == 0 ? Marshal.GetLastPInvokeError() : 0;
        if (error is not (InvalidFunction or NotSupported or InvalidParameter))
        {
            return error;
        }

        uint isDeleted = 1;
        return SetFileInformationByHandle(entry, DispositionInfo, ref isDeleted, 4) == 0 ? Marshal.GetLastPInvokeError() : 0;
    }

    private static SafeFileHandle Open(string path, uint access) =>
        CreateFileW(path, access, ShareAll, 0, OpenExisting, BackupSemanticsOnTheLinkItself, 0);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int GetFileInformationByHandleEx(SafeFileHandle file, int kind, out AttributesAndTag information, uint size);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int SetFileInformationByHandle(SafeFileHandle file, int kind, ref uint information, uint size);

    /// <summary>Windows' <c>FILE_ATTRIBUTE_TAG_INFO</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct AttributesAndTag
    {
        public uint Attributes;
        public uint ReparseTag;
    }
}
