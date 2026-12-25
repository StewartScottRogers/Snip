using System.Text;

namespace Snip.Fd;

/// <summary>Which separator fd writes paths with in place of the platform's own, and which it refuses.</summary>
internal static class FdPathSeparator
{
    /// <summary>The environment variable MSYS2 and Git Bash set, where fd on Windows prints <c>/</c>.</summary>
    internal const string MsystemVariable = "MSYSTEM";

    /// <summary>The separator to write: the one given, or <c>/</c> on Windows when <c>MSYSTEM</c> is set and not empty.</summary>
    /// <param name="given">The <c>--path-separator</c> value, or <see langword="null"/> when not given.</param>
    /// <param name="readEnvironmentVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
    /// <param name="isWindows">Whether fd runs on Windows.</param>
    /// <returns>The separator, or <see langword="null"/> to keep the platform's own.</returns>
    public static string? Choose(string? given, Func<string, string?> readEnvironmentVariable, bool isWindows) =>
        given ?? (isWindows && readEnvironmentVariable(MsystemVariable) is { Length: > 0 } ? "/" : null);

    /// <summary>fd's error for a separator it refuses: on Windows, one longer than one byte of UTF-8.</summary>
    /// <param name="separator">The separator, or <see langword="null"/> for the platform's own.</param>
    /// <param name="isWindows">Whether fd runs on Windows.</param>
    /// <returns>The error line, or <see langword="null"/> when fd takes the separator.</returns>
    public static string? DescribeRefusal(string? separator, bool isWindows)
    {
        int bytes = Encoding.UTF8.GetByteCount(separator ?? string.Empty);
        return isWindows && bytes > 1
            ? $"[fd error]: A path separator must be exactly one byte, but the given separator is {bytes} bytes: '{separator}'.\nIn some shells on Windows, '/' is automatically expanded. Try to use '//' instead.\n"
            : null;
    }
}
