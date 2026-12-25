namespace Snip.Bat.Wildcards;

/// <summary>Finds where a path of Windows starts: how much of it is a drive, a share or the root, which holds no wildcard.</summary>
internal static class WildcardRoot
{
    private const string VerbatimPrefix = @"\\?\";

    /// <summary>Measures the root of a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The length of <c>C:\</c>, <c>C:</c>, <c>\</c>, <c>\\server\share\</c> or <c>\\?\C:\</c> at its start, or 0 for a relative one;
    /// <see langword="null"/> where nothing is looked for: a share alone, a device and any other <c>\\?\</c> path.</returns>
    public static int? LengthOf(string pattern)
    {
        if (pattern.StartsWith(VerbatimPrefix, StringComparison.Ordinal))
        {
            return LengthOfDrive(pattern, VerbatimPrefix.Length) is 3 ? VerbatimPrefix.Length + 3 : null;
        }

        if (IsSeparatorAt(pattern, 0))
        {
            return IsSeparatorAt(pattern, 1) ? LengthOfShare(pattern) : 1;
        }

        return LengthOfDrive(pattern, 0);
    }

    /// <summary>Whether a drive such as <c>C:</c> stands at a place in a path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="start">The place.</param>
    /// <returns><see langword="true"/> for a letter and a colon.</returns>
    public static bool IsDrive(string path, int start) => path.Length >= start + 2 && char.IsAsciiLetter(path[start]) && path[start + 1] == ':';

    private static int LengthOfDrive(string pattern, int start)
    {
        if (!IsDrive(pattern, start))
        {
            return 0;
        }

        return IsSeparatorAt(pattern, start + 2) ? 3 : 2;
    }

    private static int? LengthOfShare(string pattern)
    {
        int server = EndOfPart(pattern, 2);
        int share = EndOfPart(pattern, server + 1);
        if (server == 2 || share <= server + 1)
        {
            return 1; // Not a share: \\ and \\server are read as the root and what is below it.
        }

        return share == pattern.Length || pattern[2..server] == "." ? null : share + 1;
    }

    private static int EndOfPart(string pattern, int start)
    {
        int end = start;
        while (end < pattern.Length && !WildcardPattern.IsSeparator(pattern[end]))
        {
            end++;
        }

        return end;
    }

    private static bool IsSeparatorAt(string text, int position) => position < text.Length && WildcardPattern.IsSeparator(text[position]);
}
