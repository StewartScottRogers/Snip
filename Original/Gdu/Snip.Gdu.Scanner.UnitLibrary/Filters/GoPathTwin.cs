namespace Snip.Gdu.Scanner.Filters;

/// <summary>The second spelling gdu gives an ignored path or pattern: a relative one made absolute (Go's <c>filepath.Abs</c>), an absolute one made relative to <c>/</c> (Go's <c>filepath.Rel</c>, which fails on Windows).</summary>
internal static class GoPathTwin
{
    /// <summary>Gives the twin of a path, or <see langword="null"/> when Go cannot make one.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="fileSystem">The file system whose current directory and platform decide the twin.</param>
    /// <returns>The twin, or <see langword="null"/>.</returns>
    public static string? Of(string path, IScanFileSystem fileSystem)
    {
        if (!IsAbsolute(path, fileSystem.IsWindows))
        {
            return AbsoluteOrNull(path, fileSystem);
        }

        if (fileSystem.IsWindows)
        {
            return null;
        }

        string? relative = AbsoluteOrNull(path, fileSystem)?.TrimStart('/');
        return relative?.Length == 0 ? "." : relative;
    }

    // gdu goes on without the twin of a path that is too long for Windows, of only spaces, or with a NUL in it.
    private static string? AbsoluteOrNull(string path, IScanFileSystem fileSystem)
    {
        try
        {
            return fileSystem.GetFullPath(path);
        }
        catch (AbsolutePathException)
        {
            return null;
        }
    }

    /// <summary>Tells whether Go's <c>filepath.IsAbs</c> holds: rooted on Linux and macOS, drive-rooted or UNC on Windows.</summary>
    /// <param name="path">The path.</param>
    /// <param name="windows">Whether to judge it as on Windows.</param>
    /// <returns><see langword="true"/> when it is absolute.</returns>
    public static bool IsAbsolute(string path, bool windows) =>
        windows ? IsWindowsAbsolute(path) : path.StartsWith('/');

    private static bool IsWindowsAbsolute(string path) => IsDriveRooted(path) || IsUnc(path);

    private static bool IsDriveRooted(string path) =>
        path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && IsWindowsSeparator(path[2]);

    private static bool IsUnc(string path) =>
        path.Length >= 2 && IsWindowsSeparator(path[0]) && IsWindowsSeparator(path[1]);

    private static bool IsWindowsSeparator(char character) => character is '\\' or '/';
}
