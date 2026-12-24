using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui;

/// <summary>
/// An in-memory disk for the UI's tests, scanned by the real scanner: under /work, t/a/b/two.json (5000 bytes),
/// t/a/one.txt (1000), t/big.bin (70000), t/link (to one.txt), t/empty and u/x (1). Disk usage equals the size.
/// </summary>
internal sealed class FixtureTree : IScanFileSystem
{
    public static readonly DateTimeOffset Modified = new(2026, 5, 5, 10, 20, 30, TimeSpan.Zero);

    private readonly Dictionary<string, ScanEntry> entries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> shortNames = new(StringComparer.Ordinal);

    public FixtureTree()
    {
        foreach (string directory in (string[])["/work/t", "/work/t/a", "/work/t/a/b", "/work/t/empty", "/work/u"])
        {
            Add(directory, ScanEntryKind.Directory, 0);
        }

        Add("/work/t/a/one.txt", ScanEntryKind.RegularFile, 1000);
        Add("/work/t/a/b/two.json", ScanEntryKind.RegularFile, 5000);
        Add("/work/t/big.bin", ScanEntryKind.RegularFile, 70000);
        Add("/work/t/link", ScanEntryKind.SymbolicLink, 9);
        Add("/work/u/x", ScanEntryKind.RegularFile, 1);
    }

    /// <summary>Called with each directory's path as the scan reads it.</summary>
    public Action<string> OnReadDirectory { get; set; } = _ => { };

    public bool IsWindows { get; init; }

    public char DirectorySeparator => '/';

    public static DiskItem Scan(params string[] paths) => new FixtureTree().ScanWith(IncludeEverythingScanFilter.Instance, paths).Root!;

    public static ScanTreeLoad Load(params string[] paths) =>
        new(filter => new FixtureTree().ScanWith(filter, paths), IncludeEverythingScanFilter.Instance, paths);

    public ScanOutcome ScanWith(IScanFilter filter, params string[] paths) =>
        new DirectoryScanner(this, filter, new ScanOptions { Sequential = true }).ScanAsync(paths, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Makes the scans a UI over this disk asks for, as snip disk does.</summary>
    /// <param name="filter">Which entries they keep.</param>
    public Func<IReadOnlyList<string>, ScanTreeLoad> NewScans(IScanFilter filter) =>
        paths => new ScanTreeLoad(counting => ScanAgainWith(counting, paths), filter, paths);

    public ScanOutcome ScanAgainWith(IScanFilter filter, IReadOnlyList<string> paths) =>
        new DirectoryScanner(this, filter, new ScanOptions { Sequential = true }).ScanAsDirectoriesAsync(paths, CancellationToken.None).GetAwaiter().GetResult();

    // Windows drops the dots a name ends with.
    public string GetFullPath(string path) => IsWindows ? path.TrimEnd('.') : path;

    public ScanEntry? GetEntry(string fullPath) => entries.GetValueOrDefault(shortNames.GetValueOrDefault(fullPath, fullPath));

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public string? ReadLinkText(string fullPath) => fullPath == "/work/t/link" ? "a/one.txt" : null;

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath)
    {
        OnReadDirectory(fullPath);
        if (GetEntry(fullPath) is not { Kind: ScanEntryKind.Directory })
        {
            throw new DirectoryReadException("no such file or directory");
        }

        return [.. entries.Values.Where(entry => entry.FullPath == $"{fullPath}/{entry.Name}")];
    }

    public IReadOnlyList<string> GetMountPoints() => [];

    public void Add(string path, ScanEntryKind kind, long size) =>
        entries[path] = new ScanEntry(path[(path.LastIndexOf('/') + 1)..], path, kind, size, size, Modified);

    /// <summary>Lets an entry be reached by an 8.3 short name too, which no directory lists.</summary>
    public void AddShortName(string shortPath, string path) => shortNames[shortPath] = path;

    /// <summary>Gives an entry another modification time.</summary>
    public void Touch(string path, DateTimeOffset modified) => entries[path] = entries[path] with { ModificationTime = modified };

    /// <summary>Adds a file that is one of two links to the same inode.</summary>
    public void AddHardLink(string path, long size, ulong inode)
    {
        Add(path, ScanEntryKind.RegularFile, size);
        entries[path] = entries[path] with { Inode = inode, Device = 1, LinkCount = 2 };
    }

    /// <summary>Takes an entry, and everything below it, off the disk.</summary>
    public void Remove(string path)
    {
        foreach (string gone in entries.Keys.Where(entry => entry == path || entry.StartsWith(path + '/', StringComparison.Ordinal)).ToList())
        {
            entries.Remove(gone);
        }
    }
}
