namespace Snip.Gdu.Scanner.Filters;

/// <summary>Reads the pattern lines of an <c>--ignore-from</c> or <c>--ignore-from-gitignore</c> file, failing with gdu's <c>open</c> error text.</summary>
public static class IgnoreFileLines
{
    /// <summary>Reads a file's lines, trimmed, numbered from 1, without blank lines and <c>#</c> comments.</summary>
    /// <param name="path">The file's path as given.</param>
    /// <param name="windows">Whether to word a failure as on Windows (measured) or on Linux and macOS.</param>
    /// <returns>Each kept line with its number.</returns>
    /// <exception cref="ScanFilterException">The file cannot be read.</exception>
    public static IReadOnlyList<(int Number, string Pattern)> Read(string path, bool windows)
    {
        ArgumentNullException.ThrowIfNull(path);
        string[] lines;
        try
        {
            lines = File.ReadAllLines(path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw new ScanFilterException(OpenFailure(path, failure, windows), failure);
        }

        return [.. lines
            .Select((line, index) => (Number: index + 1, Pattern: line.Trim()))
            .Where(line => line.Pattern.Length > 0 && !line.Pattern.StartsWith('#'))];
    }

    /// <summary>Go's text for a file <c>os.Open</c> could not open.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="failure">The failure .NET raised.</param>
    /// <param name="windows">Whether to word it as on Windows (measured) or on Linux and macOS.</param>
    /// <returns>The text after <c>Error: </c>.</returns>
    public static string OpenFailure(string path, Exception failure, bool windows)
    {
        ArgumentNullException.ThrowIfNull(failure);
        return $"open {path}: {(windows ? WindowsReason(failure) : UnixReason(failure))}";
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
