namespace Snip.Gdu.Scanner;

/// <summary>Tells from its text alone that no file can have a path, which .NET answers with an <see cref="ArgumentException"/> and Go with an error of the call.</summary>
public static class UnusablePath
{
    /// <summary>Go's reason for a path that holds a NUL. The C library would take what is before it for the path.</summary>
    internal const string InvalidArgument = "invalid argument";

    /// <summary>Gives the reason Go's calls fail with for such a path.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="windows">Whether to judge it as on Windows, where no name is of only spaces (measured), or as on Linux and macOS.</param>
    /// <returns>The reason alone, or <see langword="null"/> for a path a file can have, and for the empty one.</returns>
    public static string? ReasonFor(string path, bool windows)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Contains('\0', StringComparison.Ordinal))
        {
            return InvalidArgument;
        }

        return windows && IsOnlySpaces(path) ? "The system cannot find the path specified." : null;
    }

    /// <summary>Whether a path has nothing but spaces, and at least one.</summary>
    /// <param name="path">The path as given.</param>
    internal static bool IsOnlySpaces(string path) => path.Length > 0 && path.AsSpan().Trim(' ').IsEmpty;
}
