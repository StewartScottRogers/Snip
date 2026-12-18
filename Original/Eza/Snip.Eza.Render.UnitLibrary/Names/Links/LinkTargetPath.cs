namespace Snip.Eza.Render.Names.Links;

/// <summary>Splits a symbolic link's stored target into the directory and the name eza prints after the arrow.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Linux x86_64 and Windows x64). The name is the last component, skipping trailing separators and
/// <c>.</c> (<c>sub/</c> and <c>sub/.</c> print <c>sub</c>; <c>sub/s2/..</c> prints <c>..</c> after <c>sub/s2/</c>). The directory
/// is the text before it as stored, its own trailing separators and <c>.</c> trimmed (<c>sub//./s2///in.txt</c> prints
/// <c>sub//./s2/</c>), followed by the platform's separator unless it is a lone root (<c>/home</c> prints <c>/home</c>,
/// <c>\Windows</c> prints <c>\Windows</c>, but <c>C:\Windows</c> prints <c>C:\\Windows</c>). A leading <c>./</c> is kept. A target
/// with no name (<c>/</c>, <c>C:\</c>) prints its root separator alone. On Windows a <c>\\?\</c> before a drive is dropped.
/// </remarks>
public static class LinkTargetPath
{
    private const string VerbatimPrefix = @"\\?\";

    /// <summary>Drops a Windows <c>\\?\</c> prefix before a drive letter, as eza does for every target, broken or not.</summary>
    /// <param name="path">The target as stored.</param>
    /// <param name="flavour">The platform's path rules.</param>
    /// <returns>The target as eza prints it.</returns>
    public static string WithoutVerbatimPrefix(string path, LinkPathFlavour flavour)
    {
        ArgumentNullException.ThrowIfNull(path);
        bool verbatimDrive = flavour == LinkPathFlavour.Windows && path.StartsWith(VerbatimPrefix, StringComparison.Ordinal) && IsDrive(path, VerbatimPrefix.Length);
        return verbatimDrive ? path[VerbatimPrefix.Length..] : path;
    }

    /// <summary>Splits a resolving link's target into its directory and its name.</summary>
    /// <param name="path">The target as stored, after <see cref="WithoutVerbatimPrefix"/>.</param>
    /// <param name="flavour">The platform's path rules.</param>
    /// <returns>The parts.</returns>
    public static LinkTargetParts Split(string path, LinkPathFlavour flavour)
    {
        ArgumentNullException.ThrowIfNull(path);
        string separator = flavour == LinkPathFlavour.Windows ? "\\" : "/";
        int bodyStart = BodyStart(path, flavour);
        (int Start, int End)? name = LastComponent(path, flavour, bodyStart, path.Length);
        return name is null
            ? new LinkTargetParts(null, separator, NamelessTarget(path, bodyStart, separator, flavour))
            : WithDirectory(path, flavour, bodyStart, name.Value, separator);
    }

    private static LinkTargetParts WithDirectory(string path, LinkPathFlavour flavour, int bodyStart, (int Start, int End) name, string separator)
    {
        int directoryEnd = LastComponent(path, flavour, bodyStart, name.Start)?.End ?? bodyStart;
        string nameText = path[name.Start..name.End];
        if (directoryEnd == 0)
        {
            return new LinkTargetParts(null, separator, nameText);
        }

        string directory = path[..directoryEnd];
        bool loneRoot = directory.Length == 1 && IsSeparator(directory[0], flavour);
        return new LinkTargetParts(directory, loneRoot ? string.Empty : separator, nameText);
    }

    // The length of the drive prefix, the root and a leading "." before the first component that can be a name.
    private static int BodyStart(string path, LinkPathFlavour flavour)
    {
        int rootEnd = RootEnd(path, flavour);
        return rootEnd == 0 && StartsWithCurrentDirectory(path, flavour) ? 1 : rootEnd;
    }

    // The length of the drive prefix and the root separator after it.
    private static int RootEnd(string path, LinkPathFlavour flavour)
    {
        int prefix = flavour == LinkPathFlavour.Windows && IsDrive(path, 0) ? 2 : 0;
        return prefix < path.Length && IsSeparator(path[prefix], flavour) ? prefix + 1 : prefix;
    }

    private static bool StartsWithCurrentDirectory(string path, LinkPathFlavour flavour) =>
        path.StartsWith('.') && (path.Length == 1 || IsSeparator(path[1], flavour));

    private static (int Start, int End)? LastComponent(string path, LinkPathFlavour flavour, int bodyStart, int end)
    {
        while (end > bodyStart)
        {
            int separatorIndex = LastSeparator(path, flavour, bodyStart, end);
            int start = separatorIndex + 1;
            int length = end - start;
            if (length > 1 || (length == 1 && path[start] != '.'))
            {
                return (start, end);
            }

            end = Math.Max(separatorIndex, bodyStart);
        }

        return null;
    }

    // The index of the last separator in [bodyStart, end), or bodyStart - 1 when there is none.
    private static int LastSeparator(string path, LinkPathFlavour flavour, int bodyStart, int end)
    {
        int index = end - 1;
        while (index >= bodyStart && !IsSeparator(path[index], flavour))
        {
            index--;
        }

        return index;
    }

    private static string NamelessTarget(string path, int bodyStart, string separator, LinkPathFlavour flavour)
    {
        string head = path[..bodyStart];
        return head.Length > 0 && IsSeparator(head[^1], flavour) ? separator : head;
    }

    private static bool IsSeparator(char character, LinkPathFlavour flavour) =>
        character == '/' || (flavour == LinkPathFlavour.Windows && character == '\\');

    private static bool IsDrive(string path, int index) =>
        path.Length >= index + 2 && char.IsAsciiLetter(path[index]) && path[index + 1] == ':';
}
