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
    /// <summary>Returns the error number Windows gives for a path. Nothing is read or changed.</summary>
    /// <param name="path">The path, as typed.</param>
    /// <param name="otherwise">The number to return when Windows opens the path and tells its facts.</param>
    /// <returns>The error number.</returns>
    public static int ErrorOf(string path, int otherwise)
    {
        using SafeFileHandle handle = WindowsEntryHandle.OpenItself(path);
        return WindowsEntryHandle.InformationOf(handle) is null ? Marshal.GetLastPInvokeError() : otherwise;
    }
}
