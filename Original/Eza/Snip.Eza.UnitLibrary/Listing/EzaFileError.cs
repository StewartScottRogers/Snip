using System.Runtime.InteropServices;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Listing;

/// <summary>
/// The line eza 0.23.5 writes for a FILE it cannot read: the path quoted, the operating system's message and its error
/// number, as measured: <c>"nosuch": The system cannot find the file specified. (os error 2)</c> on Windows,
/// <c>"nosuch": No such file or directory (os error 2)</c> on Linux. A path that holds NUL has a message and no number.
/// </summary>
internal static class EzaFileError
{
    private const int Win32Facility = unchecked((int)0x80070000);
    private const int NoSuchFile = 2;
    private const int PermissionDenied = 13;

    /// <summary>Returns the line, with its line feed.</summary>
    /// <param name="path">The FILE as given.</param>
    /// <param name="exception">Why it could not be read.</param>
    /// <param name="windows">Whether the error numbers are Windows' (from the exception's HRESULT) or Unix's <c>errno</c>.</param>
    /// <returns>The line.</returns>
    public static string Line(string path, Exception exception, bool windows) =>
        $"{EzaPathText.Quote(path, windows)}: {Describe(exception, windows)}\n";

    /// <summary>Returns the operating system's message and its error number: <c>Permission denied (os error 13)</c>.</summary>
    /// <param name="exception">Why a file or directory could not be read.</param>
    /// <param name="windows">Whether the error numbers are Windows' (from the exception's HRESULT) or Unix's <c>errno</c>.</param>
    /// <returns>The description.</returns>
    public static string Describe(Exception exception, bool windows)
    {
        if (exception is NulInPathException)
        {
            return exception.Message;
        }

        int code = windows ? WindowsCode(exception) : UnixCode(exception);
        return $"{Marshal.GetPInvokeErrorMessage(code)} (os error {code})";
    }

    private static int WindowsCode(Exception exception) =>
        (exception.HResult & unchecked((int)0xFFFF0000)) == Win32Facility ? exception.HResult & 0xFFFF : exception.HResult;

    private static int UnixCode(Exception exception) => exception switch
    {
        FileNotFoundException or DirectoryNotFoundException => NoSuchFile,

        // .NET gives EACCES and EPERM one exception, whose cause holds the errno.
        UnauthorizedAccessException { InnerException: IOException cause } => cause.HResult,
        UnauthorizedAccessException => PermissionDenied,
        _ => exception.HResult,
    };
}
