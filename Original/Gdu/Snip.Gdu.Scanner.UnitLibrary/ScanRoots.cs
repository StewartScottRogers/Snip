namespace Snip.Gdu.Scanner;

/// <summary>The roots of one scan, made absolute and checked as gdu checks them before it scans.</summary>
public sealed class ScanRoots
{
    private ScanRoots(IReadOnlyList<ScanEntry> entries, string? error)
    {
        Entries = entries;
        Error = error;
    }

    /// <summary>Gets each distinct root's entry, in the order given.</summary>
    public IReadOnlyList<ScanEntry> Entries { get; }

    /// <summary>Gets gdu's error text (after <c>Error: </c>) when the roots cannot be scanned, or <see langword="null"/>.</summary>
    public string? Error { get; }

    /// <summary>Makes each path absolute, drops repeats, follows a symbolic link, and refuses a root nested in another or one that does not exist.</summary>
    /// <param name="paths">The paths as given on the command line.</param>
    /// <param name="fileSystem">The file system to look in.</param>
    /// <returns>The roots, or the error that stops the scan.</returns>
    public static ScanRoots Resolve(IReadOnlyList<string> paths, IScanFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(fileSystem);
        string[] fullPaths = [.. paths.Select(fileSystem.GetFullPath).Distinct(StringComparer.Ordinal)];
        string? nested = FindNested(fullPaths, fileSystem.DirectorySeparator);
        if (nested is not null)
        {
            return new ScanRoots([], nested);
        }

        List<ScanEntry> entries = [];
        foreach (string fullPath in fullPaths)
        {
            ScanEntry? entry = FollowedEntry(fullPath, fileSystem);
            if (entry is null)
            {
                return new ScanRoots([], ReasonNotThere(fullPath, fileSystem));
            }

            entries.Add(entry with { Name = fullPath });
        }

        return new ScanRoots(entries, null);
    }

    /// <summary>Finds the mounts below roots, which <c>--no-cross</c> leaves out: those not known to be of the root's own device.</summary>
    /// <param name="fullPaths">The roots' absolute paths.</param>
    /// <param name="fileSystem">The file system to look in.</param>
    /// <returns>Each mount point's absolute path.</returns>
    public static IReadOnlyList<string> MountPointsBelow(IReadOnlyList<string> fullPaths, IScanFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fullPaths);
        ArgumentNullException.ThrowIfNull(fileSystem);
        IReadOnlyDictionary<string, ulong> mounted = fileSystem.GetMountedDeviceNumbers();
        (string Path, ulong? Device)[] roots = [.. fullPaths.Select(root => (root, FollowedEntry(root, fileSystem)?.Device))];
        return [.. fileSystem.GetMountPoints().Where(mount => roots.Any(root =>
            IsNested(mount, root.Path, fileSystem.DirectorySeparator) && !IsMountOf(mount, root.Device, mounted)))];
    }

    // gdu scans a directory of the root's own file system bound to a place below it, as its mount table tells the two are one.
    private static bool IsMountOf(string mountPoint, ulong? device, IReadOnlyDictionary<string, ulong> mounted) =>
        mounted.TryGetValue(mountPoint, out ulong number) && number == device;

    /// <summary>Tells whether a path lies strictly inside another.</summary>
    /// <param name="inner">The path that may be inside.</param>
    /// <param name="outer">The path that may hold it.</param>
    /// <param name="separator">The separator between names.</param>
    /// <returns><see langword="true"/> when <paramref name="inner"/> is below <paramref name="outer"/>.</returns>
    public static bool IsNested(string inner, string outer, char separator)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(outer);
        string prefix = outer.EndsWith(separator) ? outer : outer + separator;
        return inner.Length > prefix.Length && inner.StartsWith(prefix, StringComparison.Ordinal);
    }

    /// <summary>Reads what is at a path, through a symbolic link, as gdu takes a root: a named pipe, socket or device is a directory to it, which then cannot be read.</summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <param name="fileSystem">The file system to look in.</param>
    /// <returns>The entry, a link's target under the link's own path, or <see langword="null"/> when nothing is there or the link is broken.</returns>
    public static ScanEntry? FollowedEntry(string fullPath, IScanFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ScanEntry? entry = EntryThroughLink(fullPath, fileSystem);
        return entry is { IsPipeSocketOrDevice: true } ? entry with { Kind = ScanEntryKind.Directory, ApparentSize = 0 } : entry;
    }

    /// <summary>Reads what is at a path, through a symbolic link, and tells it as it is (Go's <c>os.Stat</c>).</summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <param name="fileSystem">The file system to look in.</param>
    /// <returns>The entry, a link's target under the link's own path, or <see langword="null"/> when nothing is there or the link is broken.</returns>
    internal static ScanEntry? EntryThroughLink(string fullPath, IScanFileSystem fileSystem)
    {
        ScanEntry? entry = fileSystem.GetEntry(fullPath);
        return entry is { Kind: ScanEntryKind.SymbolicLink }
            ? fileSystem.GetLinkTarget(fullPath) is { } target ? target with { Name = entry.Name, FullPath = entry.FullPath } : null
            : entry;
    }

    private static string ReasonNotThere(string fullPath, IScanFileSystem fileSystem) =>
        fileSystem.GetEntry(fullPath) is null
            ? GoErrorText.MissingRoot(fullPath, EntryThroughLink(ParentOf(fullPath, fileSystem.DirectorySeparator), fileSystem), fileSystem.IsWindows)
            : GoErrorText.BrokenLinkRoot(fullPath, BrokenLink.ReasonNotFollowed(fullPath, fileSystem), fileSystem.IsWindows);

    private static string? FindNested(string[] fullPaths, char separator)
    {
        foreach (string outer in fullPaths)
        {
            string? inner = Array.Find(fullPaths, path => IsNested(path, outer, separator));
            if (inner is not null)
            {
                return GoErrorText.NestedRoot(inner, outer);
            }
        }

        return null;
    }

    /// <summary>The path of the directory that holds a path; a root's name keeps its separator.</summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <param name="separator">The separator between names.</param>
    /// <returns>The directory's path.</returns>
    internal static string ParentOf(string fullPath, char separator)
    {
        int last = fullPath.LastIndexOf(separator);
        string parent = fullPath[..last];
        return parent.Length == 0 || parent.EndsWith(':') ? fullPath[..(last + 1)] : parent;
    }
}
