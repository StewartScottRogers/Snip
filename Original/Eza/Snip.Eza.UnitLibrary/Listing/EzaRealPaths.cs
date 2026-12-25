using Snip.Eza.Metadata.Reading;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>
/// Follows the links in paths as eza 0.23.5 does before it looks up a git status: on Linux and macOS <c>..</c> is the parent of
/// what a link before it leads to, and on Windows of the link itself, where a name also takes the case it has on disk. A link to a
/// network share is not followed from a local path, so that a listing reaches no other computer (ADR-0326).
/// </summary>
/// <param name="windows">Whether paths are followed as eza's Windows build follows them.</param>
internal sealed class EzaRealPaths(bool windows)
{
    // As many as Linux follows in one path.
    private const int MaximumLinkCount = 40;
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = true };
    private readonly Dictionary<string, EzaRealPath> parents = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, string>> namesOnDisk = new(StringComparer.Ordinal);

    /// <summary>Returns what a path leads to.</summary>
    /// <param name="path">The path, full or relative to the current directory; nothing need be there.</param>
    /// <returns>The path with its links followed.</returns>
    public EzaRealPath Of(string path)
    {
        string full = FullPath(path);
        string name = Path.GetFileName(full);
        if (name.Length == 0 || IsDots(name))
        {
            return FollowAll(full);
        }

        string directory = Path.GetDirectoryName(full)!;
        if (!parents.TryGetValue(directory, out EzaRealPath parent))
        {
            parent = FollowAll(directory);
            parents[directory] = parent;
        }

        return parent.IsBroken ? Broken(full) : Follow(full, parent.Path, name);
    }

    /// <summary>Returns whether a path is its own real path, so that neither a link nor, on Linux and macOS, a <c>..</c> stands in it.</summary>
    /// <param name="path">The path, full or relative to the current directory.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public bool IsReal(string path) =>
        Segments(FullPath(path)).Where(name => name != ".").SequenceEqual(Segments(Of(path).Path), windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private static Stack<string> Segments(string path) => new(path.Split(Separators, StringSplitOptions.RemoveEmptyEntries).Reverse());

    private static Dictionary<string, string> NamesIn(string directory)
    {
        Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase);
        foreach (string found in Directory.Exists(directory) ? Directory.EnumerateFileSystemEntries(directory, "*", EveryEntry) : [])
        {
            names[Path.GetFileName(found)] = Path.GetFileName(found);
        }

        return names;
    }

    private static bool IsDots(string name) => name is "." or "..";

    private static bool IsOnNetwork(string path) => path.StartsWith(@"\\", StringComparison.Ordinal);

    private string FullPath(string path)
    {
        string full = windows ? Path.GetFullPath(path) : Path.Combine(PathFiles.WorkingDirectory(), path);
        return Path.TrimEndingDirectorySeparator(full);
    }

    private EzaRealPath FollowAll(string full)
    {
        string root = Path.GetPathRoot(full)!;
        return Follow(full, root, full[root.Length..]);
    }

    private EzaRealPath Follow(string given, string start, string rest)
    {
        string current = start;
        Stack<string> segments = Segments(rest);
        bool endsInLink = false;
        int linkCount = 0;
        while (segments.TryPop(out string? segment))
        {
            current = Next(current, segment);
            if (SystemLinkTargetMetadataReader.FollowedTextOf(current) is not string target)
            {
                continue;
            }

            linkCount++;
            endsInLink |= segments.Count == 0;
            current = Path.GetDirectoryName(current)!;
            if (linkCount > MaximumLinkCount || !TryEnter(target, given, segments, ref current))
            {
                return Broken(given);
            }
        }

        return Reached(given, current, endsInLink, linkCount);
    }

    private static EzaRealPath Reached(string given, string target, bool endsInLink, int linkCount) =>
        linkCount == 0 || Path.Exists(target) ? new EzaRealPath(target, endsInLink, IsBroken: false) : Broken(given);

    private static EzaRealPath Broken(string given) => new(given, EndsInLink: false, IsBroken: true);

    private static string Climb(string directory, string segment) =>
        segment == "." ? directory : Path.GetDirectoryName(directory) ?? directory;

    private string Next(string directory, string segment) =>
        IsDots(segment) ? Climb(directory, segment) : Path.Join(directory, NameOnDisk(directory, segment));

    // Puts a link's target before the names still to follow; false when it is on a network share the given path is not on.
    private bool TryEnter(string target, string given, Stack<string> segments, ref string current)
    {
        string targetPath = windows ? Path.GetFullPath(target, current) : target;
        if (IsOnNetwork(targetPath) && !IsOnNetwork(given))
        {
            return false;
        }

        string root = Path.GetPathRoot(targetPath)!;
        current = root.Length == 0 ? current : root;
        foreach (string segment in Segments(targetPath[root.Length..]).Reverse())
        {
            segments.Push(segment);
        }

        return true;
    }

    private string NameOnDisk(string directory, string name)
    {
        if (!windows)
        {
            return name;
        }

        if (!namesOnDisk.TryGetValue(directory, out Dictionary<string, string>? names))
        {
            names = NamesIn(directory);
            namesOnDisk[directory] = names;
        }

        return names.GetValueOrDefault(name, name);
    }
}
