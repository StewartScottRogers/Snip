namespace Snip.Output;

/// <summary>
/// Shows paths the way fd 10.5.2 does (ADR-0017, ADR-0021): a search path joined with the entry's
/// relative path by the native separator, a leading <c>./</c> removed when asked, a directory ended
/// by the active separator, and only the native separator replaced by <c>--path-separator</c>.
/// </summary>
public static class PathDisplay
{
    /// <summary>The search path fd walks when none is given.</summary>
    public const string ImplicitSearchPath = "./";

    /// <summary>
    /// Joins a search path and a relative path as Rust's <c>Path::join</c> does: with the native
    /// separator, or with none when the search path already ends in a separator.
    /// </summary>
    /// <param name="searchPath">The search path as given (<c>src/</c>, <c>./src</c>), or <see cref="ImplicitSearchPath"/>.</param>
    /// <param name="relativePath">The entry's path under the search path, its parts joined by the native separator.</param>
    /// <param name="nativeSeparator">The platform's separator.</param>
    /// <returns>The joined path, its search path's text unchanged.</returns>
    public static string Join(string searchPath, string relativePath, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(searchPath);
        ArgumentNullException.ThrowIfNull(relativePath);
        if (searchPath.Length == 0 || IsSeparator(searchPath[^1], nativeSeparator))
        {
            return searchPath + relativePath;
        }

        return searchPath + nativeSeparator + relativePath;
    }

    /// <summary>Shows one path the walk produced.</summary>
    /// <param name="walkPath">The path as <see cref="Join"/> built it.</param>
    /// <param name="isDirectory">Whether the entry is a directory, which ends in the active separator.</param>
    /// <param name="settings">How to show it.</param>
    /// <returns>The text to print.</returns>
    public static string Display(string walkPath, bool isDirectory, PathDisplaySettings settings)
    {
        ArgumentNullException.ThrowIfNull(walkPath);
        ArgumentNullException.ThrowIfNull(settings);
        string path = settings.StripCurrentDirectoryPrefix ? StripCurrentDirectoryPrefix(walkPath, settings.NativeSeparator) : walkPath;
        if (settings.PathSeparator is not null)
        {
            path = path.Replace(settings.NativeSeparator.ToString(), settings.PathSeparator, StringComparison.Ordinal);
        }

        return isDirectory ? path + settings.ActiveSeparator : path;
    }

    /// <summary>
    /// Removes a leading current directory component (<c>.</c>) and the separators after it, as
    /// Rust's <c>Path::strip_prefix(".")</c> does; a path that does not start with one is unchanged.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's separator; <c>/</c> is a separator on every platform.</param>
    /// <returns>The path without its leading <c>./</c>.</returns>
    public static string StripCurrentDirectoryPrefix(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Length < 2 || path[0] != '.' || !IsSeparator(path[1], nativeSeparator))
        {
            return path;
        }

        int start = 2;
        while (start < path.Length && IsSeparator(path[start], nativeSeparator))
        {
            start++;
        }

        return path[start..];
    }

    private static bool IsSeparator(char character, char nativeSeparator) => character == '/' || character == nativeSeparator;
}
