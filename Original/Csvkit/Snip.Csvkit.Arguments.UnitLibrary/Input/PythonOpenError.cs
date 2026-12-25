using System.Runtime.InteropServices;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// The <c>OSError</c> CPython 3.14.11's <c>open(path)</c> raises where .NET throws an exception of its own
/// (ADR-0184, ADR-0304), or its <c>ValueError</c> for a path holding NUL (ADR-0300). CPython names the exception by its <c>errno</c> (<c>Objects/exceptions.c</c> lines 4505-4530) and
/// words it <c>[Errno N] text: 'path'</c>. On Windows <c>Modules/_io/fileio.c</c> opens with the C runtime's
/// <c>_wopen</c>: its <c>errno</c> was measured for the errors a local file name gives (2, 3, 5, 32, 53, 123, 206
/// and 267), and is read from <c>PC/errmap.h</c> for the others.
/// </summary>
public static class PythonOpenError
{
    private const int NotPermitted = 1;
    private const int NotFound = 2;
    private const int NotADirectory = 20;
    private const int IsADirectory = 21;
    private const int TooManyOpenFiles = 24;
    private const int AccessDenied = 13;
    private const int InvalidArgument = 22;

    /// <summary>ERROR_FILE_NOT_FOUND, _PATH_NOT_FOUND, _INVALID_DRIVE, _NO_MORE_FILES, _BAD_NETPATH, _BAD_NET_NAME, _BAD_PATHNAME and _FILENAME_EXCED_RANGE: <c>ENOENT</c>.</summary>
    private static readonly int[] NotFoundWindowsErrors = [2, 3, 15, 18, 53, 67, 161, 206];

    /// <summary>The codes <c>PC/errmap.h</c> gives <c>EACCES</c>, among them ERROR_SHARING_VIOLATION (32) and ERROR_LOCK_VIOLATION (33).</summary>
    private static readonly int[] AccessDeniedWindowsErrors = [16, .. Enumerable.Range(19, 18), 65, 82, 83, 108, 132, 158, 167];

    /// <summary>The errors with an <c>OSError</c> subclass of their own that <c>open</c> gives off Windows, by their <c>errno</c>, which Linux and macOS share (<c>Objects/exceptions.c</c>).</summary>
    private static readonly Dictionary<int, (string TypeName, string Text)> SystemErrorsWithSubclass = new()
    {
        [NotPermitted] = ("PermissionError", "Operation not permitted"),
        [NotFound] = ("FileNotFoundError", "No such file or directory"),
        [AccessDenied] = ("PermissionError", "Permission denied"),
        [NotADirectory] = ("NotADirectoryError", "Not a directory"),
        [IsADirectory] = ("IsADirectoryError", "Is a directory"),
    };

    /// <summary>Returns the exception Python raises for a file .NET could not open for reading.</summary>
    /// <param name="error">The <see cref="IOException"/>, <see cref="UnauthorizedAccessException"/> or <see cref="ArgumentException"/> .NET threw.</param>
    /// <param name="path">The path as given.</param>
    /// <returns>The exception, its message ending in the path's <c>repr</c> unless the path holds NUL.</returns>
    public static PythonException From(Exception error, string path) =>
        From(error, path, OperatingSystem.IsWindows(), OperatingSystem.IsMacOS());

    /// <summary>Whether .NET throws <paramref name="error"/> for a file that cannot be opened or read, so that <see cref="From(Exception, string)"/> translates it.</summary>
    /// <param name="error">The exception .NET threw.</param>
    /// <returns>Whether it is one of those exceptions.</returns>
    public static bool Translates(Exception error) => error is IOException or UnauthorizedAccessException or ArgumentException;

    /// <summary>Returns the <c>ValueError</c> CPython raises for a path holding NUL, before it asks the system.</summary>
    /// <returns>The exception.</returns>
    public static PythonException ForEmbeddedNull() => ForEmbeddedNull(OperatingSystem.IsWindows());

