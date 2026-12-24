using System.Runtime.InteropServices;

namespace Snip.Gdu;

/// <summary>Go's words for why the system refused to open, write or rename a file, from the failure .NET raised.</summary>
internal static class SystemErrorReason
{
    private const int Win32Facility = unchecked((int)0x80070000);
    private const int OperationNotPermitted = 1;

    // What .NET raises without the system's number.
    private static readonly Dictionary<Type, string> UnixReasons = new()
    {
        [typeof(FileNotFoundException)] = "no such file or directory",
        [typeof(DirectoryNotFoundException)] = "no such file or directory",
        [typeof(PathTooLongException)] = "file name too long",
        [typeof(ArgumentOutOfRangeException)] = "file too large",
    };

    /// <summary>Gives the reason alone, without the operation and the path.</summary>
    /// <param name="failure">The failure .NET raised.</param>
    /// <param name="windows">Whether to word it as on Windows or on Linux and macOS (both measured).</param>
    public static string Of(Exception failure, bool windows) => windows ? OnWindows(failure) : OnUnix(failure);

    private static string OnWindows(Exception failure) => failure switch
    {
        FileNotFoundException => "The system cannot find the file specified.",
        DirectoryNotFoundException or ArgumentException => "The system cannot find the path specified.",
        UnauthorizedAccessException => "Access is denied.",
        _ when (failure.HResult & ~0xFFFF) == Win32Facility => Marshal.GetPInvokeErrorMessage(failure.HResult & 0xFFFF),
        _ => failure.Message,
    };

    // .NET keeps the system's error number in the exception, or in the one inside it.
    private static string OnUnix(Exception failure)
    {
        if (UnixReasons.TryGetValue(failure.GetType(), out string? reason))
        {
            return reason;
        }

        return failure switch
        {
            UnauthorizedAccessException { InnerException.HResult: OperationNotPermitted } => "operation not permitted",
            UnauthorizedAccessException => "permission denied",
            { HResult: > 0 } => InLowerCase(Marshal.GetPInvokeErrorMessage(failure.HResult)),
            _ => failure.Message,
        };
    }

    // Go words the system's text in lower case.
    private static string InLowerCase(string reason) => char.ToLowerInvariant(reason[0]) + reason[1..];
}
