using Snip.Fd.Output;

namespace Snip.Fd;

/// <summary>The absolute path of a result that fd matches its patterns against with <c>-p</c> (measured on fd 10.5.2).</summary>
internal static class FdSearchedPath
{
    /// <summary>
    /// Joins a result's path to the working directory as Rust's <c>Path::join</c> does. Only a leading <c>./</c> is dropped: <c>..</c>, a <c>.</c>
    /// further on and each separator stay as they are written. On Windows a path below a drive's current folder, <c>Z:sub</c>, stays whole.
    /// </summary>
    /// <param name="path">The result's path as the walk produced it.</param>
    /// <param name="workingDirectory">The full path of the working directory.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <returns>The path to match.</returns>
    public static string Of(string path, string workingDirectory, char nativeSeparator)
    {
        if (FdPathComponents.PrefixLength(path, nativeSeparator) > 0)
        {
            return path;
        }

        if (FdPathText.IsSeparator(path[0], nativeSeparator))
        {
            // On Windows such a path is on the working directory's drive; elsewhere there is no drive.
            return workingDirectory[..FdPathComponents.PrefixLength(workingDirectory, nativeSeparator)] + path;
        }

        string separator = FdPathText.IsSeparator(workingDirectory[^1], nativeSeparator) ? string.Empty : nativeSeparator.ToString();
        return workingDirectory + separator + WithoutLeadingCurrentDirectories(path, nativeSeparator);
    }

    private static string WithoutLeadingCurrentDirectories(string path, char nativeSeparator)
    {
        int start = 0;
        while (start + 1 < path.Length && path[start] == '.' && FdPathText.IsSeparator(path[start + 1], nativeSeparator))
        {
            start += 2;
            while (start < path.Length && FdPathText.IsSeparator(path[start], nativeSeparator))
            {
                start++;
            }
        }

        return path[start..];
    }
}
