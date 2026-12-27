using Snip.Ignore;

namespace Snip.Fd;

/// <summary>
/// The line fd 10.5.2 prints about a <c>--ignore-file</c> that cannot be read, as measured:
/// <c>[fd error]: Malformed pattern in custom ignore file. nope: No such file or directory (os error 2).</c> A line of it that is not a
/// valid glob is passed over without a word.
/// </summary>
internal static class FdCustomIgnoreErrorText
{
    // EISDIR, the same on Linux and macOS.
    private const int IsADirectory = 21;

    /// <summary>Returns the line, with its line feed.</summary>
    /// <param name="errors">Every problem found in the file.</param>
    /// <param name="windows">Whether the error numbers are Windows' or Unix's.</param>
    /// <param name="workingDirectory">The full path a relative path starts from.</param>
    /// <returns>The line; <see langword="null"/> when the file could be read.</returns>
    public static string? Line(IReadOnlyList<IgnoreFileError> errors, bool windows, string workingDirectory) =>
        errors is [{ LineNumber: null } unread]
            ? FdWalkErrorText.ErrorLine($"Malformed pattern in custom ignore file. {unread.Path}: {Describe(unread, windows, workingDirectory)}.")
            : null;

    // Off Windows a directory opens, and fd fails as it reads the first line.
    private static string Describe(IgnoreFileError unread, bool windows, string workingDirectory) =>
        !windows && FdPathFiles.IsDirectory(Path.Combine(workingDirectory, unread.Path))
            ? $"line 1: {FdWalkErrorText.SystemText(new IOException(null, IsADirectory), windows)}"
            : FdWalkErrorText.SystemText(unread.Exception, windows);
}