    /// <summary>As <see cref="ForEmbeddedNull()"/>, on the platform given: <c>Modules/_io/fileio.c</c> converts the path to wide characters on Windows and to bytes elsewhere.</summary>
    /// <param name="isWindows">Whether the platform is Windows.</param>
    /// <returns>The exception.</returns>
    internal static PythonException ForEmbeddedNull(bool isWindows) =>
        new("ValueError", isWindows ? "embedded null character" : "embedded null byte");

    /// <summary>As <see cref="From(Exception, string)"/>, on the platform given.</summary>
    /// <param name="error">The exception .NET threw.</param>
    /// <param name="path">The path as given.</param>
    /// <param name="isWindows">Whether the platform is Windows.</param>
    /// <param name="isMacOS">Whether the platform is macOS, which numbers <c>ENAMETOOLONG</c> differently from Linux.</param>
    /// <returns>The exception.</returns>
    /// <remarks>.NET's <see cref="Exception.HResult"/> for an <see cref="IOException"/> is the plain <c>errno</c> off Windows, and wraps the Windows error code in its low 16 bits there.</remarks>
    internal static PythonException From(Exception error, string path, bool isWindows, bool isMacOS)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(path);
        if (error is ArgumentException)
        {
            return ForRefusedName(path, isWindows);
        }

        return isWindows ? OnWindows(error, path) : OffWindows(error, path, isMacOS);
    }

    /// <summary>The error for a name .NET refuses unopened: one holding NUL, an empty one and, on Windows, a blank one, for which the system finds no file (ADR-0300).</summary>
    private static PythonException ForRefusedName(string path, bool isWindows) =>
        path.Contains('\0') ? ForEmbeddedNull(isWindows) : ForErrno(NotFound, path);

    private static PythonException OnWindows(Exception error, string path) => error is UnauthorizedAccessException or DirectoryNotFoundException
        ? ForErrno(WindowsErrnoOfDirectoryOrDeniedFile(error, path), path)
        : ForHResult(error.HResult, path);

    private static PythonException OffWindows(Exception error, string path, bool isMacOS) => error switch
    {
        UnauthorizedAccessException => ForDeniedAccessOffWindows(error, path),
        PathTooLongException => Create("OSError", isMacOS ? 63 : 36, "File name too long", path),
        _ => ForHResult(error.HResult, path),
    };

    /// <summary>
    /// The <c>errno</c> of <c>_wopen</c> where .NET reports denied access or a missing directory (ADR-0304). A directory is
    /// <c>EACCES</c>, but <c>ENOENT</c> when its name ends in a backslash; .NET calls it missing after either separator.
    /// .NET also calls the root of a drive that does not exist denied, where <c>_wopen</c> gives <c>ENOENT</c>.
    /// </summary>
    private static int WindowsErrnoOfDirectoryOrDeniedFile(Exception error, string path)
    {
        if (path.EndsWith('\\'))
        {
            return NotFound;
        }

        bool isDeniedFile = error is UnauthorizedAccessException && !path.EndsWith('/') && !path.EndsWith(':');
        return isDeniedFile || Directory.Exists(path) ? AccessDenied : NotFound;
    }

    private static PythonException ForDeniedAccessOffWindows(Exception error, string path)
    {
        // The errno is in the inner exception. .NET itself gives EACCES for a directory; EPERM is what macOS gives a protected folder.
        int errno = error.InnerException?.HResult ?? AccessDenied;
        return errno == IsADirectory || Directory.Exists(path)
            ? ForSystemErrno(IsADirectory, path)
            : ForSystemErrno(errno == NotPermitted ? NotPermitted : AccessDenied, path);
    }

    private static PythonException ForHResult(int hresult, string path) => hresult > 0
        ? ForSystemErrno(hresult, path)
        : ForErrno(ErrnoOfWindowsError(hresult & 0xFFFF), path);

    /// <summary>The exception for an <c>errno</c> the system itself gave, off Windows.</summary>
    private static PythonException ForSystemErrno(int errno, string path) =>
        SystemErrorsWithSubclass.TryGetValue(errno, out (string TypeName, string Text) known)
            ? Create(known.TypeName, errno, known.Text, path)
            : Create("OSError", errno, Marshal.GetPInvokeErrorMessage(errno), path);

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
