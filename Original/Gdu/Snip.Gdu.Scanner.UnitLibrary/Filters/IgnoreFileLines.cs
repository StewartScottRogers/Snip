namespace Snip.Gdu.Scanner.Filters;

/// <summary>Reads the pattern lines of an <c>--ignore-from</c> or <c>--ignore-from-gitignore</c> file, failing with gdu's error texts.</summary>
public static class IgnoreFileLines
{
    /// <summary>
    /// Reads a file's lines, trimmed, numbered from 1, without blank lines and <c>#</c> comments. Each is read when it is asked for,
    /// as gdu does, so a bad pattern is found before a line after it that is too long, and a file without an end is not read whole.
    /// </summary>
    /// <param name="path">The file's path as given.</param>
    /// <param name="windows">Whether to word a failure as on Windows or on Linux and macOS (both measured).</param>
    /// <returns>Each kept line with its number.</returns>
    /// <exception cref="ScanFilterException">On reading a line: the file cannot be read, or the line is longer than Go's <c>bufio.Scanner</c> takes.</exception>
    public static IEnumerable<(int Number, string Pattern)> Read(string path, bool windows)
    {
        ArgumentNullException.ThrowIfNull(path);
        return ReadPatterns(path, windows);
    }

    private static IEnumerable<(int Number, string Pattern)> ReadPatterns(string path, bool windows)
    {
        using FileStream file = Open(path, windows);
        GoScannedLines lines = new(file);
        for (int number = 1; lines.TryRead(out string line); number++)
        {
            string pattern = line.Trim();
            if (pattern.Length > 0 && !pattern.StartsWith('#'))
            {
                yield return (number, pattern);
            }
        }
    }

    // Go opens a directory and then cannot read it.
    private static FileStream Open(string path, bool windows)
    {
        if (Directory.Exists(path))
        {
            throw new ScanFilterException($"read {path}: {(windows ? "Incorrect function." : "is a directory")}");
        }

        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new ScanFilterException(OpenFailure(path, failure, windows), failure);
        }
    }

    /// <summary>Go's text for a file <c>os.Open</c> could not open, also for a path .NET refuses with an <see cref="ArgumentException"/>.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="failure">The failure .NET raised.</param>
    /// <param name="windows">Whether to word it as on Windows (measured) or on Linux and macOS.</param>
    /// <returns>The text after <c>Error: </c>.</returns>
    public static string OpenFailure(string path, Exception failure, bool windows)
    {
        ArgumentNullException.ThrowIfNull(failure);
        string reason = UnusablePath.ReasonFor(path, windows) ?? (windows ? WindowsReason(failure) : UnixReason(failure));
        return $"open {path}: {reason}";
    }

    private static string WindowsReason(Exception failure) => failure switch
    {
        FileNotFoundException => "The system cannot find the file specified.",
        DirectoryNotFoundException => "The system cannot find the path specified.",
        UnauthorizedAccessException => "Access is denied.",
        _ => failure.Message,
    };

    private static string UnixReason(Exception failure) => failure switch
    {
        FileNotFoundException or DirectoryNotFoundException => "no such file or directory",
        UnauthorizedAccessException => "permission denied",
        _ => failure.Message,
    };
}
