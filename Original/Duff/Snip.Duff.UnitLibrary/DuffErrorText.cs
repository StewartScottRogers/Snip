using System.Runtime.InteropServices;

namespace Snip.Duff;

/// <summary>Turns a .NET file error into the C <c>strerror</c> text duff prints after a path.</summary>
internal static class DuffErrorText
{
    // The high half of the HRESULT that carries a Win32 error in its low half.
    private const int Win32Facility = unchecked((int)0x80070000);

    // The HRESULTs of FileNotFoundException, DirectoryNotFoundException and their Win32 errors.
    private static readonly HashSet<int> NotFoundResults = [unchecked((int)0x80070002), unchecked((int)0x80070003)];

    /// <summary>Returns the <c>strerror</c> text for <paramref name="error"/>, or the system's own text for its error number.</summary>
    /// <param name="error">The exception a file system call threw.</param>
    /// <returns>The text, without the path that .NET's own message repeats.</returns>
    public static string Describe(Exception error)
    {
        if (error is UnauthorizedAccessException)
        {
            return "Permission denied";
        }

        if (NotFoundResults.Contains(error.HResult))
        {
            return "No such file or directory";
        }

        return SystemErrorNumber(error.HResult, OperatingSystem.IsWindows()) is int number
            ? Marshal.GetPInvokeErrorMessage(number)
            : error.Message;
    }

    /// <summary>Returns the system's error number in a .NET file error: a Win32 error on Windows, <c>errno</c> elsewhere.</summary>
    /// <param name="result">The exception's <see cref="Exception.HResult"/>.</param>
    /// <param name="isWindows">Whether the error comes from Windows.</param>
    /// <returns>The number, or <see langword="null"/> when the error is .NET's own.</returns>
    internal static int? SystemErrorNumber(int result, bool isWindows)
    {
        int facility = isWindows ? Win32Facility : 0;
        return (result & unchecked((int)0xFFFF0000)) == facility ? result & 0xFFFF : null;
    }
}
