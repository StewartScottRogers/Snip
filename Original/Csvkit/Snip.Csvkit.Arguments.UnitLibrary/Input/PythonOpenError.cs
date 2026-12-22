using System.Runtime.InteropServices;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// The <c>OSError</c> CPython 3.14.11's <c>open(path)</c> raises where .NET throws an exception of its own
/// (ADR-0184). CPython names the exception by its <c>errno</c> (<c>Objects/exceptions.c</c> lines 4505-4530) and
/// words it <c>[Errno N] text: 'path'</c>. On Windows <c>Modules/_io/fileio.c</c> opens with the C runtime's
/// <c>_wopen</c>: its <c>errno</c> was measured for the errors a local file name gives (2, 3, 5, 32, 53, 123, 206
/// and 267), and is read from <c>PC/errmap.h</c> for the others.
/// </summary>
public static class PythonOpenError
{
    private const int NotFound = 2;
    private const int TooManyOpenFiles = 24;
    private const int AccessDenied = 13;
    private const int InvalidArgument = 22;

    /// <summary>ERROR_FILE_NOT_FOUND, _PATH_NOT_FOUND, _INVALID_DRIVE, _NO_MORE_FILES, _BAD_NETPATH, _BAD_NET_NAME, _BAD_PATHNAME and _FILENAME_EXCED_RANGE: <c>ENOENT</c>.</summary>
    private static readonly int[] NotFoundWindowsErrors = [2, 3, 15, 18, 53, 67, 161, 206];

    /// <summary>The codes <c>PC/errmap.h</c> gives <c>EACCES</c>, among them ERROR_SHARING_VIOLATION (32) and ERROR_LOCK_VIOLATION (33).</summary>
    private static readonly int[] AccessDeniedWindowsErrors = [16, .. Enumerable.Range(19, 18), 65, 82, 83, 108, 132, 158, 167];

    /// <summary>Returns the exception Python raises for a file .NET could not open for reading.</summary>
    /// <param name="error">The <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> .NET threw.</param>
    /// <param name="path">The path as given.</param>
    /// <returns>The exception, its message ending in the path's <c>repr</c>.</returns>
    public static PythonException From(Exception error, string path) =>
        From(error, path, NameTooLongErrno(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS()));

    /// <summary>As <see cref="From(Exception, string)"/>, on a platform that gives a too long name <paramref name="nameTooLongErrno"/>.</summary>
    /// <param name="error">The exception .NET threw.</param>
    /// <param name="path">The path as given.</param>
    /// <param name="nameTooLongErrno">The platform's <c>errno</c> for a name that is too long.</param>
    /// <returns>The exception.</returns>
    /// <remarks>.NET's <see cref="Exception.HResult"/> for an <see cref="IOException"/> is the plain <c>errno</c> off Windows, and wraps the Windows error code in its low 16 bits there.</remarks>
    internal static PythonException From(Exception error, string path, int nameTooLongErrno)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(path);
        return error switch
        {
            UnauthorizedAccessException => ForDeniedAccess(error, path),
            PathTooLongException when nameTooLongErrno != NotFound => Create("OSError", nameTooLongErrno, "File name too long", path),
            _ => ForHResult(error.HResult, path),
        };
    }

    /// <summary>The <c>errno</c> of opening a too long name: <c>ENOENT</c> on Windows, <c>ENAMETOOLONG</c> elsewhere, which macOS numbers differently from Linux.</summary>
    /// <param name="isWindows">Whether the platform is Windows.</param>
    /// <param name="isMacOS">Whether the platform is macOS.</param>
    /// <returns>The <c>errno</c>.</returns>
    internal static int NameTooLongErrno(bool isWindows, bool isMacOS) => (isWindows, isMacOS) switch
    {
        (true, _) => NotFound,
        (_, true) => 63,
        _ => 36,
    };

    private static PythonException ForDeniedAccess(Exception error, string path)
    {
        if (Directory.Exists(path))
        {
            return Create("IsADirectoryError", 21, "Is a directory", path);
        }

        // Off Windows .NET keeps the errno in the inner exception; EPERM is what macOS gives a protected folder.
        return error.InnerException?.HResult == 1
            ? Create("PermissionError", 1, "Operation not permitted", path)
            : ForErrno(AccessDenied, path);
    }

    private static PythonException ForHResult(int hresult, string path) => hresult > 0
        ? Create("OSError", hresult, Marshal.GetPInvokeErrorMessage(hresult), path)
        : ForErrno(ErrnoOfWindowsError(hresult & 0xFFFF), path);

    private static int ErrnoOfWindowsError(int code)
    {
        if (NotFoundWindowsErrors.Contains(code))
        {
            return NotFound;
        }

        if (AccessDeniedWindowsErrors.Contains(code))
        {
            return AccessDenied;
        }

        return code == 4 ? TooManyOpenFiles : InvalidArgument;
    }

    private static PythonException ForErrno(int errno, string path) => errno switch
    {
        NotFound => Create("FileNotFoundError", errno, "No such file or directory", path),
        AccessDenied => Create("PermissionError", errno, "Permission denied", path),
        TooManyOpenFiles => Create("OSError", errno, "Too many open files", path),
        _ => Create("OSError", errno, "Invalid argument", path),
    };

    private static PythonException Create(string typeName, int errno, string text, string path) =>
        new(typeName, $"[Errno {errno}] {text}: {PythonStrings.Repr(path)}");
}
