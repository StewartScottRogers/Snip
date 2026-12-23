namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>
/// CPython 3.14.11's <c>ntpath.splitroot</c>, <c>split</c> and <c>join</c> (<c>Lib/ntpath.py</c> lines 99-237).
/// Pure text, so Windows paths split and join the same on every host, which <see cref="Path"/> does not do.
/// </summary>
public static class NtPath
{
    private const string UncPrefix = @"\\?\UNC\";

    /// <summary>Splits a path into its drive (or UNC share), its root separator and the rest.</summary>
    internal static (string Drive, string Root, string Tail) SplitRoot(string path)
    {
        string normalized = path.Replace('/', '\\');
        if (normalized.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return SplitShare(path, normalized);
        }

        if (normalized.StartsWith('\\'))
        {
            return (string.Empty, path[..1], path[1..]);
        }

        return normalized.Length > 1 && normalized[1] == ':' ? SplitDriveLetter(path, normalized) : (string.Empty, string.Empty, path);
    }

    /// <summary>Splits a path at its last separator; the head loses its trailing separators unless it is a root.</summary>
    /// <param name="path">The path.</param>
    /// <returns>What precedes the last separator, and what follows it: the file name <c>ntpath.basename</c> gives.</returns>
    public static (string Head, string Tail) Split(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        (string drive, string root, string rest) = SplitRoot(path);
        int tailStart = rest.LastIndexOfAny(['\\', '/']) + 1;
        return (drive + root + rest[..tailStart].TrimEnd('\\', '/'), rest[tailStart..]);
    }

    /// <summary>Joins two paths; a rooted <paramref name="second"/>, or one on another drive, replaces <paramref name="first"/>.</summary>
    internal static string Join(string first, string second)
    {
        (string drive, string root, string tail) = SplitRoot(first);
        (string secondDrive, string secondRoot, string secondTail) = SplitRoot(second);
        string joinedDrive = secondDrive.Length > 0 ? secondDrive : drive;
        if (secondRoot.Length > 0)
        {
            return JoinParts(joinedDrive, secondRoot, secondTail);
        }

        return joinedDrive.Equals(drive, StringComparison.OrdinalIgnoreCase)
            ? JoinParts(joinedDrive, root, WithTrailingSeparator(tail) + secondTail)
            : second;
    }

    private static string WithTrailingSeparator(string tail) => tail.Length == 0 || EndsInAny(tail, @"\/") ? tail : tail + @"\";

    private static (string Drive, string Root, string Tail) SplitDriveLetter(string path, string normalized)
    {
        int rootLength = normalized.Length > 2 && normalized[2] == '\\' ? 1 : 0;
        return (path[..2], path[2..(2 + rootLength)], path[(2 + rootLength)..]);
    }

    private static (string Drive, string Root, string Tail) SplitShare(string path, string normalized)
    {
        int serverStart = normalized.StartsWith(UncPrefix, StringComparison.OrdinalIgnoreCase) ? UncPrefix.Length : 2;
        int serverEnd = normalized.IndexOf('\\', serverStart);
        int shareEnd = serverEnd < 0 ? -1 : normalized.IndexOf('\\', serverEnd + 1);
        return shareEnd < 0
            ? (path, string.Empty, string.Empty)
            : (path[..shareEnd], path[shareEnd..(shareEnd + 1)], path[(shareEnd + 1)..]);
    }

    // A UNC share needs a separator before a relative tail; a drive letter does not (C:name).
    private static string JoinParts(string drive, string root, string tail)
    {
        bool needsSeparator = tail.Length > 0 && root.Length == 0 && drive.Length > 0 && !EndsInAny(drive, @":\/");
        return drive + (needsSeparator ? @"\" : root) + tail;
    }

    private static bool EndsInAny(string text, string characters) => characters.Contains(text[^1], StringComparison.Ordinal);
}
