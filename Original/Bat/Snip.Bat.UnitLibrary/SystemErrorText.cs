using System.Runtime.InteropServices;

namespace Snip.Bat;

/// <summary>Rust's <c>io::Error</c> text for a failed file operation, as bat prints it.</summary>
internal static class SystemErrorText
{
    private const int Win32Facility = unchecked((int)0x80070000);
    private const int CodeMask = 0xFFFF;

    /// <summary>The text for an error.</summary>
    /// <param name="error">What .NET threw.</param>
    /// <param name="windows">Whether to give Windows' texts rather than those of Linux and macOS.</param>
    /// <returns>The operating system's message and its number, such as <c>Access is denied. (os error 5)</c>.</returns>
    public static string Of(Exception error, bool windows) => windows ? WindowsText(error) : UnixText(error);

    private static string WindowsText(Exception error) => error switch
    {
        FileNotFoundException => "The system cannot find the file specified. (os error 2)",
        DirectoryNotFoundException => "The system cannot find the path specified. (os error 3)",
        UnauthorizedAccessException => "Access is denied. (os error 5)",
        _ => NumberedText(error),
    };

    private static string UnixText(Exception error) => error switch
    {
        FileNotFoundException or DirectoryNotFoundException => "No such file or directory (os error 2)",
        UnauthorizedAccessException => "Permission denied (os error 13)",
        _ => NumberedText(error),
    };

    // .NET keeps the operating system's number in HResult: in the Win32 facility on Windows, as it is elsewhere.
    private static string NumberedText(Exception error)
    {
        bool isNumbered = (error.HResult & ~CodeMask) is Win32Facility or 0;
        int code = error.HResult & CodeMask;
        return isNumbered ? $"{Marshal.GetPInvokeErrorMessage(code)} (os error {code})" : error.Message;
    }
}
