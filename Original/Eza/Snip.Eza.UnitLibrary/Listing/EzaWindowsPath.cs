namespace Snip.Eza.Listing;

/// <summary>
/// The two forms eza 0.23.5 prints a Windows path in (measured from the pinned binary): the absolute one of <c>--absolute=on</c>,
/// which is worked out from the text alone, and the <c>\\?\</c> one of <c>--absolute=follow</c> and <c>--hyperlink</c> (ADR-0493).
/// </summary>
internal static class EzaWindowsPath
{
    private const string VerbatimPrefix = @"\\?\";
    private const string DevicePrefix = @"\\.\";
    private const string VerbatimNetworkPrefix = @"\\?\UNC\";
    private const char Separator = '\\';
    private static readonly char[] Separators = ['\\', '/'];

    /// <summary>
    /// Makes a path absolute as <c>--absolute=on</c> prints it. A drive or a server and share stay as typed, every separator after
    /// them is one <c>\</c>, <c>.</c> goes and <c>..</c> takes the name before it, and names keep the dots and spaces at their end.
    /// A path relative to a drive, such as <c>C:</c> or <c>C:src</c>, stays relative.
    /// </summary>
    /// <param name="path">The path as the listing reached it.</param>
    /// <param name="workingDirectory">The working directory's full path.</param>
    /// <returns>The path to print.</returns>
    public static string Absolute(string path, string workingDirectory)
    {
        (string prefix, string rest) = SplitPrefix(path);
        bool rooted = rest.Length > 0 && IsSeparator(rest[0]);
        if (!rooted && IsDrive(prefix))
        {
            return prefix + Joined(rest, keepsParents: true);
        }

        if (prefix.Length == 0)
        {
            (prefix, string directory) = SplitPrefix(workingDirectory);
            rest = rooted ? rest : directory + Separator + rest;
        }

        return prefix + Separator + Joined(rest, keepsParents: false);
    }

    /// <summary>
    /// Puts a full path in the form <c>--absolute=follow</c> prints: behind <c>\\?\</c>, a network share behind <c>\\?\UNC\</c>,
    /// with a capital drive letter and no separator at its end but a drive's.
    /// </summary>
    /// <param name="fullPath">The full path, links resolved.</param>
    /// <returns>The path to print.</returns>
    public static string Verbatim(string fullPath)
    {
        string verbatim = Prefixed(fullPath);
        int drive = VerbatimPrefix.Length;
        if (DriveLength(verbatim.AsSpan(drive)) > 0)
        {
            verbatim = VerbatimPrefix + char.ToUpperInvariant(verbatim[drive]) + verbatim[(drive + 1)..];
        }

        return verbatim.EndsWith(@":\", StringComparison.Ordinal) ? verbatim : verbatim.TrimEnd(Separator);
    }

    private static string Prefixed(string fullPath)
    {
        if (fullPath.StartsWith(VerbatimPrefix, StringComparison.Ordinal))
        {
            return fullPath;
        }

        if (fullPath.StartsWith(DevicePrefix, StringComparison.Ordinal))
        {
            return VerbatimPrefix + fullPath[DevicePrefix.Length..];
        }

        return fullPath.StartsWith(@"\\", StringComparison.Ordinal) ? VerbatimNetworkPrefix + fullPath[2..] : VerbatimPrefix + fullPath;
    }

    private static bool IsSeparator(char character) => character is '\\' or '/';

    private static bool IsDrive(string prefix) => prefix.Length == 2 && prefix[1] == ':';

    // The length of the drive (C:) a path starts with, or 0.
    private static int DriveLength(ReadOnlySpan<char> path) => path is [_, ':', ..] && char.IsAsciiLetter(path[0]) ? 2 : 0;

    // The length of the server and share after two separators, or 0. Measured: with no share after the server
    // (//server//x) the path is one from the root of the current drive.
    private static int ShareLength(string path)
    {
        int server = NameLength(path, 2);
        int share = server > 0 ? NameLength(path, server + 3) : 0;
        return share > 0 ? server + share + 3 : 0;
    }

    private static int NameLength(string path, int start)
    {
        if (start >= path.Length)
        {
            return 0;
        }

        int end = path.IndexOfAny(Separators, start);
        return (end < 0 ? path.Length : end) - start;
    }

    // The prefix is a drive (C:) or a server and share (\\server\share, \\.\C:, \\?\C:); it may be empty.
    private static (string Prefix, string After) SplitPrefix(string path)
    {
        bool network = path.Length > 1 && IsSeparator(path[0]) && IsSeparator(path[1]);
        int length = network ? ShareLength(path) : DriveLength(path);
        return (path[..length], path[length..]);
    }

    private static string Joined(string rest, bool keepsParents)
    {
        List<string> names = [];
        foreach (string name in rest.Split(Separators, StringSplitOptions.RemoveEmptyEntries).Where(name => name != "."))
        {
            Add(names, name, keepsParents);
        }

        return string.Join(Separator, names);
    }

    // .. takes the name before it; with none to take it stays in a path relative to a drive and goes from any other.
    private static void Add(List<string> names, string name, bool keepsParents)
    {
        if (name != "..")
        {
            names.Add(name);
        }
        else if (names.Count > 0 && names[^1] != "..")
        {
            names.RemoveAt(names.Count - 1);
        }
        else if (keepsParents)
        {
            names.Add(name);
        }
    }
}
