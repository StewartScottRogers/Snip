namespace Snip.Ignore;

/// <summary>
/// The path of a walked directory as the patterns of git's global excludes file and of explicit files see it. They are
/// anchored to the working directory, but the upstreams do not resolve the path: they only take text off its front, so
/// <c>s/../s/a</c> stays as it is written.
/// </summary>
internal static class WalkedPath
{
    /// <summary>The directory as it was walked to, separated by <c>/</c> and ending in one, or empty.</summary>
    /// <param name="directory">The directory as the user gave it.</param>
    public static string From(string directory)
    {
        string path = directory.Replace(Path.DirectorySeparatorChar, '/');
        return path.Length == 0 || path.EndsWith('/') ? path : path + "/";
    }

    /// <summary>What goes before the name of an entry of <paramref name="path"/> to match an anchored pattern.</summary>
    /// <param name="path">The directory, from <see cref="From"/>.</param>
    /// <param name="workingDirectory">The full path of the working directory.</param>
    /// <param name="comparesSegments">
    /// Whether to compare names between separators, as the upstreams do on Windows, where <c>w//s</c> and <c>w/./s</c>
    /// are both inside <c>w</c>. Elsewhere they compare text.
    /// </param>
    public static string RelativeTo(string path, string workingDirectory, bool comparesSegments) =>
        comparesSegments ? WithoutSegments(path, From(workingDirectory)) : WithoutText(path, From(workingDirectory));

    private static string WithoutText(string path, string workingDirectory)
    {
        // The upstreams take ./ off twice.
        string rest = WithoutPrefix(WithoutPrefix(path, "./"), "./");
        return WithoutPrefix(rest, workingDirectory);
    }

    private static string WithoutSegments(string path, string workingDirectory)
    {
        if (path.StartsWith("./", StringComparison.Ordinal))
        {
            return path[SkipEmptySegments(path, 0)..];
        }

        if (path.StartsWith('/') != workingDirectory.StartsWith('/'))
        {
            return path;
        }

        // Only the first segment can be a drive, whose letter may be in either case.
        StringComparison comparison = StringComparison.OrdinalIgnoreCase;
        int position = SkipEmptySegments(path, 0);
        foreach (string segment in workingDirectory.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!path.AsSpan(position).StartsWith(segment + "/", comparison))
            {
                return path;
            }

            position = SkipEmptySegments(path, position + segment.Length);
            comparison = StringComparison.Ordinal;
        }

        return path[position..];
    }

    /// <summary>The position of the next name at or after <paramref name="position"/>, past separators and <c>.</c> segments.</summary>
    private static int SkipEmptySegments(string path, int position)
    {
        while (true)
        {
            ReadOnlySpan<char> rest = path.AsSpan(position);
            if (rest.StartsWith("./"))
            {
                position += 2;
            }
            else if (rest.StartsWith("/"))
            {
                position++;
            }
            else
            {
                return position;
            }
        }
    }

    private static string WithoutPrefix(string path, string prefix) =>
        path.StartsWith(prefix, StringComparison.Ordinal) ? path[prefix.Length..] : path;
}
