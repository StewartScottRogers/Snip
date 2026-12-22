using System.Runtime.InteropServices;

namespace Snip.Fzf.Finder.History;

/// <summary>
/// Words a failure to use the <c>--history</c> file as fzf 0.76.0 does (<c>fmtError</c> in <c>src/history.go</c>, MIT, over
/// Go's own file errors).
/// </summary>
internal static class FzfHistoryErrors
{
    private const int WindowsFileNotFound = 2;
    private const int WindowsPathNotFound = 3;
    private const int WindowsNameTooLong = 206;

    /// <summary>Go's words, on every platform, for a path that holds a NUL.</summary>
    private const string InvalidArgument = "invalid argument";

    /// <summary>The error of a path that names a directory.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="isWindows">Whether Windows answered.</param>
    /// <returns>The error.</returns>
    public static FzfHistoryException ForDirectory(string path, bool isWindows) =>
        Invalid("read", path, isWindows ? "Incorrect function." : "is a directory");

    /// <summary>The error of a file that could not be opened.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="error">What .NET threw.</param>
    /// <param name="isWindows">Whether Windows answered.</param>
    /// <returns>The error.</returns>
    public static FzfHistoryException ForOpening(string path, Exception error, bool isWindows) =>
        error is UnauthorizedAccessException
            ? new FzfHistoryException($"permission denied: {path}")
            : Invalid("open", path, isWindows ? WindowsReason(error) : UnixReason(error));

    private static FzfHistoryException Invalid(string operation, string path, string reason) =>
        new($"invalid history file: {operation} {path}: {reason}");

    private static string WindowsReason(Exception error) => error switch
    {
        FileNotFoundException => Marshal.GetPInvokeErrorMessage(WindowsFileNotFound),
        DirectoryNotFoundException => Marshal.GetPInvokeErrorMessage(WindowsPathNotFound),
        PathTooLongException => Marshal.GetPInvokeErrorMessage(WindowsNameTooLong),
        ArgumentException => InvalidArgument,
        _ => Marshal.GetPInvokeErrorMessage(error.HResult & 0xFFFF),
    };

    // .NET keeps the raw error number of any other failure in HResult. Go words each as the C library does, but in lower case.
    private static string UnixReason(Exception error) => error switch
    {
        FileNotFoundException or DirectoryNotFoundException => "no such file or directory",
        PathTooLongException => "file name too long",
        ArgumentException => InvalidArgument,
        _ => LowerFirst(Marshal.GetPInvokeErrorMessage(error.HResult)),
    };

    private static string LowerFirst(string text) => string.Concat(text[..1].ToLowerInvariant(), text.AsSpan(1));
}
