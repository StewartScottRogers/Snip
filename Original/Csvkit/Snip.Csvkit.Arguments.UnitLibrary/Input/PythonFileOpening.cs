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

    // ENOENT and EISDIR, on Linux and macOS alike.
    private const int NoSuchFile = 2;
    private const int IsADirectory = 21;

    /// <summary>
    /// Opens the file at <paramref name="path"/> for reading. On Windows others may read and write it meanwhile but not delete or
    /// rename it, as with the C runtime's <c>_wopen</c>; on Linux and macOS no lock is taken or looked at, and the system itself
    /// follows each <c>..</c> of the path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The open file, which cannot be written through.</returns>
    /// <exception cref="IOException">The file cannot be opened: it is missing, off Windows access is denied or, on Windows, its holder does not share it.</exception>
    /// <exception cref="UnauthorizedAccessException">The path is a directory or, on Windows, access is denied.</exception>
    public static Stream OpenForReading(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return OpenWithoutLock(path) ?? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    }

    /// <summary>
    /// Opens the file through the .NET runtime's own <c>open</c> wrapper (ADR-0014), because every <see cref="FileShare"/> value
    /// makes .NET take a lock off Windows. .NET is asked nothing about the path, not even why it cannot be opened: it takes
    /// <c>x/..</c> out of the text first, and would open or describe another file where <c>x</c> is a link, a file or missing.
    /// </summary>
    /// <returns>The open file, or <see langword="null"/> on Windows and for a path holding NUL, which .NET refuses.</returns>
    /// <exception cref="FileNotFoundException">There is no such file.</exception>
    /// <exception cref="IOException">The file cannot be opened for another reason; <see cref="Exception.HResult"/> is the <c>errno</c>.</exception>
    /// <exception cref="UnauthorizedAccessException">The path is a directory; the inner exception has the <c>errno</c>.</exception>
    [ExcludeFromCodeCoverage(Justification = "Does its work only on Linux and macOS, where tests cover it; coverage is measured on Windows only.")]
    private static FileStream? OpenWithoutLock(string path)
    {
        // A NUL would end the path early in the native call and open another file.
        if (OperatingSystem.IsWindows() || path.Contains('\0'))
        {
            return null;
        }

        SafeFileHandle handle = Open(path, ReadOnly | CloseOnExec, 0);

        // Read first: disposing may replace the saved error.
        int error = handle.IsInvalid ? Marshal.GetLastPInvokeError() : IsDirectory(path) ? IsADirectory : 0;
        if (error == 0)
        {
            return new FileStream(handle, FileAccess.Read);
        }

        handle.Dispose();
        throw Failure(error, path);
    }

    /// <summary>Whether a path that opened is a directory: the system opens one for reading too, and nothing else with a separator after its name.</summary>
    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS, where tests cover it; coverage is measured on Windows only.")]
    private static bool IsDirectory(string path)
    {
        using SafeFileHandle directory = Open(path + "/", ReadOnly | CloseOnExec, 0);
        return !directory.IsInvalid;
    }

    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS, where tests cover it; coverage is measured on Windows only.")]
    private static Exception Failure(int error, string path)
    {
        string message = $"{Marshal.GetPInvokeErrorMessage(error)}: '{path}'";
        return error switch
        {
            NoSuchFile => new FileNotFoundException(message, path),
            IsADirectory => new UnauthorizedAccessException(message, new IOException(message, error)),
            _ => new IOException(message, error),
        };
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Open", SetLastError = true)]
    private static extern SafeFileHandle Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, int mode);
}
