using System.Runtime.InteropServices;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv;

/// <summary>
/// The <c>OSError</c> Python raises where writing to an open file, or closing it, fails: <c>[Errno N] text</c>, without the path
/// that <c>open</c>'s own error has. csvkit 2.2.0's in2csv was measured on Linux writing to a full disk (<c>/dev/full</c>); the other
/// numbers follow the system's <c>errno</c>, and on Windows the C runtime's <c>_write</c>, which CPython calls there.
/// </summary>
internal static class PythonWriteError
{
    private const int NotPermitted = 1;
    private const int BadFileDescriptor = 9;
    private const int AccessDenied = 13;
    private const int InvalidArgument = 22;
    private const int FileTooLarge = 27;
    private const int NoSpaceLeft = 28;

    private const int WindowsAccessDenied = 5;
    private const int WindowsLockViolation = 33;
    private const int WindowsDiskFull = 112;

    /// <summary>The C library's texts for the numbers Windows can give, written out since .NET's lookup there takes a Windows error instead.</summary>
    private static readonly Dictionary<int, string> Texts = new()
    {
        [BadFileDescriptor] = "Bad file descriptor",
        [AccessDenied] = "Permission denied",
        [InvalidArgument] = "Invalid argument",
        [FileTooLarge] = "File too large",
        [NoSpaceLeft] = "No space left on device",
    };

    /// <summary>Whether .NET throws <paramref name="error"/> for a write the system refused; <see cref="ArgumentOutOfRangeException"/> is its answer to <c>EFBIG</c>.</summary>
    /// <param name="error">The exception.</param>
    /// <returns><see langword="true"/> when <see cref="From"/> can name it.</returns>
    public static bool IsWriteFailure(Exception error) => error is IOException or UnauthorizedAccessException or ArgumentOutOfRangeException;

    /// <summary>Returns the exception Python raises for a write that failed.</summary>
    /// <param name="error">What .NET threw, one that <see cref="IsWriteFailure"/> accepts.</param>
    /// <returns>The exception, its message without a path.</returns>
    public static PythonException From(Exception error)
    {
        int errno = error is ArgumentOutOfRangeException ? FileTooLarge : ErrnoOf((error.InnerException ?? error).HResult);
        return new PythonException(errno is NotPermitted or AccessDenied ? "PermissionError" : "OSError", $"[Errno {errno}] {TextOf(errno)}");
    }

    /// <summary>
    /// Off Windows .NET's HResult is the <c>errno</c> itself (of the inner exception, where access is denied); on Windows it wraps the
    /// Windows error, which <c>_write</c> turns into an <c>errno</c>, a denied write into <c>EBADF</c>.
    /// </summary>
    private static int ErrnoOf(int hresult) => hresult > 0 ? hresult : (hresult & 0xFFFF) switch
    {
        WindowsAccessDenied => BadFileDescriptor,
        WindowsLockViolation => AccessDenied,
        WindowsDiskFull => NoSpaceLeft,
        _ => InvalidArgument,
    };

    private static string TextOf(int errno) => Texts.TryGetValue(errno, out string? text) ? text : Marshal.GetPInvokeErrorMessage(errno);
}
