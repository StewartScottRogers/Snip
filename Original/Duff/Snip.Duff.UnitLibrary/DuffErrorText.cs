namespace Snip.Duff;

/// <summary>Turns a .NET file error into the C <c>strerror</c> text duff prints after a path.</summary>
internal static class DuffErrorText
{
    // The HRESULTs of FileNotFoundException, DirectoryNotFoundException and their Win32 errors.
    private static readonly HashSet<int> NotFoundResults = [unchecked((int)0x80070002), unchecked((int)0x80070003)];

    /// <summary>Returns the <c>strerror</c> text for <paramref name="error"/>.</summary>
    /// <param name="error">The exception a file system call threw.</param>
    /// <returns>The text.</returns>
    public static string Describe(Exception error)
    {
        if (error is UnauthorizedAccessException)
        {
            return "Permission denied";
        }

        return NotFoundResults.Contains(error.HResult) ? "No such file or directory" : error.Message;
    }
}
