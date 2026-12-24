using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Asks Windows itself why a path cannot be read. .NET asks in another way than eza 0.23.5, whose
/// error numbers are those of opening the path as typed and reading the facts of what was opened: 1 for the device <c>nul</c>, where
/// .NET gets 87 (measured).
/// </summary>
internal static class WindowsPathRefusal
{
    private const uint ShareReadWriteDelete = 7;
    private const uint OpenExisting = 3;
    private const uint OpenDirectoriesAndLinksThemselves = 0x02200000;

    /// <summary>The bytes of a <c>BY_HANDLE_FILE_INFORMATION</c>.</summary>
    private const int FileInformationLength = 52;

    /// <summary>Returns the error number Windows gives for a path. Nothing is read or changed.</summary>
    /// <param name="path">The path, as typed.</param>
    /// <param name="otherwise">The number to return when Windows opens the path and tells its facts.</param>
    /// <returns>The error number.</returns>
    public static int ErrorOf(string path, int otherwise)
    {
        using SafeFileHandle handle = CreateFile(path, 0, ShareReadWriteDelete, 0, OpenExisting, OpenDirectoriesAndLinksThemselves, 0);
        bool isTold = !handle.IsInvalid && GetFileInformationByHandle(handle, new byte[FileInformationLength]);
        return isTold ? otherwise : Marshal.GetLastPInvokeError();
    }

    [DllImport("kernel32", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, [Out] byte[] information);
}
