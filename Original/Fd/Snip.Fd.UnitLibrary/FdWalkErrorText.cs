using System.Runtime.InteropServices;
using Snip.Fd.Output;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// The line fd 10.5.2 prints with <c>--show-errors</c> for a path its walk could not use, as measured:
/// <c>[fd error]: s\locked: Access is denied. (os error 5)</c> or
/// <c>[fd error]: File system loop found: s\a\up points to an ancestor s</c>.
/// </summary>
internal static class FdWalkErrorText
{
    private const int Win32Facility = unchecked((int)0x80070000);
    private const int NoSuchFile = 2;
    private const int PermissionDenied = 13;

    // What Rust calls NotFound on Windows: no such file, no such path, no such drive, no such server, no such share.
    private static readonly int[] WindowsNotFoundCodes = [2, 3, 15, 53, 67];

    /// <summary>Returns the line, with its line feed.</summary>
    /// <param name="problem">What went wrong.</param>
    /// <param name="windows">Whether the error numbers are Windows' (from the exception's HRESULT) or Unix's <c>errno</c>.</param>
    /// <returns>The line.</returns>
    public static string Line(WalkProblem problem, bool windows)
    {
        string path = FdShownPath.Of(problem.Path, windows);
        string text = problem.Kind == WalkProblemKind.LinkLoop
            ? $"File system loop found: {path} points to an ancestor {FdShownPath.Of(problem.LoopAncestorPath!, windows)}"
            : $"{path}: {SystemText(problem.Exception!, windows)}";
        return ErrorLine(text);
    }

    /// <summary>Returns fd's line for an error that does not stop the search, with its line feed.</summary>
    /// <param name="text">What is wrong.</param>
    /// <returns>The line.</returns>
    public static string ErrorLine(string text) => $"[fd error]: {FdInvisibleText.Escape(text)}\n";

    /// <summary>The system's own words for why a file could not be read, with the error's number, as Rust shows them.</summary>
    /// <param name="exception">What the read threw.</param>
    /// <param name="windows">Whether the error numbers are Windows' or Unix's.</param>
    /// <returns>The text.</returns>
    public static string SystemText(Exception exception, bool windows)
    {
        int code = ErrorCode(exception, windows);
        return $"{Marshal.GetPInvokeErrorMessage(code)} (os error {code})";
    }

    /// <summary>Whether the problem is a link whose target is missing, which fd lists as a result instead of reporting.</summary>
    /// <param name="problem">What went wrong.</param>
    /// <param name="windows">Whether the error numbers are Windows' or Unix's.</param>
    /// <returns><see langword="true"/> for a link to nothing; <see langword="false"/> for, say, two links to each other.</returns>
    public static bool IsLinkToNothing(WalkProblem problem, bool windows)
    {
        if (problem.Kind != WalkProblemKind.LinkNotFollowed)
        {
            return false;
        }

        int code = ErrorCode(problem.Exception!, windows);
        return windows ? WindowsNotFoundCodes.Contains(code) : code == NoSuchFile;
    }

    private static int ErrorCode(Exception exception, bool windows) => windows ? WindowsCode(exception) : UnixCode(exception);

    private static int WindowsCode(Exception exception) =>
        (exception.HResult & unchecked((int)0xFFFF0000)) == Win32Facility ? exception.HResult & 0xFFFF : exception.HResult;

    private static int UnixCode(Exception exception) => exception switch
    {
        FileNotFoundException or DirectoryNotFoundException => NoSuchFile,
        UnauthorizedAccessException => PermissionDenied,
        _ => exception.HResult,
    };
}
