using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// Opens a file for reading with the sharing CPython's <c>open(path)</c> has (ADR-0308), so a file that another process is still
/// writing can be read. <see cref="File.OpenRead"/> shares only reading on Windows, and takes an advisory lock elsewhere.
/// </summary>
public static class PythonFileOpening
{
    // Flag numbers of the runtime's own wrapper, which are the same on every platform.
    private const int ReadOnly = 0x0000;
    private const int CloseOnExec = 0x0010;

    // ENOENT, on Linux and macOS alike.
    private const int NoSuchFile = 2;

    /// <summary>
    /// Opens the file at <paramref name="path"/> for reading. On Windows others may read and write it meanwhile but not delete or
    /// rename it, as with the C runtime's <c>_wopen</c>; on Linux and macOS no lock is taken or looked at.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The open file, which cannot be written through.</returns>
    /// <exception cref="IOException">The file cannot be opened: it is missing or, on Windows, its holder does not share it.</exception>
    /// <exception cref="UnauthorizedAccessException">Access is denied, or the path is a directory.</exception>
    public static Stream OpenForReading(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return OpenWithoutLock(path) ?? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    }

    /// <summary>
    /// Opens the file through the .NET runtime's own <c>open</c> wrapper (ADR-0014), because every <see cref="FileShare"/> value
    /// makes .NET take a lock off Windows. A missing file is reported here, because .NET drops <c>missing/..</c> from a path and would
    /// open another file; any other failure is left to .NET, whose exception says why.
    /// </summary>
    /// <returns>The open file, or <see langword="null"/> on Windows, for a directory and for a path that exists and cannot be opened.</returns>
    /// <exception cref="FileNotFoundException">There is no such file.</exception>
    [ExcludeFromCodeCoverage(Justification = "Does its work only on Linux and macOS, where tests cover it; coverage is measured on Windows only.")]
    private static FileStream? OpenWithoutLock(string path)
    {
        // A NUL would end the path early in the native call and open another file.
        if (OperatingSystem.IsWindows() || path.Contains('\0') || Directory.Exists(path))
        {
            return null;
        }

        SafeFileHandle handle = Open(path, ReadOnly | CloseOnExec, 0);
        if (!handle.IsInvalid)
        {
            return new FileStream(handle, FileAccess.Read);
        }

        // Read first: disposing may replace the saved error.
        int error = Marshal.GetLastPInvokeError();
        handle.Dispose();
        return error == NoSuchFile ? throw new FileNotFoundException($"Could not find file '{path}'.", path) : null;
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Open", SetLastError = true)]
    private static extern SafeFileHandle Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, int mode);
}
