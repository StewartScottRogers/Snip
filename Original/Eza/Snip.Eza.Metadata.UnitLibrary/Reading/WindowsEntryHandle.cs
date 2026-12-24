using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Eza.Metadata.Reading;

/// <summary>Opens what is at a Windows path to read its facts only, so that nothing is read, locked or changed.</summary>
internal static class WindowsEntryHandle
{
    private const uint ShareReadWriteDelete = 7;
    private const uint OpenExisting = 3;
    private const uint OpenDirectories = 0x02000000;
    private const uint OpenLinksThemselves = 0x00200000;

    /// <summary>The bytes of a <c>BY_HANDLE_FILE_INFORMATION</c>.</summary>
    private const int FileInformationLength = 52;

    /// <summary>Opens an entry; a link is opened itself, not what it leads to.</summary>
    /// <param name="path">The path, as Windows is to be asked for it.</param>
    /// <returns>The handle, invalid when Windows refuses the path.</returns>
    public static SafeFileHandle OpenItself(string path) =>
        CreateFile(path, 0, ShareReadWriteDelete, 0, OpenExisting, OpenDirectories | OpenLinksThemselves, 0);

    /// <summary>Opens what a path finally leads to, through any chain of links.</summary>
    /// <param name="path">The path, as Windows is to be asked for it.</param>
    /// <returns>The handle, invalid when Windows refuses the path or a link leads nowhere.</returns>
    public static SafeFileHandle OpenTarget(string path) =>
        CreateFile(path, 0, ShareReadWriteDelete, 0, OpenExisting, OpenDirectories, 0);

    /// <summary>Reads the facts of what was opened.</summary>
    /// <param name="handle">The handle, valid or not.</param>
    /// <returns>The bytes of a <c>BY_HANDLE_FILE_INFORMATION</c>, or <see langword="null"/> when there is no handle or it tells none, as a device's.</returns>
    public static byte[]? InformationOf(SafeFileHandle handle)
    {
        byte[] information = new byte[FileInformationLength];
        return !handle.IsInvalid && GetFileInformationByHandle(handle, information) ? information : null;
    }

    [DllImport("kernel32", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, [Out] byte[] information);
}
