using System.Runtime.InteropServices;

namespace Snip.Ripgrep;

/// <summary>The text Rust gives a failed file-system call, such as <c>The system cannot find the file specified. (os error 2)</c>.</summary>
internal static class FileSystemErrorText
{
    private const int Win32Facility = unchecked((int)0x80070000);
    private const int NoSuchFile = 2;
    private const int PermissionDenied = 13;

    /// <summary>Describes why a file-system call failed.</summary>
    /// <param name="exception">What .NET threw.</param>
    /// <param name="isWindows">Whether the error numbers are Windows' (from the exception's HRESULT) or Unix's <c>errno</c>.</param>
    public static string Describe(Exception exception, bool isWindows)
    {
        int code = isWindows ? WindowsCode(exception) : UnixCode(exception);
        return $"{Marshal.GetPInvokeErrorMessage(code)} (os error {code})";
    }

    private static int WindowsCode(Exception exception) =>
        (exception.HResult & unchecked((int)0xFFFF0000)) == Win32Facility ? exception.HResult & 0xFFFF : exception.HResult;

    private static int UnixCode(Exception exception) => exception switch
    {
        FileNotFoundException or DirectoryNotFoundException => NoSuchFile,
        UnauthorizedAccessException => PermissionDenied,
        _ => exception.HResult,
    };
}
