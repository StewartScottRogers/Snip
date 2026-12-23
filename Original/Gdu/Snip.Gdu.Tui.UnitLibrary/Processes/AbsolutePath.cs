namespace Snip.Gdu.Tui.Processes;

/// <summary>Tells whether a path means the same place whatever the working directory is, by the rules of the system it is for.</summary>
internal static class AbsolutePath
{
    /// <summary>Whether a path starts at a root: <c>/</c>, or on Windows a drive with a separator (<c>C:\</c>) or two separators.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isWindows">Whether to follow Windows, where <c>C:x</c> and <c>\x</c> depend on the working directory.</param>
    public static bool Is(string path, bool isWindows)
    {
        if (!isWindows)
        {
            return path.StartsWith('/');
        }

        string backslashed = path.Replace('/', '\\');
        return backslashed.StartsWith(@"\\", StringComparison.Ordinal) || backslashed.IndexOf(@":\", StringComparison.Ordinal) == 1;
    }
}
